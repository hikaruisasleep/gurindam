using Gurindam.Boons;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.UI
{
    /// <summary>
    /// Orchestrates the post-victory Ending scene: ensures run-clear persistence, plays the
    /// epilogue dialogue sequence, and presents the Gurindam closing verse, run-clear badge,
    /// credits overlay, and navigation back to Arena or Main Menu.
    /// </summary>
    public class GameEndingController : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField] private DialogueSequence endingSequence;
        [SerializeField] private bool autoStartOnStart = true;

        [Header("Credits Overlay")]
        [SerializeField] private GameObject creditsOverlay;
        [SerializeField] private TMP_Text verseText;
        [SerializeField] private TMP_Text runClearBadgeText;
        [SerializeField] private TMP_Text creditsText;

        [Header("Buttons")]
        [SerializeField] private Button returnToArenaButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Scene Names")]
        [SerializeField] private string arenaSceneName = "Arena";
        [SerializeField] private string mainMenuSceneName = "mainmenu";

        private bool runClearEnsured;
        private bool holdsTimePause;

        public bool IsCreditsVisible => creditsOverlay != null && creditsOverlay.activeSelf;

        private void Awake()
        {
            if (creditsOverlay != null)
            {
                creditsOverlay.SetActive(false);
            }

            WireButtons();
        }

        private void Start()
        {
            if (autoStartOnStart)
            {
                BeginEnding();
            }
        }

        private void OnDestroy()
        {
            ReleasePauseIfHeld();
        }

        /// <summary>
        /// Records the run clear if not already recorded by <see cref="VictoryScreenUI"/>,
        /// then plays <see cref="endingSequence"/> before showing the credits overlay.
        /// </summary>
        public void BeginEnding()
        {
            EnsureRunClearRecorded();

            if (creditsOverlay != null)
            {
                creditsOverlay.SetActive(false);
            }

            if (DialogueManager.Instance != null && endingSequence != null)
            {
                DialogueManager.Instance.StartDialogue(endingSequence, ShowCreditsOverlay);
            }
            else
            {
                ShowCreditsOverlay();
            }
        }

        /// <summary>
        /// Displays the epilogue verse, run-clear badge, and credits overlay, acquiring gameplay pause.
        /// </summary>
        public void ShowCreditsOverlay()
        {
            EnsureRunClearRecorded();
            PopulateCreditsTexts();

            if (creditsOverlay != null)
            {
                creditsOverlay.SetActive(true);
            }

            AcquirePauseAndUnlockCursor();
        }

        public void OnReturnToArenaClicked()
        {
            TransitionToScene(arenaSceneName);
        }

        public void OnMainMenuClicked()
        {
            TransitionToScene(mainMenuSceneName);
        }

        private void EnsureRunClearRecorded()
        {
            if (runClearEnsured)
            {
                return;
            }

            runClearEnsured = true;
            if (VictoryScreenUI.ConsumePendingVictoryClearRecorded())
            {
                return;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
            {
                SaveManager.Instance.ActiveProfile.RecordRunClear();
                SaveManager.Instance.SaveActiveProfile();
            }
        }

        private void PopulateCreditsTexts()
        {
            if (verseText != null && string.IsNullOrWhiteSpace(verseText.text))
            {
                verseText.text =
                    "Barang siapa memegang amanah,\n" +
                    "Sinar gurindam tiada kan punah.\n" +
                    "May the sevenfold light endure.";
            }

            if (runClearBadgeText != null)
            {
                int clears = SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null
                    ? SaveManager.Instance.ActiveProfile.runsCleared
                    : 0;
                runClearBadgeText.text = $"Runs Cleared: {clears}";
            }

            if (creditsText != null && string.IsNullOrWhiteSpace(creditsText.text))
            {
                creditsText.text =
                    "THE ORIGIN OF GURINDAM\n" +
                    "A 3D Action-Roguelite Grounded in Malay Cultural Heritage\n\n" +
                    "Thank you for playing.";
            }
        }

        private void WireButtons()
        {
            if (returnToArenaButton != null)
            {
                returnToArenaButton.onClick.RemoveListener(OnReturnToArenaClicked);
                returnToArenaButton.onClick.AddListener(OnReturnToArenaClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void AcquirePauseAndUnlockCursor()
        {
            if (!holdsTimePause)
            {
                GameplayTimeController.AcquirePause(this, 0f);
                holdsTimePause = true;
            }

            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private void ReleasePauseIfHeld()
        {
            if (holdsTimePause)
            {
                holdsTimePause = false;
                GameplayTimeController.ReleasePause(this);
            }
        }

        private void TransitionToScene(string sceneName)
        {
            RunStateManager.Instance?.ResetRunState();
            BoonManager.Instance?.ClearRunBoons();
            ReleasePauseIfHeld();
            GameplayTimeController.ResetAll();

            if (!string.IsNullOrWhiteSpace(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
