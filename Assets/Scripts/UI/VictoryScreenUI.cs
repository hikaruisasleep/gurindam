using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Gurindam.Boons;
using Gurindam.Boss.Cindaku;
using Gurindam.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.UI
{
    /// <summary>
    /// Displays the post-boss victory overlay after Cindaku is defeated, records the run clear,
    /// summarizes active boons and Puteri route totals, and routes to Ending, Arena, or Main Menu.
    /// </summary>
    public class VictoryScreenUI : MonoBehaviour
    {
        private static bool pendingVictoryClearRecorded;

        [Header("Root & Timing")]
        [SerializeField] private GameObject root;
        [SerializeField] private float victoryDelaySeconds = 1.5f;

        [Header("Boss Reference (Optional)")]
        [SerializeField] private CindakuBoss boss;

        [Header("Display Texts")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text boonsSummaryText;
        [SerializeField] private TMP_Text routeTotalsText;
        [SerializeField] private TMP_Text clearsCountText;

        [Header("Buttons")]
        [SerializeField] private Button continueButton;
        [SerializeField] private Button returnToArenaButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Scene Names")]
        [SerializeField] private string endingSceneName = "Ending";
        [SerializeField] private string arenaSceneName = "Arena";
        [SerializeField] private string mainMenuSceneName = "mainmenu";

        private CindakuBoss subscribedBoss;
        private CindakuSpawner cachedSpawner;
        private Coroutine delayCoroutine;
        private bool victorySequenceStarted;
        private bool runClearRecorded;
        private bool holdsTimePause;

        public bool IsVictoryVisible => root != null && root.activeSelf;
        public bool HasRecordedRunClear => runClearRecorded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            pendingVictoryClearRecorded = false;
        }

        /// <summary>
        /// Returns true once if VictoryScreenUI already recorded the run clear for the current victory transition.
        /// </summary>
        public static bool ConsumePendingVictoryClearRecorded()
        {
            bool value = pendingVictoryClearRecorded;
            pendingVictoryClearRecorded = false;
            return value;
        }

        private void Awake()
        {
            if (root != null)
            {
                root.SetActive(false);
            }

            WireButtons();
        }

        private void Start()
        {
            TryBindBoss();
            if (subscribedBoss == null)
            {
                cachedSpawner = FindFirstObjectByType<CindakuSpawner>(FindObjectsInactive.Include);
            }
        }

        private void Update()
        {
            if (subscribedBoss == null && !victorySequenceStarted)
            {
                TryBindBoss();
            }
        }

        private void OnDestroy()
        {
            UnbindBoss();
            ReleasePauseIfHeld();
        }

        /// <summary>
        /// Binds this UI to a specific <see cref="CindakuBoss"/> instance.
        /// </summary>
        public void BindBoss(CindakuBoss targetBoss)
        {
            if (targetBoss == null || subscribedBoss == targetBoss)
            {
                return;
            }

            UnbindBoss();
            boss = targetBoss;
            subscribedBoss = targetBoss;
            subscribedBoss.OnBossDefeated += HandleBossDefeated;
        }

        /// <summary>
        /// Invoked when Cindaku is defeated; waits <see cref="victoryDelaySeconds"/> in unscaled time before showing the panel.
        /// </summary>
        public void HandleBossDefeated()
        {
            if (victorySequenceStarted)
            {
                return;
            }

            victorySequenceStarted = true;

            if (!Application.isPlaying || victoryDelaySeconds <= 0f)
            {
                ShowVictoryNow();
                return;
            }

            if (delayCoroutine != null)
            {
                StopCoroutine(delayCoroutine);
            }

            delayCoroutine = StartCoroutine(ShowVictoryAfterDelay());
        }

        /// <summary>
        /// Immediately records the run clear (idempotently), acquires pause, unlocks the cursor, and shows the victory UI.
        /// </summary>
        public void ShowVictoryNow()
        {
            victorySequenceStarted = true;
            RecordRunClearOnce();
            PopulateSummaryTexts();

            if (root != null)
            {
                root.SetActive(true);
            }

            AcquirePauseAndUnlockCursor();
        }

        public void OnContinueClicked()
        {
            TransitionToScene(endingSceneName, resetRunState: false);
        }

        public void OnReturnToArenaClicked()
        {
            pendingVictoryClearRecorded = false;
            TransitionToScene(arenaSceneName, resetRunState: true);
        }

        public void OnMainMenuClicked()
        {
            pendingVictoryClearRecorded = false;
            TransitionToScene(mainMenuSceneName, resetRunState: true);
        }

        private IEnumerator ShowVictoryAfterDelay()
        {
            yield return new WaitForSecondsRealtime(victoryDelaySeconds);
            delayCoroutine = null;
            ShowVictoryNow();
        }

        private void TryBindBoss()
        {
            if (boss != null)
            {
                BindBoss(boss);
                return;
            }

            if (cachedSpawner != null && cachedSpawner.SpawnedBoss != null)
            {
                BindBoss(cachedSpawner.SpawnedBoss);
                return;
            }

            CindakuBoss found = FindFirstObjectByType<CindakuBoss>(FindObjectsInactive.Include);
            if (found != null)
            {
                BindBoss(found);
            }
        }

        private void UnbindBoss()
        {
            if (subscribedBoss != null)
            {
                subscribedBoss.OnBossDefeated -= HandleBossDefeated;
                subscribedBoss = null;
            }
        }

        private void WireButtons()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(OnContinueClicked);
                continueButton.onClick.AddListener(OnContinueClicked);
            }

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

        private void RecordRunClearOnce()
        {
            if (runClearRecorded)
            {
                return;
            }

            runClearRecorded = true;
            if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
            {
                SaveManager.Instance.ActiveProfile.RecordRunClear();
                SaveManager.Instance.SaveActiveProfile();
                pendingVictoryClearRecorded = true;
            }
        }

        private void PopulateSummaryTexts()
        {
            if (titleText != null)
            {
                titleText.text = "CINDAKU VANQUISHED";
            }

            if (boonsSummaryText != null)
            {
                boonsSummaryText.text = BuildBoonsSummaryText();
            }

            if (routeTotalsText != null)
            {
                routeTotalsText.text = BuildRouteTotalsText();
            }

            if (clearsCountText != null)
            {
                int clears = SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null
                    ? SaveManager.Instance.ActiveProfile.runsCleared
                    : 0;
                clearsCountText.text = $"Runs Cleared: {clears}";
            }
        }

        private static string BuildBoonsSummaryText()
        {
            List<BoonManager.ActiveBoonSummary> summaries = BoonManager.Instance != null
                ? BoonManager.Instance.GetActiveBoonSummaries()
                : null;

            if (summaries == null || summaries.Count == 0)
            {
                return "Active Boons: None";
            }

            var sb = new StringBuilder();
            sb.AppendLine("Active Boons:");
            for (int i = 0; i < summaries.Count; i++)
            {
                BoonManager.ActiveBoonSummary summary = summaries[i];
                string boonName = !string.IsNullOrWhiteSpace(summary.Definition.DisplayName)
                    ? summary.Definition.DisplayName
                    : summary.Definition.BoonId.ToString();
                sb.Append("• ").Append(boonName)
                  .Append(" (x").Append(summary.Stacks)
                  .Append(", ").Append(summary.Rarity).Append(')');

                if (i < summaries.Count - 1)
                {
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        private static string BuildRouteTotalsText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Puteri Route Totals:");
            bool anyRoute = false;

            Array princesses = Enum.GetValues(typeof(BoonPrincess));
            for (int i = 0; i < princesses.Length; i++)
            {
                BoonPrincess princess = (BoonPrincess)princesses.GetValue(i);
                int count = 0;
                if (BoonManager.Instance != null)
                {
                    count = BoonManager.Instance.GetPrincessTotalRouteCount(princess);
                }
                else if (SaveManager.Instance != null && SaveManager.Instance.ActiveProfile != null)
                {
                    count = SaveManager.Instance.ActiveProfile.GetPrincessRouteCount(princess.ToString());
                }

                if (count > 0)
                {
                    if (anyRoute)
                    {
                        sb.AppendLine();
                    }

                    sb.Append("• ").Append(princess).Append(": ").Append(count);
                    anyRoute = true;
                }
            }

            if (!anyRoute)
            {
                sb.Append("None recorded yet");
            }

            return sb.ToString();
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

        private void TransitionToScene(string sceneName, bool resetRunState)
        {
            if (resetRunState)
            {
                RunStateManager.Instance?.ResetRunState();
                BoonManager.Instance?.ClearRunBoons();
            }

            ReleasePauseIfHeld();
            GameplayTimeController.ResetAll();

            if (!string.IsNullOrWhiteSpace(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
