using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Dialogue
{
    /// <summary>
    /// Controls the uGUI dialogue overlay: portrait, nameplate (name + subtitle), and dialogue text.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Speaker")]
        [SerializeField] private Image portraitImage;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text speakerSubtitleText;

        [Header("Body")]
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private GameObject continueIndicator;

        public TMP_Text DialogueText => dialogueText;

        private void Awake()
        {
            Debug.Assert(dialogueText != null, "[DialogueUI] dialogueText is not assigned.", this);
            if (portraitImage != null)
            {
                portraitImage.preserveAspect = true;
            }

            Hide();
        }

        public void Show()
        {
            if (root != null)
            {
                root.SetActive(true);
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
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

            if (root != null)
            {
                root.SetActive(false);
            }
        }

        public void BindLine(DialogueLine line)
        {
            if (line == null)
            {
                return;
            }

            Sprite portrait = line.ResolvePortrait();
            if (portraitImage != null)
            {
                portraitImage.sprite = portrait;
                portraitImage.enabled = portrait != null;
            }

            DialogueSpeaker speaker = line.Speaker;
            if (speakerNameText != null)
            {
                speakerNameText.text = speaker != null ? speaker.DisplayName : string.Empty;
            }

            if (speakerSubtitleText != null)
            {
                string subtitle = speaker != null ? speaker.Subtitle : string.Empty;
                speakerSubtitleText.text = subtitle;
                speakerSubtitleText.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));
            }

            if (dialogueText != null)
            {
                dialogueText.text = line.Text ?? string.Empty;
                dialogueText.maxVisibleCharacters = int.MaxValue;
            }
        }

        public void SetVisibleCharacterCount(int count)
        {
            if (dialogueText != null)
            {
                dialogueText.maxVisibleCharacters = Mathf.Max(0, count);
            }
        }

        public void RevealFullLine()
        {
            if (dialogueText != null)
            {
                dialogueText.maxVisibleCharacters = int.MaxValue;
            }
        }

        public int GetTotalCharacterCount()
        {
            if (dialogueText == null)
            {
                return 0;
            }

            dialogueText.ForceMeshUpdate();
            int parsedCount = dialogueText.textInfo != null ? dialogueText.textInfo.characterCount : 0;
            return parsedCount > 0 ? parsedCount : (dialogueText.text != null ? dialogueText.text.Length : 0);
        }

        public void SetContinueIndicatorVisible(bool visible)
        {
            if (continueIndicator != null)
            {
                continueIndicator.SetActive(visible);
            }
        }
    }
}
