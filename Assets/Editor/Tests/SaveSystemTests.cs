using System;
using System.Collections.Generic;
using System.IO;
using Gurindam.SaveSystem;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Gurindam.Tests.EditMode
{
    public class SaveSystemTests
    {
        private readonly List<string> createdProfileIds = new List<string>();
        private GameObject saveManagerGo;
        private SaveManager saveManager;
        private string tempSavesDir;

        [SetUp]
        public void SetUp()
        {
            tempSavesDir = Path.Combine(Path.GetTempPath(), "GurindamSaveTests_" + Guid.NewGuid().ToString("N"));
            SaveProfileStorage.SavesDirectoryOverride = tempSavesDir;

            saveManagerGo = new GameObject("TestSaveManager");
            saveManager = saveManagerGo.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                foreach (string id in createdProfileIds)
                {
                    SaveProfileStorage.Delete(id);
                }
                createdProfileIds.Clear();

                if (saveManagerGo != null)
                {
                    UnityEngine.Object.DestroyImmediate(saveManagerGo);
                }

                if (!string.IsNullOrEmpty(tempSavesDir) && Directory.Exists(tempSavesDir))
                {
                    Directory.Delete(tempSavesDir, true);
                }
            }
            finally
            {
                SaveProfileStorage.SavesDirectoryOverride = null;
            }
        }

        private string NewTestProfileId()
        {
            string id = "test_profile_" + Guid.NewGuid().ToString("N");
            createdProfileIds.Add(id);
            return id;
        }

        [Test]
        public void Storage_SaveAndTryLoad_RoundTripsAllFields()
        {
            string id = NewTestProfileId();
            var data = new SaveProfileData
            {
                profileId = id,
                profileName = "Hang Tuah",
                currentSceneName = "Dungeon 1",
                heritagePoints = 250,
                playTimeSeconds = 42.5f,
                unlockedAbilities = new List<string> { "InkDash", "BrushCombo2" },
                collectedGurindamFragments = new List<string> { "Pasal_01", "Pasal_02" }
            };

            Assert.IsTrue(SaveProfileStorage.Save(data));
            Assert.IsTrue(SaveProfileStorage.Exists(id));

            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData loaded));
            Assert.AreEqual(id, loaded.profileId);
            Assert.AreEqual("Hang Tuah", loaded.profileName);
            Assert.AreEqual("Dungeon 1", loaded.currentSceneName);
            Assert.AreEqual(250, loaded.heritagePoints);
            Assert.AreEqual(42.5f, loaded.playTimeSeconds, 0.001f);
            CollectionAssert.AreEqual(new[] { "InkDash", "BrushCombo2" }, loaded.unlockedAbilities);
            CollectionAssert.AreEqual(new[] { "Pasal_01", "Pasal_02" }, loaded.collectedGurindamFragments);
            Assert.AreNotEqual(DateTime.MinValue, loaded.GetLastPlayedUtc());
        }

        [Test]
        public void Storage_Delete_RemovesProfile()
        {
            string id = NewTestProfileId();
            var data = new SaveProfileData { profileId = id, profileName = "Temp" };
            Assert.IsTrue(SaveProfileStorage.Save(data));
            Assert.IsTrue(SaveProfileStorage.Exists(id));

            Assert.IsTrue(SaveProfileStorage.Delete(id));
            Assert.IsFalse(SaveProfileStorage.Exists(id));
            Assert.IsFalse(SaveProfileStorage.TryLoad(id, out _));
        }

        [Test]
        public void Storage_TryLoad_ReturnsFalseForMissingOrEmptyId()
        {
            Assert.IsFalse(SaveProfileStorage.TryLoad(string.Empty, out _));
            Assert.IsFalse(SaveProfileStorage.TryLoad("non_existent_" + Guid.NewGuid().ToString("N"), out _));
        }

        [Test]
        public void Storage_ListAllProfiles_IncludesCreatedProfile()
        {
            string id = NewTestProfileId();
            SaveProfileStorage.Save(new SaveProfileData { profileId = id, profileName = "Listed" });

            List<SaveProfileData> all = SaveProfileStorage.ListAllProfiles();
            Assert.IsTrue(all.Exists(p => p.profileId == id && p.profileName == "Listed"));
        }

        [Test]
        public void SaveManager_CreateLoadSaveDelete_LifecycleWorks()
        {
            string id = NewTestProfileId();
            bool loadedEventFired = false;
            bool savedEventFired = false;
            bool deletedEventFired = false;

            saveManager.OnProfileLoaded += _ => loadedEventFired = true;
            saveManager.OnProfileSaved += _ => savedEventFired = true;
            saveManager.OnProfileDeleted += deletedId => deletedEventFired = deletedId == id;

            SaveProfileData created = saveManager.CreateProfile(id, "Scholar", "Arena");
            Assert.IsNotNull(created);
            Assert.IsTrue(saveManager.HasActiveProfile);
            Assert.IsTrue(loadedEventFired);

            saveManager.AddHeritagePoints(100);
            saveManager.AddHeritagePoints(-50); // ignored
            Assert.AreEqual(100, saveManager.ActiveProfile.heritagePoints);

            Assert.IsTrue(saveManager.UnlockAbility("Chant_01"));
            Assert.IsFalse(saveManager.UnlockAbility("Chant_01")); // idempotent

            Assert.IsTrue(saveManager.CollectGurindamFragment("Pasal_01"));
            Assert.IsFalse(saveManager.CollectGurindamFragment("Pasal_01")); // idempotent

            saveManager.SetCurrentScene("Dungeon Boss");
            Assert.IsTrue(saveManager.SaveActiveProfile());
            Assert.IsTrue(savedEventFired);

            loadedEventFired = false;
            Assert.IsTrue(saveManager.LoadProfile(id));
            Assert.IsTrue(loadedEventFired);
            Assert.AreEqual(100, saveManager.ActiveProfile.heritagePoints);
            Assert.AreEqual("Dungeon Boss", saveManager.ActiveProfile.currentSceneName);

            Assert.IsTrue(saveManager.DeleteProfile(id));
            Assert.IsTrue(deletedEventFired);
            Assert.IsFalse(saveManager.HasActiveProfile);
        }

        [Test]
        public void Storage_TryLoad_FallsBackToBackupWhenPrimaryCorrupt()
        {
            string id = NewTestProfileId();
            var first = new SaveProfileData { profileId = id, profileName = "First", heritagePoints = 42 };
            var second = new SaveProfileData { profileId = id, profileName = "Second", heritagePoints = 99 };

            Assert.IsTrue(SaveProfileStorage.Save(first));
            Assert.IsTrue(SaveProfileStorage.Save(second));

            string primaryPath = SaveProfileStorage.GetProfilePath(id);
            File.WriteAllText(primaryPath, "{corrupt");

            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData restored));
            Assert.AreEqual("First", restored.profileName);
            Assert.AreEqual(42, restored.heritagePoints);
        }

        [Test]
        public void Storage_TryLoad_RejectsBlankOrUnsupportedSchemaAndSanitizesFields()
        {
            string id = NewTestProfileId();
            Directory.CreateDirectory(SaveProfileStorage.SavesDirectory);
            string path = SaveProfileStorage.GetProfilePath(id);

            File.WriteAllText(path, "{}");
            Assert.IsFalse(SaveProfileStorage.TryLoad(id, out _));

            File.WriteAllText(path, $"{{\"schemaVersion\":999,\"profileId\":\"{id}\"}}");
            Assert.IsFalse(SaveProfileStorage.TryLoad(id, out _));

            File.WriteAllText(path, $"{{\"schemaVersion\":1,\"profileId\":\"{id}\",\"heritagePoints\":-50,\"playTimeSeconds\":-10.0,\"currentSceneName\":\"\"}}");
            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData sanitized));
            Assert.AreEqual(0, sanitized.heritagePoints);
            Assert.AreEqual(0f, sanitized.playTimeSeconds);
            Assert.AreEqual("Arena", sanitized.currentSceneName);
            Assert.IsNotNull(sanitized.seenDialogueSequenceIds);
            Assert.IsNotNull(sanitized.princessRoutes);
        }

        [Test]
        public void Storage_SanitizesReservedNamesAndGuardsNullPath()
        {
            string conPath = SaveProfileStorage.GetProfilePath("CON");
            Assert.IsTrue(conPath.EndsWith("_CON.json", StringComparison.OrdinalIgnoreCase));
            Assert.Throws<ArgumentException>(() => SaveProfileStorage.GetProfilePath(null));
        }

        [Test]
        public void SaveManager_GuardsOverwriteCaseInsensitiveDeleteAndOverflow()
        {
            createdProfileIds.Add("slot1");
            Assert.IsNotNull(saveManager.CreateProfile("slot1", "Scholar", "Arena"));
            Assert.IsNull(saveManager.CreateProfile("slot1", "Duplicate", "Arena"));

            saveManager.AddHeritagePoints(int.MaxValue);
            saveManager.AddHeritagePoints(100);
            Assert.AreEqual(int.MaxValue, saveManager.ActiveProfile.heritagePoints);

            Assert.IsTrue(saveManager.DeleteProfile("SLOT1"));
            Assert.IsFalse(saveManager.HasActiveProfile);
        }

        [Test]
        public void Storage_TryInspectSlot_ReportsEmptyValidRestoredAndCorrupt()
        {
            string id = NewTestProfileId();

            Assert.IsFalse(SaveProfileStorage.TryInspectSlot(id, out SaveSlotStatus emptyStatus, out SaveProfileData emptyData));
            Assert.AreEqual(SaveSlotStatus.Empty, emptyStatus);
            Assert.IsNull(emptyData);

            var first = new SaveProfileData { profileId = id, profileName = "First", heritagePoints = 10 };
            var second = new SaveProfileData { profileId = id, profileName = "Second", heritagePoints = 20 };
            Assert.IsTrue(SaveProfileStorage.Save(first));
            Assert.IsTrue(SaveProfileStorage.Save(second));

            Assert.IsTrue(SaveProfileStorage.TryInspectSlot(id, out SaveSlotStatus validStatus, out SaveProfileData validData));
            Assert.AreEqual(SaveSlotStatus.Valid, validStatus);
            Assert.AreEqual("Second", validData.profileName);

            string primaryPath = SaveProfileStorage.GetProfilePath(id);
            File.WriteAllText(primaryPath, "{corrupt_json");

            Assert.IsTrue(SaveProfileStorage.TryInspectSlot(id, out SaveSlotStatus restoredStatus, out SaveProfileData restoredData));
            Assert.AreEqual(SaveSlotStatus.RestoredFromBackup, restoredStatus);
            Assert.AreEqual("First", restoredData.profileName);

            File.WriteAllText(primaryPath + ".bak", "{\"schemaVersion\":999,\"profileId\":\"" + id + "\"}");
            Assert.IsFalse(SaveProfileStorage.TryInspectSlot(id, out SaveSlotStatus corruptStatus, out SaveProfileData corruptData));
            Assert.AreEqual(SaveSlotStatus.Corrupt, corruptStatus);
            Assert.IsNull(corruptData);
        }

        [Test]
        public void ProfileData_RecordRunClearAndDeath_PersistAndSaturate()
        {
            string id = NewTestProfileId();
            var data = new SaveProfileData { profileId = id, profileName = "Scholar" };

            Assert.AreEqual(1, data.RecordRunClear());
            Assert.AreEqual(2, data.RecordRunClear());
            Assert.AreEqual(1, data.RecordDeath());
            Assert.IsTrue(SaveProfileStorage.Save(data));

            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData loaded));
            Assert.AreEqual(2, loaded.runsCleared);
            Assert.AreEqual(1, loaded.totalDeaths);

            loaded.runsCleared = int.MaxValue;
            loaded.totalDeaths = int.MaxValue;
            Assert.AreEqual(int.MaxValue, loaded.RecordRunClear());
            Assert.AreEqual(int.MaxValue, loaded.RecordDeath());

            string path = SaveProfileStorage.GetProfilePath(id);
            File.WriteAllText(path, $"{{\"schemaVersion\":1,\"profileId\":\"{id}\",\"runsCleared\":-3,\"totalDeaths\":-7}}");
            Assert.IsTrue(SaveProfileStorage.TryLoad(id, out SaveProfileData clamped));
            Assert.AreEqual(0, clamped.runsCleared);
            Assert.AreEqual(0, clamped.totalDeaths);
        }

        [Test]
        public void SaveSelectionUI_CreateLoadDeleteAndCorruptFlowsWork()
        {
            createdProfileIds.Add("slot1");
            createdProfileIds.Add("slot2");
            createdProfileIds.Add("slot3");

            GameObject runStateGo = new GameObject("TestRunStateManager");
            RunStateManager runStateManager = runStateGo.AddComponent<RunStateManager>();
            runStateManager.SavePlayerHealth(45f, true, 1.5f);
            Assert.IsTrue(runStateManager.HasSavedHealthState);

            GameObject uiRoot = CreateTestSaveSelectionUI(out SaveSelectionUI ui, out GameObject statusBanner, out TMP_Text bannerText, out GameObject deleteModal);
            try
            {
                ui.RefreshAllSlots();
                Assert.IsFalse(statusBanner.activeSelf);
                Assert.IsTrue(ui.SlotCards[0].createButton.gameObject.activeSelf);
                Assert.IsFalse(ui.SlotCards[0].loadButton.gameObject.activeSelf);
                Assert.IsFalse(ui.SlotCards[0].deleteButton.gameObject.activeSelf);

                // Create slot1 with custom name
                ui.SlotCards[0].nameInputField.text = "Tun Perak";
                ui.CreateSlot(0);
                Assert.IsTrue(saveManager.HasActiveProfile);
                Assert.AreEqual("slot1", saveManager.ActiveProfile.profileId);
                Assert.AreEqual("Tun Perak", saveManager.ActiveProfile.profileName);
                Assert.IsFalse(runStateManager.HasSavedHealthState);

                // Refresh shows metadata & load/delete buttons
                saveManager.AddHeritagePoints(125);
                saveManager.ActiveProfile.playTimeSeconds = 3661f;
                saveManager.ActiveProfile.RecordRunClear();
                saveManager.ActiveProfile.IncrementPrincessRoute("MayangSari");
                saveManager.SaveActiveProfile();

                ui.RefreshAllSlots();
                Assert.IsFalse(ui.SlotCards[0].createButton.gameObject.activeSelf);
                Assert.IsTrue(ui.SlotCards[0].loadButton.gameObject.activeSelf);
                Assert.IsTrue(ui.SlotCards[0].deleteButton.gameObject.activeSelf);
                Assert.IsTrue(ui.SlotCards[0].metadataText.text.Contains("01:01:01"));
                Assert.IsTrue(ui.SlotCards[0].metadataText.text.Contains("125"));

                // Load slot1 resets stale run state
                runStateManager.SavePlayerHealth(30f, false, 0f);
                ui.LoadSlot(0);
                Assert.IsFalse(runStateManager.HasSavedHealthState);
                Assert.AreEqual("Tun Perak", saveManager.ActiveProfile.profileName);

                // Delete confirmation cancel & confirm
                ui.RequestDeleteSlot(0);
                Assert.IsTrue(deleteModal.activeSelf);
                ui.CancelDelete();
                Assert.IsFalse(deleteModal.activeSelf);
                Assert.IsTrue(SaveProfileStorage.Exists("slot1"));

                ui.RequestDeleteSlot(0);
                Assert.IsTrue(deleteModal.activeSelf);
                ui.ConfirmDelete();
                Assert.IsFalse(deleteModal.activeSelf);
                Assert.IsFalse(SaveProfileStorage.Exists("slot1"));

                // Corrupt slot handling
                Directory.CreateDirectory(SaveProfileStorage.SavesDirectory);
                File.WriteAllText(SaveProfileStorage.GetProfilePath("slot2"), "{broken");
                ui.RefreshAllSlots();
                Assert.IsTrue(statusBanner.activeSelf);
                Assert.IsTrue(bannerText.text.Contains("slot2"));
                Assert.IsFalse(ui.SlotCards[1].loadButton.gameObject.activeSelf);
                Assert.IsTrue(ui.SlotCards[1].deleteButton.gameObject.activeSelf);

                ui.LoadSlot(1);
                Assert.IsFalse(saveManager.HasActiveProfile);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(uiRoot);
                UnityEngine.Object.DestroyImmediate(runStateGo);
            }
        }

        private static GameObject CreateTestSaveSelectionUI(
            out SaveSelectionUI ui,
            out GameObject statusBanner,
            out TMP_Text bannerText,
            out GameObject deleteModal)
        {
            GameObject root = new GameObject("TestSaveSelectionUI", typeof(RectTransform));
            ui = root.AddComponent<SaveSelectionUI>();

            statusBanner = new GameObject("StatusBanner", typeof(RectTransform));
            statusBanner.transform.SetParent(root.transform, false);
            bannerText = statusBanner.AddComponent<TextMeshProUGUI>();

            deleteModal = new GameObject("DeleteModal", typeof(RectTransform));
            deleteModal.transform.SetParent(root.transform, false);
            TMP_Text deleteConfirmText = new GameObject("DeleteConfirmText", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            deleteConfirmText.transform.SetParent(deleteModal.transform, false);
            Button confirmBtn = new GameObject("ConfirmBtn", typeof(RectTransform)).AddComponent<Button>();
            confirmBtn.transform.SetParent(deleteModal.transform, false);
            Button cancelBtn = new GameObject("CancelBtn", typeof(RectTransform)).AddComponent<Button>();
            cancelBtn.transform.SetParent(deleteModal.transform, false);
            Button backBtn = new GameObject("BackBtn", typeof(RectTransform)).AddComponent<Button>();
            backBtn.transform.SetParent(root.transform, false);

            SerializedObject so = new SerializedObject(ui);
            SerializedProperty cardsProp = so.FindProperty("slotCards");
            cardsProp.arraySize = SaveSelectionUI.SlotCount;

            for (int i = 0; i < SaveSelectionUI.SlotCount; i++)
            {
                int slotNum = i + 1;
                GameObject cardGo = new GameObject($"Card_{slotNum}", typeof(RectTransform));
                cardGo.transform.SetParent(root.transform, false);

                TMP_Text header = new GameObject("Header", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                header.transform.SetParent(cardGo.transform, false);
                TMP_Text profileName = new GameObject("ProfileName", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                profileName.transform.SetParent(cardGo.transform, false);
                TMP_Text metadata = new GameObject("Metadata", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                metadata.transform.SetParent(cardGo.transform, false);
                TMP_Text status = new GameObject("Status", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                status.transform.SetParent(cardGo.transform, false);

                TMP_InputField inputField = new GameObject("Input", typeof(RectTransform)).AddComponent<TMP_InputField>();
                inputField.transform.SetParent(cardGo.transform, false);
                TMP_Text inputText = new GameObject("InputText", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                inputText.transform.SetParent(inputField.transform, false);
                inputField.textComponent = inputText;

                Button createBtn = new GameObject("Create", typeof(RectTransform)).AddComponent<Button>();
                createBtn.transform.SetParent(cardGo.transform, false);
                Button loadBtn = new GameObject("Load", typeof(RectTransform)).AddComponent<Button>();
                loadBtn.transform.SetParent(cardGo.transform, false);
                Button deleteBtn = new GameObject("Delete", typeof(RectTransform)).AddComponent<Button>();
                deleteBtn.transform.SetParent(cardGo.transform, false);

                SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("profileId").stringValue = $"slot{slotNum}";
                elem.FindPropertyRelative("defaultProfileName").stringValue = $"Scholar {slotNum}";
                elem.FindPropertyRelative("root").objectReferenceValue = cardGo;
                elem.FindPropertyRelative("slotHeaderText").objectReferenceValue = header;
                elem.FindPropertyRelative("profileNameText").objectReferenceValue = profileName;
                elem.FindPropertyRelative("metadataText").objectReferenceValue = metadata;
                elem.FindPropertyRelative("statusText").objectReferenceValue = status;
                elem.FindPropertyRelative("nameInputField").objectReferenceValue = inputField;
                elem.FindPropertyRelative("createButton").objectReferenceValue = createBtn;
                elem.FindPropertyRelative("loadButton").objectReferenceValue = loadBtn;
                elem.FindPropertyRelative("deleteButton").objectReferenceValue = deleteBtn;
            }

            so.FindProperty("statusBannerRoot").objectReferenceValue = statusBanner;
            so.FindProperty("statusBannerText").objectReferenceValue = bannerText;
            so.FindProperty("deleteConfirmationModal").objectReferenceValue = deleteModal;
            so.FindProperty("deleteConfirmationText").objectReferenceValue = deleteConfirmText;
            so.FindProperty("confirmDeleteButton").objectReferenceValue = confirmBtn;
            so.FindProperty("cancelDeleteButton").objectReferenceValue = cancelBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }
    }
}
