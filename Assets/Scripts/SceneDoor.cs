using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class SceneDoor : MonoBehaviour
{
    public string targetSceneName;
    [SerializeField] private bool startLocked = true;

    [Tooltip("Optional: glow, particles, or an open-door model that appear on unlock.")]
    [SerializeField] private GameObject[] showWhenUnlocked;

    private Collider triggerCollider;
    private bool isUnlocked;
    private bool isLoading;

    void Awake()
    {
        triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;
        SetUnlocked(!startLocked);
    }

    // Hook this up to EnemySpawner > On All Waves Completed
    public void Unlock()
    {
        SetUnlocked(true);
    }

    private void SetUnlocked(bool value)
    {
        isUnlocked = value;
        triggerCollider.enabled = value;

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