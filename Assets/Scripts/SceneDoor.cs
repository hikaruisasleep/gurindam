using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class SceneDoor : MonoBehaviour
{
    public string targetSceneName;
    [SerializeField] private bool startLocked = true;

    [Tooltip("Optional: glow, particles, or an open-door model that appear on unlock.")]
    [SerializeField] private GameObject[] showWhenUnlocked;

    [Header("Wave Completion Binding")]
    [SerializeField] private bool autoUnlockOnAllWavesCompleted = true;
    [SerializeField] private EnemySpawner enemySpawner;

    private Collider triggerCollider;
    private bool isUnlocked;
    private bool isLoading;

    void Awake()
    {
        triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;
        SetUnlocked(!startLocked);
    }

    private void OnEnable()
    {
        if (!autoUnlockOnAllWavesCompleted || isUnlocked) return;

        if (enemySpawner == null)
        {
            enemySpawner = FindFirstObjectByType<EnemySpawner>();
        }

        if (enemySpawner == null) return;

        if (enemySpawner.CurrentState == EnemySpawner.SpawnerState.Finished)
        {
            Unlock();
            return;
        }

        if (enemySpawner.onAllWavesCompleted == null)
        {
            enemySpawner.onAllWavesCompleted = new UnityEvent();
        }

        enemySpawner.onAllWavesCompleted.RemoveListener(Unlock);
        enemySpawner.onAllWavesCompleted.AddListener(Unlock);
    }

    private void OnDisable()
    {
        if (enemySpawner != null && enemySpawner.onAllWavesCompleted != null)
        {
            enemySpawner.onAllWavesCompleted.RemoveListener(Unlock);
        }
    }

    // Hook this up to EnemySpawner > On All Waves Completed
    public void Unlock()
    {
        if (isUnlocked) return;
        SetUnlocked(true);
    }

    private void SetUnlocked(bool value)
    {
        isUnlocked = value;
        if (triggerCollider != null)
        {
            triggerCollider.enabled = value;
        }

        if (showWhenUnlocked == null) return;

        foreach (GameObject go in showWhenUnlocked)
        {
            if (go != null) go.SetActive(value);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isUnlocked || isLoading) return;
        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;

        isLoading = true;
        RunStateManager.PrepareForSceneTransition(targetSceneName, player.GetComponent<PlayerHealth>());
        SceneManager.LoadScene(targetSceneName);
    }
}