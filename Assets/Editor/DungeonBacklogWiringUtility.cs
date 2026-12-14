using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.Dialogue;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Idempotently wires Dialogue, Puteri Tujuh Boons, mixed enemy archetypes, and SpawnPatterns
    /// across Dungeon 1-5 and Dungeon Boss while preserving existing SceneDoor wiring.
    /// </summary>
    public static class DungeonBacklogWiringUtility
    {
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const string GameManagerPrefabPath = "Assets/Prefabs/Game Manager.prefab";
        private const string DialogueCanvasPrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";
        private const string BoonSelectionCanvasPrefabPath = "Assets/Prefabs/UI/BoonSelectionCanvas.prefab";
        private const string BoonOrbPrefabPath = "Assets/Prefabs/Boons/BoonOrb.prefab";

        private const string GoblinPrefabPath = "Assets/Prefabs/Enemy_Goblin.prefab";
        private const string DurjanaPrefabPath = "Assets/Prefabs/Enemy_Durjana.prefab";
        private const string ChargerPrefabPath = "Assets/Prefabs/Enemies/Enemy_Charger.prefab";
        private const string BrutePrefabPath = "Assets/Prefabs/Enemies/Enemy_Brute.prefab";

        private const string SeqMayangIntroPath = "Assets/ScriptableObjects/Dialogue/Sequences/Seq_MayangSari_Intro.asset";
        private const string SeqMayangRoute1Path = "Assets/ScriptableObjects/Dialogue/Sequences/Seq_MayangSari_Route1.asset";
        private const string SeqMelurIntroPath = "Assets/ScriptableObjects/Dialogue/Sequences/Seq_MelurSari_Intro.asset";
        private const string SeqKenangaIntroPath = "Assets/ScriptableObjects/Dialogue/Sequences/Seq_KenangaWangi_Intro.asset";

        private struct EntrySpec
        {
            public string PrefabPath;
            public int Count;
            public EntrySpec(string prefabPath, int count)
            {
                PrefabPath = prefabPath;
                Count = count;
            }
        }

        private struct WaveSpec
        {
            public string Name;
            public SpawnPattern Pattern;
            public EntrySpec[] Entries;
            public WaveSpec(string name, SpawnPattern pattern, params EntrySpec[] entries)
            {
                Name = name;
                Pattern = pattern;
                Entries = entries;
            }
        }

        private static readonly string[] DungeonScenePaths =
        {
            "Assets/Scenes/Dungeon/Dungeon 1.unity",
            "Assets/Scenes/Dungeon/Dungeon 2.unity",
            "Assets/Scenes/Dungeon/Dungeon 3.unity",
            "Assets/Scenes/Dungeon/Dungeon 4.unity",
            "Assets/Scenes/Dungeon/Dungeon 5.unity"
        };

        [MenuItem("Gurindam/Dungeon/Repair SceneDoor Event Wiring")]
        public static void RepairAllDungeonDoorEvents()
        {
            string originalScene = SceneManager.GetActiveScene().path;
            try
            {
                for (int i = 0; i < DungeonScenePaths.Length; i++)
                {
                    Scene scene = EditorSceneManager.OpenScene(DungeonScenePaths[i], OpenSceneMode.Single);
                    EnemySpawner spawner = Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
                    if (RepairSceneDoorEventWiring(spawner))
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }

                AssetDatabase.SaveAssets();
                Debug.Log("[DungeonBacklogWiringUtility] Repaired EnemySpawner.onAllWavesCompleted -> SceneDoor.Unlock across Dungeons 1-5.");
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScene))
                {
                    EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
                }
            }
        }

        [MenuItem("Gurindam/Dungeon/Wire Backlog Systems Across Dungeons")]
        public static void WireAllDungeons()
        {
            UpdatePrefabs();

            string originalScene = SceneManager.GetActiveScene().path;
            try
            {
                ConfigureDungeonScene("Assets/Scenes/Dungeon/Dungeon 1.unity", new[]
                {
                    new WaveSpec("Wave 1", SpawnPattern.Arc, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(DurjanaPrefabPath, 2)),
                    new WaveSpec("Wave 2", SpawnPattern.Circle, new EntrySpec(GoblinPrefabPath, 5), new EntrySpec(DurjanaPrefabPath, 2)),
                    new WaveSpec("Wave 3", SpawnPattern.Line, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(ChargerPrefabPath, 2))
                });

                ConfigureDungeonScene("Assets/Scenes/Dungeon/Dungeon 2.unity", new[]
                {
                    new WaveSpec("Wave 1", SpawnPattern.Pincer, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(ChargerPrefabPath, 2)),
                    new WaveSpec("Wave 2", SpawnPattern.Cross, new EntrySpec(DurjanaPrefabPath, 3), new EntrySpec(ChargerPrefabPath, 3)),
                    new WaveSpec("Wave 3", SpawnPattern.Circle, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(DurjanaPrefabPath, 2), new EntrySpec(ChargerPrefabPath, 2))
                });

                ConfigureDungeonScene("Assets/Scenes/Dungeon/Dungeon 3.unity", new[]
                {
                    new WaveSpec("Wave 1", SpawnPattern.Arc, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(BrutePrefabPath, 1), new EntrySpec(DurjanaPrefabPath, 2)),
                    new WaveSpec("Wave 2", SpawnPattern.Perimeter, new EntrySpec(DurjanaPrefabPath, 3), new EntrySpec(ChargerPrefabPath, 2), new EntrySpec(BrutePrefabPath, 1)),
                    new WaveSpec("Wave 3", SpawnPattern.Cross, new EntrySpec(GoblinPrefabPath, 3), new EntrySpec(ChargerPrefabPath, 2), new EntrySpec(BrutePrefabPath, 2))
                });

                ConfigureDungeonScene("Assets/Scenes/Dungeon/Dungeon 4.unity", new[]
                {
                    new WaveSpec("Wave 1", SpawnPattern.RandomRing, new EntrySpec(ChargerPrefabPath, 3), new EntrySpec(DurjanaPrefabPath, 3), new EntrySpec(BrutePrefabPath, 1)),
                    new WaveSpec("Wave 2", SpawnPattern.Pincer, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(BrutePrefabPath, 2), new EntrySpec(DurjanaPrefabPath, 2)),
                    new WaveSpec("Wave 3", SpawnPattern.Perimeter, new EntrySpec(ChargerPrefabPath, 3), new EntrySpec(BrutePrefabPath, 2), new EntrySpec(DurjanaPrefabPath, 3))
                });

                ConfigureDungeonScene("Assets/Scenes/Dungeon/Dungeon 5.unity", new[]
                {
                    new WaveSpec("Wave 1", SpawnPattern.Cross, new EntrySpec(ChargerPrefabPath, 3), new EntrySpec(BrutePrefabPath, 2), new EntrySpec(DurjanaPrefabPath, 2)),
                    new WaveSpec("Wave 2", SpawnPattern.Line, new EntrySpec(GoblinPrefabPath, 4), new EntrySpec(ChargerPrefabPath, 3), new EntrySpec(BrutePrefabPath, 2)),
                    new WaveSpec("Wave 3", SpawnPattern.RandomRing, new EntrySpec(ChargerPrefabPath, 3), new EntrySpec(BrutePrefabPath, 3), new EntrySpec(DurjanaPrefabPath, 3))
                });

                ConfigureBossScene("Assets/Scenes/Dungeon/Dungeon Boss.unity");
                AssetDatabase.SaveAssets();
                Debug.Log("[DungeonBacklogWiringUtility] Wired Dialogue, Boons, PlayerBoonRuntime, and mixed EnemySpawner waves across Dungeons 1-5 and Dungeon Boss.");
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScene))
                {
                    EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
                }
            }
        }

        private static void UpdatePrefabs()
        {
            GameObject playerContents = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (playerContents != null)
            {
                if (playerContents.GetComponent<PlayerBoonRuntime>() == null)
                {
                    playerContents.AddComponent<PlayerBoonRuntime>();
                    PrefabUtility.SaveAsPrefabAsset(playerContents, PlayerPrefabPath);
                }
                PrefabUtility.UnloadPrefabContents(playerContents);
            }

            GameObject gmContents = PrefabUtility.LoadPrefabContents(GameManagerPrefabPath);
            if (gmContents != null)
            {
                if (gmContents.GetComponent<BoonManager>() == null)
                {
                    gmContents.AddComponent<BoonManager>();
                }
                BoonOrbSpawner orbSpawner = gmContents.GetComponent<BoonOrbSpawner>();
                if (orbSpawner == null)
                {
                    orbSpawner = gmContents.AddComponent<BoonOrbSpawner>();
                }
                WireBoonOrbSpawner(orbSpawner);
                PrefabUtility.SaveAsPrefabAsset(gmContents, GameManagerPrefabPath);
                PrefabUtility.UnloadPrefabContents(gmContents);
            }
        }

        private static void ConfigureDungeonScene(string scenePath, WaveSpec[] waveSpecs)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnsurePrefabInstance<DialogueManager>(DialogueCanvasPrefabPath);
            EnsurePrefabInstance<BoonSelectionUI>(BoonSelectionCanvasPrefabPath);
            EnsurePlayerBoonRuntimeInScene();

            EnemySpawner spawner = Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                if (spawner.GetComponent<BoonManager>() == null)
                {
                    spawner.gameObject.AddComponent<BoonManager>();
                }
                BoonOrbSpawner orbSpawner = spawner.GetComponent<BoonOrbSpawner>();
                if (orbSpawner == null)
                {
                    orbSpawner = spawner.gameObject.AddComponent<BoonOrbSpawner>();
                }
                WireBoonOrbSpawner(orbSpawner);
                ConfigureEnemySpawnerWaves(spawner, waveSpecs);
                RepairSceneDoorEventWiring(spawner);
                EditorUtility.SetDirty(spawner.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureBossScene(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnsurePrefabInstance<DialogueManager>(DialogueCanvasPrefabPath);
            EnsurePlayerBoonRuntimeInScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsurePrefabInstance<T>(string prefabPath) where T : MonoBehaviour
        {
            if (Object.FindFirstObjectByType<T>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[DungeonBacklogWiringUtility] Missing prefab at '{prefabPath}'.");
                return;
            }

            PrefabUtility.InstantiatePrefab(prefab);
        }

        private static void EnsurePlayerBoonRuntimeInScene()
        {
            Player player = Object.FindFirstObjectByType<Player>(FindObjectsInactive.Include);
            if (player != null && player.GetComponent<PlayerBoonRuntime>() == null)
            {
                player.gameObject.AddComponent<PlayerBoonRuntime>();
                EditorUtility.SetDirty(player.gameObject);
            }
        }

        private static void WireBoonOrbSpawner(BoonOrbSpawner orbSpawner)
        {
            GameObject orbGo = AssetDatabase.LoadAssetAtPath<GameObject>(BoonOrbPrefabPath);
            BoonOrb orbPrefab = orbGo != null ? orbGo.GetComponent<BoonOrb>() : null;

            SerializedObject so = new SerializedObject(orbSpawner);
            so.FindProperty("orbPrefab").objectReferenceValue = orbPrefab;

            SerializedProperty dialoguesProp = so.FindProperty("princessDialogues");
            dialoguesProp.ClearArray();

            AddPrincessDialoguePool(dialoguesProp, BoonPrincess.MayangSari, SeqMayangIntroPath, SeqMayangRoute1Path);
            AddPrincessDialoguePool(dialoguesProp, BoonPrincess.MelurSari, SeqMelurIntroPath);
            AddPrincessDialoguePool(dialoguesProp, BoonPrincess.KenangaWangi, SeqKenangaIntroPath);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(orbSpawner);
        }

        private static void AddPrincessDialoguePool(SerializedProperty poolsProp, BoonPrincess princess, params string[] seqPaths)
        {
            int idx = poolsProp.arraySize;
            poolsProp.InsertArrayElementAtIndex(idx);
            SerializedProperty poolElem = poolsProp.GetArrayElementAtIndex(idx);
            poolElem.FindPropertyRelative("princess").enumValueIndex = (int)princess;

            SerializedProperty seqsProp = poolElem.FindPropertyRelative("sequences");
            seqsProp.ClearArray();
            for (int i = 0; i < seqPaths.Length; i++)
            {
                DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(seqPaths[i]);
                if (seq == null) continue;
                int sIdx = seqsProp.arraySize;
                seqsProp.InsertArrayElementAtIndex(sIdx);
                seqsProp.GetArrayElementAtIndex(sIdx).objectReferenceValue = seq;
            }
        }

        private static void ConfigureEnemySpawnerWaves(EnemySpawner spawner, WaveSpec[] specs)
        {
            var prefabCache = new Dictionary<string, GameObject>();
            SerializedObject so = new SerializedObject(spawner);
            SerializedProperty wavesProp = so.FindProperty("waves");
            wavesProp.arraySize = specs.Length;

            for (int w = 0; w < specs.Length; w++)
            {
                WaveSpec spec = specs[w];
                SerializedProperty waveElem = wavesProp.GetArrayElementAtIndex(w);
                waveElem.FindPropertyRelative("waveName").stringValue = spec.Name;
                waveElem.FindPropertyRelative("pattern").enumValueIndex = (int)spec.Pattern;

                SerializedProperty entriesProp = waveElem.FindPropertyRelative("entries");
                entriesProp.arraySize = spec.Entries.Length;

                int totalCount = 0;
                GameObject firstPrefab = null;
                for (int e = 0; e < spec.Entries.Length; e++)
                {
                    EntrySpec entry = spec.Entries[e];
                    if (!prefabCache.TryGetValue(entry.PrefabPath, out GameObject pf))
                    {
                        pf = AssetDatabase.LoadAssetAtPath<GameObject>(entry.PrefabPath);
                        prefabCache[entry.PrefabPath] = pf;
                    }
                    if (firstPrefab == null) firstPrefab = pf;
                    totalCount += entry.Count;

                    SerializedProperty entryElem = entriesProp.GetArrayElementAtIndex(e);
                    entryElem.FindPropertyRelative("enemyPrefab").objectReferenceValue = pf;
                    entryElem.FindPropertyRelative("count").intValue = entry.Count;
                    entryElem.FindPropertyRelative("overridePattern").boolValue = false;
                    entryElem.FindPropertyRelative("pattern").enumValueIndex = (int)spec.Pattern;
                    entryElem.FindPropertyRelative("spawnDelaySeconds").floatValue = -1f;
                }

                // Keep legacy fields valid too.
                waveElem.FindPropertyRelative("enemyPrefab").objectReferenceValue = firstPrefab;
                waveElem.FindPropertyRelative("enemyCount").intValue = totalCount;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);
        }

        private static bool RepairSceneDoorEventWiring(EnemySpawner spawner)
        {
            SceneDoor door = Object.FindFirstObjectByType<SceneDoor>(FindObjectsInactive.Include);
            if (spawner == null || door == null)
            {
                return false;
            }

            if (spawner.onAllWavesCompleted == null)
            {
                spawner.onAllWavesCompleted = new UnityEvent();
            }

            for (int i = spawner.onAllWavesCompleted.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                Object target = spawner.onAllWavesCompleted.GetPersistentTarget(i);
                string methodName = spawner.onAllWavesCompleted.GetPersistentMethodName(i);
                if (methodName == nameof(SceneDoor.Unlock) &&
                    (target == null || target == door.gameObject || target == door))
                {
                    UnityEventTools.RemovePersistentListener(spawner.onAllWavesCompleted, i);
                }
            }

            UnityEventTools.AddVoidPersistentListener(spawner.onAllWavesCompleted, door.Unlock);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spawner);
            EditorUtility.SetDirty(spawner);
            return true;
        }
    }
}
