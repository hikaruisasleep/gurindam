using System;
using System.Collections.Generic;
using System.IO;
using Gurindam.SaveSystem;
using NUnit.Framework;
using UnityEngine;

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
    }
}
