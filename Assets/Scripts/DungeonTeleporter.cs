using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTeleporter : MonoBehaviour
{
    [Header("Teleport Settings")]
    [SerializeField] private string targetSceneName = "Dungeon 1";
    [SerializeField] private string playerTag = "Player";

    private bool isTransitioning = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isTransitioning) return;

        // Verify if the object touching the trigger is the Player
        Player player = other.GetComponentInParent<Player>();
        if (other.CompareTag(playerTag) || player != null)
        {
            isTransitioning = true;
            PlayerHealth playerHealth = player != null
                ? player.GetComponent<PlayerHealth>()
                : other.GetComponentInParent<PlayerHealth>();
            RunStateManager.PrepareForSceneTransition(targetSceneName, playerHealth);
            Debug.Log($"Teleporting to {targetSceneName}...");
            SceneManager.LoadScene(targetSceneName);
        }
    }
}