using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Gurindam.Boons;
using Gurindam.SaveSystem;
using Gurindam.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Gurindam.Tests.EditMode
{
    public class VictoryAndEndingTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private string tempSavesDir;
        private SaveManager saveManager;

        [SetUp]
        public void SetUp()
        {
            GameplayTimeController.ResetAll();
            VictoryScreenUI.ConsumePendingVictoryClearRecorded();

            tempSavesDir = Path.Combine(Path.GetTempPath(), "GurindamVictoryTests_" + Guid.NewGuid().ToString("N"));
            SaveProfileStorage.SavesDirectoryOverride = tempSavesDir;

            GameObject saveGo = TrackObject(new GameObject("TestSaveManager"));
            saveManager = saveGo.AddComponent<SaveManager>();
            SetSaveManagerInstance(saveManager);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                SetSaveManagerInstance(null);
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();

                GameplayTimeController.ResetAll();
                VictoryScreenUI.ConsumePendingVictoryClearRecorded();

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

        [Test]
        public void BoonManager_GetActiveBoonSummaries_ReturnsStacksAndRarityAndClears()
        {
            GameObject boonGo = TrackObject(new GameObject("TestBoonManager"));
            BoonManager boonManager = boonGo.AddComponent<BoonManager>();

            BoonDefinition mayang = CreateBoonDefinition(BoonPrincess.MayangSari, BoonId.Mayang_MaxHealth, "Banyan Heart");
            BoonDefinition melur = CreateBoonDefinition(BoonPrincess.MelurSari, BoonId.Melur_MeleeDamage, "Jasmine Edge");

            boonManager.GrantBoon(melur, BoonRarity.Common);
            boonManager.GrantBoon(mayang, BoonRarity.Rare);
            boonManager.GrantBoon(mayang, BoonRarity.Epic);

            List<BoonManager.ActiveBoonSummary> summaries = boonManager.GetActiveBoonSummaries();
            Assert.AreEqual(2, summaries.Count);

            Assert.AreSame(mayang, summaries[0].Definition);
            Assert.AreEqual(2, summaries[0].Stacks);
            Assert.AreEqual(BoonRarity.Epic, summaries[0].Rarity);

            Assert.AreSame(melur, summaries[1].Definition);
            Assert.AreEqual(1, summaries[1].Stacks);
            Assert.AreEqual(BoonRarity.Common, summaries[1].Rarity);

            boonManager.ClearRunBoons();
            Assert.AreEqual(0, boonManager.GetActiveBoonSummaries().Count);
        }

        [Test]
        public void VictoryScreenUI_DefeatHandling_RecordsRunClearOnceAndReleasesPauseOnDestroy()
        {
            saveManager.CreateProfile("test_victory", "Scholar");

            GameObject canvasGo = TrackObject(new GameObject("VictoryCanvas"));
            GameObject rootGo = TrackObject(new GameObject("VictoryRoot"));
            rootGo.transform.SetParent(canvasGo.transform, false);
            rootGo.SetActive(false);

            TMP_Text titleText = CreateTmpText("TitleText", rootGo.transform);
            TMP_Text clearsText = CreateTmpText("ClearsText", rootGo.transform);
            TMP_Text boonsText = CreateTmpText("BoonsText", rootGo.transform);
            TMP_Text routesText = CreateTmpText("RoutesText", rootGo.transform);

            VictoryScreenUI victoryUi = canvasGo.AddComponent<VictoryScreenUI>();
            SerializedObject so = new SerializedObject(victoryUi);
            so.FindProperty("root").objectReferenceValue = rootGo;
            so.FindProperty("victoryDelaySeconds").floatValue = 0f;
            so.FindProperty("titleText").objectReferenceValue = titleText;
            so.FindProperty("clearsCountText").objectReferenceValue = clearsText;
            so.FindProperty("boonsSummaryText").objectReferenceValue = boonsText;
            so.FindProperty("routeTotalsText").objectReferenceValue = routesText;
            so.ApplyModifiedPropertiesWithoutUndo();

            victoryUi.HandleBossDefeated();

            Assert.IsTrue(victoryUi.IsVictoryVisible);
            Assert.IsTrue(victoryUi.HasRecordedRunClear);
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);
            Assert.IsTrue(GameplayTimeController.IsPausedBy(victoryUi));
            StringAssert.Contains("1", clearsText.text);

            // Second defeat trigger must remain idempotent.
            victoryUi.HandleBossDefeated();
            victoryUi.ShowVictoryNow();
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);

            InvokeOnDestroy(victoryUi);
            UnityEngine.Object.DestroyImmediate(canvasGo);
            Assert.IsFalse(GameplayTimeController.IsPausedBy(victoryUi));
        }

        [Test]
        public void GameEndingController_CreditsTransition_RecordsClearOnceAndReleasesPauseOnDestroy()
        {
            saveManager.CreateProfile("test_ending", "Scholar");

            GameObject endingGo = TrackObject(new GameObject("GameEndingCanvas"));
            GameObject creditsOverlay = TrackObject(new GameObject("CreditsOverlay"));
            creditsOverlay.transform.SetParent(endingGo.transform, false);
            creditsOverlay.SetActive(false);

            TMP_Text verseText = CreateTmpText("VerseText", creditsOverlay.transform);
            TMP_Text badgeText = CreateTmpText("BadgeText", creditsOverlay.transform);
            TMP_Text creditsText = CreateTmpText("CreditsText", creditsOverlay.transform);

            GameEndingController controller = endingGo.AddComponent<GameEndingController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("autoStartOnStart").boolValue = false;
            so.FindProperty("creditsOverlay").objectReferenceValue = creditsOverlay;
            so.FindProperty("verseText").objectReferenceValue = verseText;
            so.FindProperty("runClearBadgeText").objectReferenceValue = badgeText;
            so.FindProperty("creditsText").objectReferenceValue = creditsText;
            so.ApplyModifiedPropertiesWithoutUndo();

            controller.BeginEnding();

            Assert.IsTrue(controller.IsCreditsVisible);
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);
            Assert.IsTrue(GameplayTimeController.IsPausedBy(controller));
            StringAssert.Contains("1", badgeText.text);

            // Calling ShowCreditsOverlay again must not double-increment runsCleared.
            controller.ShowCreditsOverlay();
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);

            InvokeOnDestroy(controller);
            UnityEngine.Object.DestroyImmediate(endingGo);
            Assert.IsFalse(GameplayTimeController.IsPausedBy(controller));
        }

        [Test]
        public void GameEndingController_DoesNotDoubleCountAfterVictoryScreenRecordedClear()
        {
            saveManager.CreateProfile("test_victory_to_ending", "Scholar");

            GameObject victoryGo = TrackObject(new GameObject("VictoryCanvas"));
            GameObject victoryRoot = TrackObject(new GameObject("VictoryRoot"));
            victoryRoot.transform.SetParent(victoryGo.transform, false);
            VictoryScreenUI victoryUi = victoryGo.AddComponent<VictoryScreenUI>();
            SerializedObject vso = new SerializedObject(victoryUi);
            vso.FindProperty("root").objectReferenceValue = victoryRoot;
            vso.FindProperty("victoryDelaySeconds").floatValue = 0f;
            vso.ApplyModifiedPropertiesWithoutUndo();

            victoryUi.ShowVictoryNow();
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);

            GameObject endingGo = TrackObject(new GameObject("GameEndingCanvas"));
            GameObject creditsOverlay = TrackObject(new GameObject("CreditsOverlay"));
            creditsOverlay.transform.SetParent(endingGo.transform, false);
            GameEndingController controller = endingGo.AddComponent<GameEndingController>();
            SerializedObject eso = new SerializedObject(controller);
            eso.FindProperty("autoStartOnStart").boolValue = false;
            eso.FindProperty("creditsOverlay").objectReferenceValue = creditsOverlay;
            eso.ApplyModifiedPropertiesWithoutUndo();

            controller.BeginEnding();

            Assert.IsTrue(controller.IsCreditsVisible);
            Assert.AreEqual(1, saveManager.ActiveProfile.runsCleared);
        }

        private BoonDefinition CreateBoonDefinition(BoonPrincess princess, BoonId boonId, string displayName)
        {
            BoonDefinition def = TrackObject(ScriptableObject.CreateInstance<BoonDefinition>());
            SerializedObject so = new SerializedObject(def);
            so.FindProperty("princess").enumValueIndex = (int)princess;
            so.FindProperty("boonId").enumValueIndex = GetEnumIndex(typeof(BoonId), boonId);
            so.FindProperty("displayName").stringValue = displayName;
            so.ApplyModifiedPropertiesWithoutUndo();
            return def;
        }

        private static int GetEnumIndex(Type enumType, object enumValue)
        {
            Array values = Enum.GetValues(enumType);
            for (int i = 0; i < values.Length; i++)
            {
                if (Equals(values.GetValue(i), enumValue))
                {
                    return i;
                }
            }
            return 0;
        }

        private TMP_Text CreateTmpText(string name, Transform parent)
        {
            GameObject go = TrackObject(new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)));
            go.transform.SetParent(parent, false);
            return go.GetComponent<TextMeshProUGUI>();
        }

        private static void InvokeOnDestroy(MonoBehaviour target)
        {
            target?.GetType()
                .GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(target, null);
        }

        private static void SetSaveManagerInstance(SaveManager instance)
        {
            typeof(SaveManager)
                .GetProperty(nameof(SaveManager.Instance), BindingFlags.Public | BindingFlags.Static)
                ?.SetValue(null, instance);
        }

        private T TrackObject<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                createdObjects.Add(obj);
            }
            return obj;
        }
    }
}
