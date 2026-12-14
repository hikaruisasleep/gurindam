using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent run-state holder preserving player health and shield state across dungeon room transitions.
/// Automatically resets run state when returning to Sanctuary/Arena, main menu, or on player death.
/// </summary>
public class RunStateManager : MonoBehaviour
{
    public static RunStateManager Instance { get; private set; }

    private static readonly string[] ResetSceneNames =
    {
        "Arena",
        "mainmenu",
        "save-selection",
        "Settings"
    };

    private bool hasSavedHealthState;
    private float savedCurrentHealth;
    private bool savedShieldReady;
    private float savedShieldRefreshTimer;
    private bool pendingArenaRespawnDialogue;

    public bool HasSavedHealthState => hasSavedHealthState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        EnsureInstance();
    }

    public static RunStateManager EnsureInstance()
    {
        if (Instance != null)
        {
            return Instance;
        }

        if (!Application.isPlaying)
        {
            return null;
        }

        GameObject go = new GameObject(nameof(RunStateManager));
        return go.AddComponent<RunStateManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (Application.isPlaying)
        {
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
        {
            return;
        }

        if (IsMenuScene(scene.name))
        {
            pendingArenaRespawnDialogue = false;
        }

        if (IsResetScene(scene.name))
        {
            ResetRunState();
            Gurindam.Boons.BoonManager.Instance?.ClearRunBoons();
        }
    }

    private static bool IsMenuScene(string sceneName)
    {
        return string.Equals(sceneName, "mainmenu", StringComparison.OrdinalIgnoreCase)
            || string.Equals(sceneName, "save-selection", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsResetScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return false;
        }

        for (int i = 0; i < ResetSceneNames.Length; i++)
        {
            if (string.Equals(sceneName, ResetSceneNames[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static void PrepareForSceneTransition(string targetSceneName, PlayerHealth playerHealth)
    {
        if (IsMenuScene(targetSceneName))
        {
            ClearPendingArenaRespawnDialogue();
        }

        if (IsResetScene(targetSceneName))
        {
            Instance?.ResetRunState();
            Gurindam.Boons.BoonManager.Instance?.ClearRunBoons();
            return;
        }

        if (playerHealth != null && !playerHealth.IsDead && playerHealth.CurrentHealth > 0f)
        {
            RunStateManager manager = EnsureInstance();
            manager?.SavePlayerHealth(playerHealth.CurrentHealth, playerHealth.ShieldReady, playerHealth.ShieldRefreshTimer);
        }
    }

    public static bool TryRestorePlayerHealth(out float currentHealth, out bool shieldReady, out float shieldRefreshTimer)
    {
        if (Instance == null || !Instance.hasSavedHealthState)
        {
            currentHealth = 0f;
            shieldReady = false;
            shieldRefreshTimer = 0f;
            return false;
        }

        currentHealth = Instance.savedCurrentHealth;
        shieldReady = Instance.savedShieldReady;
        shieldRefreshTimer = Instance.savedShieldRefreshTimer;
        Instance.hasSavedHealthState = false;
        return true;
    }

    public void SavePlayerHealth(float currentHealth, bool shieldReady, float shieldRefreshTimer)
    {
        if (currentHealth <= 0f || float.IsNaN(currentHealth) || float.IsInfinity(currentHealth))
        {
            hasSavedHealthState = false;
            return;
        }

        savedCurrentHealth = currentHealth;
        savedShieldReady = shieldReady;
        savedShieldRefreshTimer = Mathf.Max(0f, shieldRefreshTimer);
        hasSavedHealthState = true;
    }

    public void ResetRunState()
    {
        hasSavedHealthState = false;
        savedCurrentHealth = 0f;
        savedShieldReady = false;
        savedShieldRefreshTimer = 0f;
    }

    public static void MarkPendingArenaRespawnDialogue()
    {
        RunStateManager manager = Instance != null ? Instance : EnsureInstance();
        if (manager != null)
        {
            manager.pendingArenaRespawnDialogue = true;
        }
    }

    public static bool ConsumePendingArenaRespawnDialogue()
    {
        if (Instance == null || !Instance.pendingArenaRespawnDialogue)
        {
            return false;
        }

        Instance.pendingArenaRespawnDialogue = false;
        return true;
    }

    public static void ClearPendingArenaRespawnDialogue()
    {
        if (Instance != null)
        {
            Instance.pendingArenaRespawnDialogue = false;
        }
    }
}
