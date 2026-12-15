using System.Collections;
using Gurindam.Boons;
using Gurindam.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerDeathHandler : MonoBehaviour
{
    [Header("Death Settings")]
    [Tooltip("How long (in seconds) the game takes to slow down to a complete freeze on death")]
    public float slowDownDuration = 1.5f;

    [Tooltip("The Canvas/Panel UI overlay to enable when the game freezes")]
    public GameObject deathUIOverlay;

    [Header("Scene Flow")]
    [SerializeField] private string arenaSceneName = "Arena";

    private static readonly string[] DeathOverlayFallbackNames =
    {
        "GOver",
        "DeathUIOverlay",
        "DeathOverlay",
        "DeathPanel",
        "DeathScreen",
        "GameOverOverlay",
        "GameOverPanel",
        "GameOverUI",
        "GameOverScreen"
    };

    private Coroutine deathCoroutine;
    private bool deathHandled;

    void Start()
    {
        deathHandled = false;
        GameplayTimeController.ClearSlowdown(this);
        GameplayTimeController.ReleasePause(this);
        GameplayTimeController.EnsureUnpausedIfIdle();

        ResolveDeathUIOverlay();
        BindReturnToArenaButton();

        // Keep the Game Over UI hidden initially
        if (deathUIOverlay != null)
        {
            deathUIOverlay.SetActive(false);
        }
    }

    private void OnDisable()
    {
        CleanupDeathState();
    }

    private void OnDestroy()
    {
        CleanupDeathState();
    }

    private void CleanupDeathState()
    {
        if (deathCoroutine != null)
        {
            StopCoroutine(deathCoroutine);
            deathCoroutine = null;
        }

        deathHandled = false;
        GameplayTimeController.ClearSlowdown(this);
        GameplayTimeController.ReleasePause(this);
    }

    public void OnPlayerDeath()
    {
        if (deathHandled || deathCoroutine != null)
        {
            return;
        }

        deathHandled = true;
        if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
        {
            SaveManager.Instance.ActiveProfile.RecordDeath();
            SaveManager.Instance.SaveActiveProfile();
        }

        RunStateManager.Instance?.ResetRunState();
        deathCoroutine = StartCoroutine(DeathSequenceRoutine());
    }

    private IEnumerator DeathSequenceRoutine()
    {
        float elapsed = 0f;
        float startScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        float targetScale = 0f;

        // CRITICAL: We must use Time.unscaledDeltaTime here because as Time.timeScale 
        // approaches 0, standard Time.deltaTime approaches 0 and would freeze this coroutine.
        while (elapsed < slowDownDuration)
        {
            float newScale = Mathf.Lerp(startScale, targetScale, elapsed / slowDownDuration);
            GameplayTimeController.SetSlowdown(this, newScale);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Lock time scale to absolute zero and restore fixedDeltaTime
        GameplayTimeController.ClearSlowdown(this);
        GameplayTimeController.AcquirePause(this, 0f);

        // Display the Game Over overlay
        ResolveDeathUIOverlay();
        if (deathUIOverlay != null)
        {
            deathUIOverlay.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[PlayerDeathHandler] deathUIOverlay is not assigned and no fallback overlay was found.", this);
        }

        RunStateManager.Instance?.ResetRunState();
        BoonManager.Instance?.ClearRunBoons();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        deathCoroutine = null;
    }

    private void ResolveDeathUIOverlay()
    {
        if (deathUIOverlay != null)
        {
            return;
        }

        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            Transform candidate = transforms[i];
            if (candidate == null)
            {
                continue;
            }

            for (int j = 0; j < DeathOverlayFallbackNames.Length; j++)
            {
                if (string.Equals(candidate.name, DeathOverlayFallbackNames[j], System.StringComparison.OrdinalIgnoreCase))
                {
                    deathUIOverlay = candidate.gameObject;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Clears run boons, restores time scale, marks pending respawn dialogue, and returns to the Arena scene.
    /// </summary>
    public void ReturnToArena()
    {
        RunStateManager.Instance?.ResetRunState();
        RunStateManager.MarkPendingArenaRespawnDialogue();
        BoonManager.Instance?.ClearRunBoons();
        GameplayTimeController.ResetAll();
        SceneManager.LoadScene(arenaSceneName);
    }

    private void BindReturnToArenaButton()
    {
        if (deathUIOverlay == null)
        {
            return;
        }

        Button[] buttons = deathUIOverlay.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button != null && string.Equals(button.name, "ReturnToArenaButton", System.StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(ReturnToArena);
                button.onClick.AddListener(ReturnToArena);
                return;
            }
        }
    }
}
