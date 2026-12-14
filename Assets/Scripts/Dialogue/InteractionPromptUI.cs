using TMPro;
using UnityEngine;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Controls the non-blocking bottom-center uGUI prompt pill for hub NPC interactions.
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text promptText;

        public bool IsVisible => root != null
            ? root.activeSelf
            : (canvasGroup != null && canvasGroup.alpha > 0.01f);

        public string CurrentText => promptText != null ? promptText.text : string.Empty;

        private void Awake()
        {
            Debug.Assert(promptText != null, "[InteractionPromptUI] promptText is not assigned.", this);
            Hide();
        }

        public void Show(string text)
        {
            if (promptText != null)
            {
                promptText.text = text ?? string.Empty;
            }

            if (root != null && !root.activeSelf)
            {
                root.SetActive(true);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        public void Hide()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (root != null && root.activeSelf)
            {
                root.SetActive(false);
            }
        }
    }
}
