using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Centralized, ref-counted owner for <see cref="Time.timeScale"/> and <see cref="Time.fixedDeltaTime"/>.
/// Prevents overlapping modals (Pause, Dialogue, Boon Selection, Death) from clobbering each other's
/// time-scale state or leaking scaled <see cref="Time.fixedDeltaTime"/> across scenes.
/// </summary>
public static class GameplayTimeController
{
    private struct PauseEntry
    {
        public object source;
        public float scale;
    }

    private const float DefaultFixedDeltaTime = 0.02f;

    private static readonly List<PauseEntry> pauseEntries = new List<PauseEntry>();
    private static bool defaultsInitialized;
    private static float baselineFixedDeltaTime = DefaultFixedDeltaTime;
    private static float unpausedTimeScale = 1f;
    private static object slowdownSource;
    private static float slowdownScale = 1f;

    public static float BaselineFixedDeltaTime
    {
        get
        {
            InitializeDefaults();
            return baselineFixedDeltaTime;
        }
    }

    public static bool HasActivePause => pauseEntries.Count > 0;
    public static int ActivePauseCount => pauseEntries.Count;

    public static bool IsPausedBy(object source)
    {
        if (source == null)
        {
            return false;
        }

        for (int i = 0; i < pauseEntries.Count; i++)
        {
            if (ReferenceEquals(pauseEntries[i].source, source))
            {
                return true;
            }
        }

        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void OnSubsystemRegistration()
    {
        defaultsInitialized = false;
        pauseEntries.Clear();
        slowdownSource = null;
        slowdownScale = 1f;
        unpausedTimeScale = 1f;
        InitializeDefaults();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
        {
            ResetAll();
        }
    }

    private static void InitializeDefaults()
    {
        if (defaultsInitialized)
        {
            return;
        }

        defaultsInitialized = true;
        baselineFixedDeltaTime = (Time.timeScale >= 0.99f && Time.fixedDeltaTime > 0.001f)
            ? Time.fixedDeltaTime
            : DefaultFixedDeltaTime;
    }

    public static void AcquirePause(object source, float pauseScale = 0f)
    {
        if (source == null)
        {
            return;
        }

        InitializeDefaults();

        if (pauseEntries.Count == 0)
        {
            unpausedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        }

        float clampedScale = Mathf.Max(0f, pauseScale);
        for (int i = 0; i < pauseEntries.Count; i++)
        {
            if (ReferenceEquals(pauseEntries[i].source, source))
            {
                pauseEntries[i] = new PauseEntry { source = source, scale = clampedScale };
                RecomputeTimeState();
                return;
            }
        }

        pauseEntries.Add(new PauseEntry { source = source, scale = clampedScale });
        RecomputeTimeState();
    }

    public static void ReleasePause(object source)
    {
        if (source == null)
        {
            return;
        }

        InitializeDefaults();

        bool removed = false;
        for (int i = pauseEntries.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(pauseEntries[i].source, source))
            {
                pauseEntries.RemoveAt(i);
                removed = true;
            }
        }

        if (removed)
        {
            RecomputeTimeState();
        }
    }

    public static void SetSlowdown(object source, float scale)
    {
        if (source == null)
        {
            return;
        }

        InitializeDefaults();
        slowdownSource = source;
        slowdownScale = Mathf.Clamp(scale, 0f, 100f);
        RecomputeTimeState();
    }

    public static void ClearSlowdown(object source)
    {
        if (source == null)
        {
            return;
        }

        InitializeDefaults();
        if (ReferenceEquals(slowdownSource, source))
        {
            slowdownSource = null;
            slowdownScale = 1f;
            RecomputeTimeState();
        }
    }

    public static void EnsureUnpausedIfIdle()
    {
        InitializeDefaults();
        if (pauseEntries.Count == 0 && slowdownSource == null)
        {
            Time.timeScale = unpausedTimeScale > 0f ? unpausedTimeScale : 1f;
            Time.fixedDeltaTime = baselineFixedDeltaTime;
        }
    }

    public static void ResetAll()
    {
        InitializeDefaults();
        pauseEntries.Clear();
        slowdownSource = null;
        slowdownScale = 1f;
        unpausedTimeScale = 1f;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = baselineFixedDeltaTime;
    }

    private static void RecomputeTimeState()
    {
        if (pauseEntries.Count > 0)
        {
            float minScale = pauseEntries[0].scale;
            for (int i = 1; i < pauseEntries.Count; i++)
            {
                if (pauseEntries[i].scale < minScale)
                {
                    minScale = pauseEntries[i].scale;
                }
            }

            Time.timeScale = minScale;
            Time.fixedDeltaTime = baselineFixedDeltaTime;
            return;
        }

        if (slowdownSource != null)
        {
            Time.timeScale = slowdownScale;
            Time.fixedDeltaTime = baselineFixedDeltaTime * Mathf.Max(0.01f, slowdownScale);
            return;
        }

        Time.timeScale = unpausedTimeScale > 0f ? unpausedTimeScale : 1f;
        Time.fixedDeltaTime = baselineFixedDeltaTime;
    }
}
