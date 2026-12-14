using System;
using System.Collections.Generic;
using System.IO;
using Gurindam.Boons;
using Gurindam.Dialogue;
using Gurindam.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gurindam.Tests.EditMode
{
    public class BoonDialogueAssetIntegrityTests
    {
        private const string SequencesFolder = "Assets/ScriptableObjects/Dialogue/Sequences";
        private const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";
        private const string GameManagerPrefabPath = "Assets/Prefabs/Game Manager.prefab";

        private static readonly string[] DungeonScenePaths =
        {
            "Assets/Scenes/Dungeon/Dungeon 1.unity",
            "Assets/Scenes/Dungeon/Dungeon 2.unity",
            "Assets/Scenes/Dungeon/Dungeon 3.unity",
            "Assets/Scenes/Dungeon/Dungeon 4.unity",
            "Assets/Scenes/Dungeon/Dungeon 5.unity"
        };

        private string tempSavesDir;

        [SetUp]
        public void SetUp()
        {
            tempSavesDir = Path.Combine(Path.GetTempPath(), "GurindamBoonDialogueTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSavesDir);
            SaveProfileStorage.SavesDirectoryOverride = tempSavesDir;
        }

        [TearDown]
        public void TearDown()
        {
            SaveProfileStorage.SavesDirectoryOverride = null;
            if (!string.IsNullOrEmpty(tempSavesDir) && Directory.Exists(tempSavesDir))
            {
                Directory.Delete(tempSavesDir, true);
            }
        }

        [Test]
        public void LeanBoonSequences_AllSevenPuteriExistWithValidFieldsAndSpeakers()
        {
            BoonPrincess[] allPrincesses = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));
            Assert.AreEqual(7, allPrincesses.Length, "Expected exactly 7 Puteri in BoonPrincess enum.");

            for (int i = 0; i < allPrincesses.Length; i++)
            {
                BoonPrincess princess = allPrincesses[i];
                string speakerPath = $"{SpeakersFolder}/Speaker_{princess}.asset";
                DialogueSpeaker expectedSpeaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(speakerPath);
                Assert.IsNotNull(expectedSpeaker, $"Missing speaker asset at '{speakerPath}'.");

                ValidateLeanSequence(princess, "Intro", expectedMinRoute: 0, expectedPlayOnce: false, expectedSpeaker);
                ValidateLeanSequence(princess, "Route1", expectedMinRoute: 1, expectedPlayOnce: true, expectedSpeaker);
                ValidateLeanSequence(princess, "Route2", expectedMinRoute: 3, expectedPlayOnce: true, expectedSpeaker);
            }
        }

        [Test]
        public void AllDialogueSequences_HaveGloballyUniqueNonEmptySequenceIds()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSequence", new[] { SequencesFolder });
            Assert.GreaterOrEqual(guids.Length, 21, "Expected at least 21 Lean boon DialogueSequence assets.");

            var seenIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
                Assert.IsNotNull(seq, $"Failed to load DialogueSequence at '{path}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(seq.SequenceId), $"Empty sequenceId on '{path}'.");

                if (seenIds.TryGetValue(seq.SequenceId, out string existingPath))
                {
                    Assert.Fail($"Duplicate sequenceId '{seq.SequenceId}' found on '{path}' and '{existingPath}'.");
                }

                seenIds[seq.SequenceId] = path;
            }
        }

        [Test]
        public void LeanBoonSequences_ProgressionSimulation_SelectsExpectedTiersAndNeverReturnsNull()
        {
            BoonPrincess[] allPrincesses = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));

            for (int i = 0; i < allPrincesses.Length; i++)
            {
                BoonPrincess princess = allPrincesses[i];
                DialogueSequence intro = LoadBoonSequence(princess, "Intro");
                DialogueSequence route1 = LoadBoonSequence(princess, "Route1");
                DialogueSequence route2 = LoadBoonSequence(princess, "Route2");

                // Canonical wiring order: [Route2, Route1, Intro] (repeatable fallback Intro LAST)
                var pool = new List<DialogueSequence> { route2, route1, intro };

                string profileId = $"boon_prog_{princess}_{Guid.NewGuid():N}";
                var profile = new SaveProfileData
                {
                    profileId = profileId,
                    profileName = "Scholar"
                };

                // routeCount 0 (fresh) -> Intro
                DialogueSequence pick0 = DialogueSequenceSelector.SelectBestSequence(pool, 0, profile.HasSeenDialogue);
                Assert.AreSame(intro, pick0, $"{princess} routeCount=0 fresh should select Intro.");
                profile.MarkDialogueSeen(pick0.SequenceId);

                // routeCount 0 (interrupted before boon pick) -> Intro (never null)
                DialogueSequence pick0Repeat = DialogueSequenceSelector.SelectBestSequence(pool, 0, profile.HasSeenDialogue);
                Assert.AreSame(intro, pick0Repeat, $"{princess} routeCount=0 after Intro seen must still return Intro.");

                // routeCount 1 -> Route1
                DialogueSequence pick1 = DialogueSequenceSelector.SelectBestSequence(pool, 1, profile.HasSeenDialogue);
                Assert.AreSame(route1, pick1, $"{princess} routeCount=1 should select Route1.");
                profile.MarkDialogueSeen(pick1.SequenceId);

                // routeCount 2 -> Intro repeatable fallback (never null)
                DialogueSequence pick2 = DialogueSequenceSelector.SelectBestSequence(pool, 2, profile.HasSeenDialogue);
                Assert.AreSame(intro, pick2, $"{princess} routeCount=2 after Route1 seen should fall back to Intro.");

                // routeCount 3 -> Route2
                DialogueSequence pick3 = DialogueSequenceSelector.SelectBestSequence(pool, 3, profile.HasSeenDialogue);
                Assert.AreSame(route2, pick3, $"{princess} routeCount=3 should select Route2.");
                profile.MarkDialogueSeen(pick3.SequenceId);

                // routeCount 4 -> Intro repeatable fallback (never null)
                DialogueSequence pick4 = DialogueSequenceSelector.SelectBestSequence(pool, 4, profile.HasSeenDialogue);
                Assert.AreSame(intro, pick4, $"{princess} routeCount=4 after Route2 seen should fall back to Intro.");

                // Verify seen IDs persist cleanly through SaveProfileStorage in isolated temp dir
                Assert.IsTrue(SaveProfileStorage.Save(profile), $"Failed to save test profile for {princess}.");
                Assert.IsTrue(SaveProfileStorage.TryLoad(profileId, out SaveProfileData loaded), $"Failed to reload test profile for {princess}.");
                Assert.IsTrue(loaded.HasSeenDialogue(intro.SequenceId));
                Assert.IsTrue(loaded.HasSeenDialogue(route1.SequenceId));
                Assert.IsTrue(loaded.HasSeenDialogue(route2.SequenceId));
            }
        }

        [Test]
        public void GameManagerPrefab_HasBoonManager_AndNoDuplicateBoonOrbSpawner()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GameManagerPrefabPath);
            Assert.IsNotNull(prefab, $"Missing prefab at '{GameManagerPrefabPath}'.");
            Assert.IsNull(prefab.GetComponent<BoonManager>(), "Game Manager.prefab root must NOT carry BoonManager (must live on a dedicated child GameObject).");
            BoonManager childBoonManager = prefab.GetComponentInChildren<BoonManager>(true);
            Assert.IsNotNull(childBoonManager, "Game Manager.prefab must carry BoonManager on a child GameObject.");
            Assert.AreNotSame(prefab, childBoonManager.gameObject, "BoonManager must live on a dedicated child GameObject of Game Manager.prefab.");
            Assert.IsNull(prefab.GetComponentInChildren<BoonOrbSpawner>(true), "Game Manager.prefab must NOT carry a duplicate BoonOrbSpawner.");
        }

        [Test]
        public void DungeonScenes_BoonOrbSpawnerWiredWithAllSevenPuteri_AndNoBoonManagerOnEnemySpawner()
        {
            BoonPrincess[] allPrincesses = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));

            for (int s = 0; s < DungeonScenePaths.Length; s++)
            {
                string scenePath = DungeonScenePaths[s];
                bool alreadyLoaded = false;
                Scene existingScene = SceneManager.GetSceneByPath(scenePath);
                if (existingScene.IsValid() && existingScene.isLoaded)
                {
                    alreadyLoaded = true;
                }

                Scene scene = alreadyLoaded
                    ? existingScene
                    : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

                try
                {
                    var enemySpawners = new List<EnemySpawner>();
                    var orbSpawners = new List<BoonOrbSpawner>();
                    var boonManagers = new List<BoonManager>();
                    GameObject[] roots = scene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length; r++)
                    {
                        enemySpawners.AddRange(roots[r].GetComponentsInChildren<EnemySpawner>(true));
                        orbSpawners.AddRange(roots[r].GetComponentsInChildren<BoonOrbSpawner>(true));
                        boonManagers.AddRange(roots[r].GetComponentsInChildren<BoonManager>(true));
                    }

                    Assert.AreEqual(1, enemySpawners.Count, $"Expected 1 EnemySpawner in '{scenePath}'.");
                    Assert.AreEqual(1, orbSpawners.Count, $"Expected exactly 1 BoonOrbSpawner in '{scenePath}'.");
                    Assert.AreSame(enemySpawners[0].gameObject, orbSpawners[0].gameObject, $"BoonOrbSpawner must live on EnemySpawner in '{scenePath}'.");
                    Assert.IsNull(enemySpawners[0].GetComponent<BoonManager>(), $"EnemySpawner root must NOT carry BoonManager in '{scenePath}'.");
                    Assert.AreEqual(1, boonManagers.Count, $"Expected exactly 1 BoonManager in '{scenePath}'.");
                    Assert.AreNotSame(enemySpawners[0].gameObject, boonManagers[0].gameObject, $"BoonManager must live on its own child GameObject, not EnemySpawner root, in '{scenePath}'.");

                    SerializedObject so = new SerializedObject(orbSpawners[0]);
                    SerializedProperty poolsProp = so.FindProperty("princessDialogues");
                    Assert.AreEqual(allPrincesses.Length, poolsProp.arraySize, $"Expected 7 princess dialogue pools in '{scenePath}'.");

                    var foundPrincesses = new HashSet<BoonPrincess>();
                    for (int p = 0; p < poolsProp.arraySize; p++)
                    {
                        SerializedProperty poolElem = poolsProp.GetArrayElementAtIndex(p);
                        int enumIndex = poolElem.FindPropertyRelative("princess").enumValueIndex;
                        Assert.IsTrue(enumIndex >= 0 && enumIndex < allPrincesses.Length, $"Invalid BoonPrincess enum index in '{scenePath}'.");
                        BoonPrincess princess = allPrincesses[enumIndex];
                        Assert.IsTrue(foundPrincesses.Add(princess), $"Duplicate princess pool '{princess}' in '{scenePath}'.");

                        SerializedProperty seqsProp = poolElem.FindPropertyRelative("sequences");
                        Assert.AreEqual(3, seqsProp.arraySize, $"Expected 3 Lean sequences for {princess} in '{scenePath}'.");

                        DialogueSequence first = seqsProp.GetArrayElementAtIndex(0).objectReferenceValue as DialogueSequence;
                        DialogueSequence second = seqsProp.GetArrayElementAtIndex(1).objectReferenceValue as DialogueSequence;
                        DialogueSequence last = seqsProp.GetArrayElementAtIndex(2).objectReferenceValue as DialogueSequence;

                        Assert.IsNotNull(first, $"Null sequence[0] for {princess} in '{scenePath}'.");
                        Assert.IsNotNull(second, $"Null sequence[1] for {princess} in '{scenePath}'.");
                        Assert.IsNotNull(last, $"Null sequence[2] for {princess} in '{scenePath}'.");

                        Assert.AreEqual(3, first.MinRouteCount, $"Expected Route2 (minRoute=3) first for {princess} in '{scenePath}'.");
                        Assert.AreEqual(1, second.MinRouteCount, $"Expected Route1 (minRoute=1) second for {princess} in '{scenePath}'.");
                        Assert.AreEqual(0, last.MinRouteCount, $"Expected Intro (minRoute=0) last for {princess} in '{scenePath}'.");
                        Assert.IsFalse(last.PlayOnce, $"Repeatable Intro fallback must have playOnce=false for {princess} in '{scenePath}'.");
                    }
                }
                finally
                {
                    if (!alreadyLoaded && scene.IsValid() && scene.isLoaded)
                    {
                        EditorSceneManager.CloseScene(scene, true);
                    }
                }
            }
        }

        private static DialogueSequence LoadBoonSequence(BoonPrincess princess, string tierSuffix)
        {
            string path = $"{SequencesFolder}/Seq_{princess}_{tierSuffix}.asset";
            DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(path);
            Assert.IsNotNull(seq, $"Missing DialogueSequence asset at '{path}'.");
            return seq;
        }

        private static void ValidateLeanSequence(
            BoonPrincess princess,
            string tierSuffix,
            int expectedMinRoute,
            bool expectedPlayOnce,
            DialogueSpeaker expectedSpeaker)
        {
            DialogueSequence seq = LoadBoonSequence(princess, tierSuffix);
            Assert.IsFalse(string.IsNullOrWhiteSpace(seq.SequenceId), $"Empty sequenceId on Seq_{princess}_{tierSuffix}.");
            Assert.IsFalse(seq.SequenceId.StartsWith("hub_", StringComparison.OrdinalIgnoreCase), $"Boon sequenceId must not use 'hub_' prefix on Seq_{princess}_{tierSuffix}.");
            Assert.IsTrue(seq.PauseGameplay, $"PauseGameplay must be true on Seq_{princess}_{tierSuffix}.");
            Assert.AreEqual(expectedMinRoute, seq.MinRouteCount, $"Unexpected MinRouteCount on Seq_{princess}_{tierSuffix}.");
            Assert.AreEqual(expectedPlayOnce, seq.PlayOnce, $"Unexpected PlayOnce on Seq_{princess}_{tierSuffix}.");
            Assert.IsNotNull(seq.Lines, $"Null Lines list on Seq_{princess}_{tierSuffix}.");
            Assert.GreaterOrEqual(seq.Lines.Count, 1, $"Expected at least 1 line on Seq_{princess}_{tierSuffix}.");

            for (int i = 0; i < seq.Lines.Count; i++)
            {
                DialogueLine line = seq.Lines[i];
                Assert.IsNotNull(line, $"Null line[{i}] on Seq_{princess}_{tierSuffix}.");
                Assert.AreSame(expectedSpeaker, line.Speaker, $"Unexpected speaker on Seq_{princess}_{tierSuffix} line[{i}].");
                Assert.IsNull(line.PortraitOverride, $"PortraitOverride must be null on Seq_{princess}_{tierSuffix} line[{i}] so Speaker.DefaultPortrait is used.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(line.Text), $"Empty text on Seq_{princess}_{tierSuffix} line[{i}].");
            }
        }
    }
}
