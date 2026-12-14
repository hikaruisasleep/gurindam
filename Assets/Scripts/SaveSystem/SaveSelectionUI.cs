using System;
using System.Collections.Generic;
using Gurindam.Boons;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Manages the 3-slot save selection screen: slot metadata display, profile creation,
    /// loading, deletion with confirmation modal, corrupt/backup status banner, and navigation.
    /// </summary>
    public class SaveSelectionUI : MonoBehaviour
    {
        public const int SlotCount = 3;

        [Serializable]
        public class SlotCardUI
        {
            public string profileId = "slot1";
            public string defaultProfileName = "Scholar 1";
            public GameObject root;
            public TMP_Text slotHeaderText;
            public TMP_Text profileNameText;
            public TMP_Text metadataText;
            public TMP_Text statusText;
            public TMP_InputField nameInputField;
            public Button createButton;
            public Button loadButton;
            public Button deleteButton;
        }

        [Header("Slots")]
        [SerializeField] private SlotCardUI[] slotCards = new SlotCardUI[SlotCount]
        {
            new SlotCardUI { profileId = "slot1", defaultProfileName = "Scholar 1" },
            new SlotCardUI { profileId = "slot2", defaultProfileName = "Scholar 2" },
            new SlotCardUI { profileId = "slot3", defaultProfileName = "Scholar 3" }
        };

        [Header("Status Banner")]
        [SerializeField] private GameObject statusBannerRoot;
        [SerializeField] private TMP_Text statusBannerText;

        [Header("Delete Confirmation Modal")]
        [SerializeField] private GameObject deleteConfirmationModal;
        [SerializeField] private TMP_Text deleteConfirmationText;
        [SerializeField] private Button confirmDeleteButton;
        [SerializeField] private Button cancelDeleteButton;

        [Header("Navigation")]
        [SerializeField] private Button backButton;
        [SerializeField] private string gameplaySceneName = "Arena";
        [SerializeField] private string mainMenuSceneName = "mainmenu";

        private int pendingDeleteSlotIndex = -1;
        private bool listenersBound;

        public int PendingDeleteSlotIndex => pendingDeleteSlotIndex;
        public SlotCardUI[] SlotCards => slotCards;

        private void Start()
        {
            BindListeners();
            HideDeleteConfirmation();
            RefreshAllSlots();
        }

        /// <summary>
        /// Binds runtime click listeners to all slot buttons, modal buttons, and the Back button.
        /// Safe to call multiple times without duplicating listeners.
        /// </summary>
        public void BindListeners()
        {
            if (listenersBound)
            {
                return;
            }

            if (slotCards != null)
            {
                for (int i = 0; i < slotCards.Length; i++)
                {
                    SlotCardUI card = slotCards[i];
                    if (card == null)
                    {
                        continue;
                    }

                    int capturedIndex = i;
                    if (card.createButton != null)
                    {
                        card.createButton.onClick.AddListener(() => CreateSlot(capturedIndex));
                    }

                    if (card.loadButton != null)
                    {
                        card.loadButton.onClick.AddListener(() => LoadSlot(capturedIndex));
                    }

                    if (card.deleteButton != null)
                    {
                        card.deleteButton.onClick.AddListener(() => RequestDeleteSlot(capturedIndex));
                    }
                }
            }

            if (confirmDeleteButton != null)
            {
                confirmDeleteButton.onClick.AddListener(ConfirmDelete);
            }

            if (cancelDeleteButton != null)
            {
                cancelDeleteButton.onClick.AddListener(CancelDelete);
            }

            if (backButton != null)
            {
                backButton.onClick.AddListener(GoBack);
            }

            listenersBound = true;
        }

        /// <summary>
        /// Inspects all configured save slots and updates each card and the status banner.
        /// </summary>
        public void RefreshAllSlots()
        {
            var corruptSlots = new List<string>();
            var restoredSlots = new List<string>();

            if (slotCards != null)
            {
                for (int i = 0; i < slotCards.Length; i++)
                {
                    SlotCardUI card = slotCards[i];
                    if (card == null)
                    {
                        continue;
                    }

                    SaveProfileStorage.TryInspectSlot(card.profileId, out SaveSlotStatus status, out SaveProfileData data);
                    ApplySlotCardState(card, i, status, data);

                    if (status == SaveSlotStatus.Corrupt)
                    {
                        corruptSlots.Add(card.profileId);
                    }
                    else if (status == SaveSlotStatus.RestoredFromBackup)
                    {
                        restoredSlots.Add(card.profileId);
                    }
                }
            }

            UpdateInspectionBanner(corruptSlots, restoredSlots);
        }

        /// <summary>
        /// Creates a new save profile in the specified slot using the custom name input, resets run state, and loads Arena.
        /// </summary>
        public void CreateSlot(int slotIndex)
        {
            if (!TryGetSlotCard(slotIndex, out SlotCardUI card))
            {
                return;
            }

            if (SaveProfileStorage.TryInspectSlot(card.profileId, out SaveSlotStatus existingStatus, out _) &&
                existingStatus != SaveSlotStatus.Empty)
            {
                ShowStatusBanner($"Slot '{card.profileId}' is already occupied ({existingStatus}).");
                RefreshAllSlots();
                return;
            }

            SaveManager saveManager = EnsureSaveManager();
            if (saveManager == null)
            {
                ShowStatusBanner("SaveManager is unavailable.");
                return;
            }

            string desiredName = card.nameInputField != null && !string.IsNullOrWhiteSpace(card.nameInputField.text)
                ? card.nameInputField.text.Trim()
                : card.defaultProfileName;

            SaveProfileData created = saveManager.CreateProfile(card.profileId, desiredName, gameplaySceneName);
            if (created == null)
            {
                ShowStatusBanner($"Could not create save profile '{card.profileId}'.");
                RefreshAllSlots();
                return;
            }

            ResetRunStateForNewSession();
            LoadTargetScene(gameplaySceneName);
        }

        /// <summary>
        /// Loads an existing save profile from the specified slot, resets run state, and loads Arena.
        /// </summary>
        public void LoadSlot(int slotIndex)
        {
            if (!TryGetSlotCard(slotIndex, out SlotCardUI card))
            {
                return;
            }

            if (!SaveProfileStorage.TryInspectSlot(card.profileId, out SaveSlotStatus status, out _))
            {
                if (status == SaveSlotStatus.Corrupt)
                {
                    ShowStatusBanner($"Save slot '{card.profileId}' is corrupt and cannot be loaded. Delete it to start fresh.");
                }
                else
                {
                    ShowStatusBanner($"Save slot '{card.profileId}' is empty. Create a profile first.");
                }

                RefreshSlotCardOnly(card, slotIndex);
                return;
            }

            SaveManager saveManager = EnsureSaveManager();
            if (saveManager == null || !saveManager.LoadProfile(card.profileId))
            {
                ShowStatusBanner($"Failed to load save slot '{card.profileId}'.");
                RefreshAllSlots();
                return;
            }

            ResetRunStateForNewSession();
            LoadTargetScene(gameplaySceneName);
        }

        /// <summary>
        /// Opens the delete confirmation modal for the specified slot.
        /// </summary>
        public void RequestDeleteSlot(int slotIndex)
        {
            if (!TryGetSlotCard(slotIndex, out SlotCardUI card))
            {
                return;
            }

            SaveProfileStorage.TryInspectSlot(card.profileId, out SaveSlotStatus status, out SaveProfileData data);
            if (status == SaveSlotStatus.Empty)
            {
                return;
            }

            pendingDeleteSlotIndex = slotIndex;
            string displayName = data != null && !string.IsNullOrWhiteSpace(data.profileName)
                ? data.profileName
                : card.defaultProfileName;

            if (deleteConfirmationText != null)
            {
                deleteConfirmationText.text = status == SaveSlotStatus.Corrupt
                    ? $"Delete corrupt save in '{card.profileId}'? This cannot be undone."
                    : $"Delete '{displayName}' ({card.profileId})? This cannot be undone.";
            }

            if (deleteConfirmationModal != null)
            {
                deleteConfirmationModal.SetActive(true);
            }
        }

        /// <summary>
        /// Confirms and deletes the pending save slot, then refreshes the slot cards.
        /// </summary>
        public void ConfirmDelete()
        {
            if (!TryGetSlotCard(pendingDeleteSlotIndex, out SlotCardUI card))
            {
                HideDeleteConfirmation();
                return;
            }

            SaveManager saveManager = SaveManager.Instance != null
                ? SaveManager.Instance
                : FindFirstObjectByType<SaveManager>(FindObjectsInactive.Include);

            if (saveManager != null)
            {
                saveManager.DeleteProfile(card.profileId);
            }
            else
            {
                SaveProfileStorage.Delete(card.profileId);
            }

            HideDeleteConfirmation();
            RefreshAllSlots();
        }

        /// <summary>
        /// Cancels the pending slot deletion and closes the confirmation modal.
        /// </summary>
        public void CancelDelete()
        {
            HideDeleteConfirmation();
        }

        /// <summary>
        /// Returns to the main menu scene.
        /// </summary>
        public void GoBack()
        {
            LoadTargetScene(mainMenuSceneName);
        }

        /// <summary>
        /// Formats play time in seconds as HH:MM:SS.
        /// </summary>
        public static string FormatPlayTime(float playTimeSeconds)
        {
            if (float.IsNaN(playTimeSeconds) || float.IsInfinity(playTimeSeconds) || playTimeSeconds < 0f)
            {
                playTimeSeconds = 0f;
            }

            int totalSeconds = Mathf.FloorToInt(playTimeSeconds);
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;
            return $"{hours:D2}:{minutes:D2}:{seconds:D2}";
        }

        /// <summary>
        /// Sums all Puteri route selections recorded on the given profile.
        /// </summary>
        public static int GetTotalPuteriRouteCount(SaveProfileData data)
        {
            if (data == null || data.princessRoutes == null)
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < data.princessRoutes.Count; i++)
            {
                PrincessRouteProgress entry = data.princessRoutes[i];
                if (entry != null && entry.selectionsCount > 0)
                {
                    total += entry.selectionsCount;
                }
            }

            return total;
        }

        private void ApplySlotCardState(SlotCardUI card, int slotIndex, SaveSlotStatus status, SaveProfileData data)
        {
            if (card.slotHeaderText != null)
            {
                card.slotHeaderText.text = $"SLOT {slotIndex + 1}";
            }

            bool isEmpty = status == SaveSlotStatus.Empty;
            bool isCorrupt = status == SaveSlotStatus.Corrupt;
            bool isLoadable = status == SaveSlotStatus.Valid || status == SaveSlotStatus.RestoredFromBackup;

            if (card.nameInputField != null)
            {
                card.nameInputField.gameObject.SetActive(isEmpty);
                if (isEmpty && string.IsNullOrWhiteSpace(card.nameInputField.text))
                {
                    card.nameInputField.text = card.defaultProfileName;
                }
            }

            if (card.createButton != null)
            {
                card.createButton.gameObject.SetActive(isEmpty);
            }

            if (card.loadButton != null)
            {
                card.loadButton.gameObject.SetActive(isLoadable);
            }

            if (card.deleteButton != null)
            {
                card.deleteButton.gameObject.SetActive(!isEmpty);
            }

            if (isLoadable && data != null)
            {
                if (card.profileNameText != null)
                {
                    card.profileNameText.text = string.IsNullOrWhiteSpace(data.profileName)
                        ? card.defaultProfileName
                        : data.profileName;
                }

                if (card.metadataText != null)
                {
                    string playTime = FormatPlayTime(data.playTimeSeconds);
                    int puteriRoutes = GetTotalPuteriRouteCount(data);
                    string lastScene = string.IsNullOrWhiteSpace(data.currentSceneName) ? "Arena" : data.currentSceneName;
                    card.metadataText.text =
                        $"Time: {playTime}\n" +
                        $"Heritage Points: {data.heritagePoints}\n" +
                        $"Puteri Routes: {puteriRoutes}\n" +
                        $"Runs Cleared: {data.runsCleared}\n" +
                        $"Last Scene: {lastScene}";
                }

                if (card.statusText != null)
                {
                    card.statusText.text = status == SaveSlotStatus.RestoredFromBackup
                        ? "Restored from Backup"
                        : "Ready";
                }
            }
            else if (isCorrupt)
            {
                if (card.profileNameText != null)
                {
                    card.profileNameText.text = "Corrupt Save";
                }

                if (card.metadataText != null)
                {
                    card.metadataText.text = "Save data could not be validated.\nDelete this slot to start a new profile.";
                }

                if (card.statusText != null)
                {
                    card.statusText.text = "Corrupt";
                }
            }
            else
            {
                if (card.profileNameText != null)
                {
                    card.profileNameText.text = card.defaultProfileName;
                }

                if (card.metadataText != null)
                {
                    card.metadataText.text = "Empty Slot\nEnter a scholar name and create a profile.";
                }

                if (card.statusText != null)
                {
                    card.statusText.text = "Empty";
                }
            }
        }

        private void RefreshSlotCardOnly(SlotCardUI card, int slotIndex)
        {
            SaveProfileStorage.TryInspectSlot(card.profileId, out SaveSlotStatus status, out SaveProfileData data);
            ApplySlotCardState(card, slotIndex, status, data);
        }

        private void UpdateInspectionBanner(List<string> corruptSlots, List<string> restoredSlots)
        {
            if (corruptSlots.Count == 0 && restoredSlots.Count == 0)
            {
                HideStatusBanner();
                return;
            }

            var parts = new List<string>();
            if (corruptSlots.Count > 0)
            {
                parts.Add($"Corrupt save detected in {string.Join(", ", corruptSlots)}. Delete corrupt slots to start fresh.");
            }

            if (restoredSlots.Count > 0)
            {
                parts.Add($"Backup restored for {string.Join(", ", restoredSlots)}.");
            }

            ShowStatusBanner(string.Join(" ", parts));
        }

        private void ShowStatusBanner(string message)
        {
            if (statusBannerText != null)
            {
                statusBannerText.text = message;
            }

            if (statusBannerRoot != null)
            {
                statusBannerRoot.SetActive(true);
            }
        }

        private void HideStatusBanner()
        {
            if (statusBannerText != null)
            {
                statusBannerText.text = string.Empty;
            }

            if (statusBannerRoot != null)
            {
                statusBannerRoot.SetActive(false);
            }
        }

        private void HideDeleteConfirmation()
        {
            pendingDeleteSlotIndex = -1;
            if (deleteConfirmationModal != null)
            {
                deleteConfirmationModal.SetActive(false);
            }
        }

        private bool TryGetSlotCard(int slotIndex, out SlotCardUI card)
        {
            if (slotCards != null && slotIndex >= 0 && slotIndex < slotCards.Length && slotCards[slotIndex] != null)
            {
                card = slotCards[slotIndex];
                return true;
            }

            card = null;
            return false;
        }

        private static SaveManager EnsureSaveManager()
        {
            if (SaveManager.Instance != null)
            {
                return SaveManager.Instance;
            }

            SaveManager existing = FindFirstObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return existing;
            }

            if (!Application.isPlaying)
            {
                return null;
            }

            GameObject go = new GameObject(nameof(SaveManager));
            return go.AddComponent<SaveManager>();
        }

        private static void ResetRunStateForNewSession()
        {
            RunStateManager runState = RunStateManager.Instance != null
                ? RunStateManager.Instance
                : FindFirstObjectByType<RunStateManager>(FindObjectsInactive.Include);
            runState?.ResetRunState();

            BoonManager boonManager = BoonManager.Instance != null
                ? BoonManager.Instance
                : FindFirstObjectByType<BoonManager>(FindObjectsInactive.Include);
            boonManager?.ClearRunBoons();
        }

        private static void LoadTargetScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                return;
            }

            if (Application.isPlaying)
            {
                SceneManager.LoadScene(sceneName);
            }
        }
    }
}
