using System.Collections;
using Gurindam.Boons;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerDeathHandler : MonoBehaviour
{
    [Header("Death Settings")]
    [Tooltip("How long (in seconds) the game takes to slow down to a complete freeze on death")]
    public float slowDownDuration = 1.5f;

    [Tooltip("The Canvas/Panel UI overlay to enable when the game freezes")]
    public GameObject deathUIOverlay;

    [Header("Scene Flow")]
    [SerializeField] private string arenaSceneName = "Arena";

    private Coroutine deathCoroutine;

    void Start()
    {
        GameplayTimeController.ClearSlowdown(this);
        GameplayTimeController.ReleasePause(this);
        GameplayTimeController.EnsureUnpausedIfIdle();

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

        GameplayTimeController.ClearSlowdown(this);
        GameplayTimeController.ReleasePause(this);
    }

    public void OnPlayerDeath()
    {
        if (deathCoroutine == null)
        {
            deathCoroutine = StartCoroutine(DeathSequenceRoutine());
        }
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
        if (deathUIOverlay != null)
        {
            deathUIOverlay.SetActive(true);
        }

        BoonManager.Instance?.ClearRunBoons();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        deathCoroutine = null;
    }

    /// <summary>
    /// Clears run boons, restores time scale, and returns to the Arena scene.
    /// </summary>
    public void ReturnToArena()
    {
        BoonManager.Instance?.ClearRunBoons();
        GameplayTimeController.ResetAll();
        SceneManager.LoadScene(arenaSceneName);
    }
}
