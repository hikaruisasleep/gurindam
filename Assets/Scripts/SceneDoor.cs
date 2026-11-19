using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class SceneDoor : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "Dungeon 2";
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
        if (other.GetComponentInParent<Player>() == null) return;

        isLoading = true;
        SceneManager.LoadScene(targetSceneName);
    }
}