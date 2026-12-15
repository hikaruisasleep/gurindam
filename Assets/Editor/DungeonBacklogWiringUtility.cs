using System;
using System.Collections.Generic;
using Gurindam.Boons;
using Gurindam.Dialogue;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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

        private const string SequencesFolder = "Assets/ScriptableObjects/Dialogue/Sequences";

        private static readonly string[] DungeonScenePaths =
        {
            "Assets/Scenes/Dungeon/Dungeon 1.unity",
            "Assets/Scenes/Dungeon/Dungeon 2.unity",
            "Assets/Scenes/Dungeon/Dungeon 3.unity",
            "Assets/Scenes/Dungeon/Dungeon 4.unity",
            "Assets/Scenes/Dungeon/Dungeon 5.unity"
        };

        private const string BossScenePath = "Assets/Scenes/Dungeon/Dungeon Boss.unity";

        private static readonly BoonPrincess[] AllPuteri =
        {
            BoonPrincess.MayangSari,
            BoonPrincess.MelurSari,
            BoonPrincess.KenangaWangi,
            BoonPrincess.BungaPurnama,
            BoonPrincess.CempakaIndah,
            BoonPrincess.TanjungEmbun,
            BoonPrincess.KemuningEmas
        };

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

        [MenuItem("Gurindam/Dungeon/Repair SceneDoor Event Wiring")]
        public static void RepairAllDungeonDoorEvents()
        {
            string originalScene = SceneManager.GetActiveScene().path;
            try
            {
                for (int i = 0; i < DungeonScenePaths.Length; i++)
                {
                    Scene scene = EditorSceneManager.OpenScene(DungeonScenePaths[i], OpenSceneMode.Single);
                    EnemySpawner spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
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

                ConfigureBossScene(BossScenePath);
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

        [MenuItem("Gurindam/Dungeon/Ensure EventSystem Across Dungeons")]
        public static void EnsureEventSystemsAcrossAllDungeons()
        {
            string originalScene = SceneManager.GetActiveScene().path;
            int modifiedCount = 0;
            try
            {
                string[] targetScenes = new string[DungeonScenePaths.Length + 1];
                Array.Copy(DungeonScenePaths, targetScenes, DungeonScenePaths.Length);
                targetScenes[DungeonScenePaths.Length] = BossScenePath;

                for (int i = 0; i < targetScenes.Length; i++)
                {
                    Scene scene = EditorSceneManager.OpenScene(targetScenes[i], OpenSceneMode.Single);
                    if (EnsureEventSystemInScene())
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                        modifiedCount++;
                    }
                }

                AssetDatabase.SaveAssets();
                Debug.Log($"[DungeonBacklogWiringUtility] Verified EventSystem across {targetScenes.Length} Dungeon/Boss scenes (modified {modifiedCount}).");
            }
            finally
            {
                if (!string.IsNullOrEmpty(originalScene))
                {
                    EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
                }
            }
        }

        [MenuItem("Gurindam/Dungeon/Wire Boon Orb Dialogues Only")]
        public static void WireBoonOrbDialoguesAcrossDungeons()
        {
            CleanGameManagerPrefabForBoons();

            string originalScene = SceneManager.GetActiveScene().path;
            try
            {
                for (int i = 0; i < DungeonScenePaths.Length; i++)
                {
                    WireBoonOrbDialogueInDungeonScene(DungeonScenePaths[i]);
                }

                AssetDatabase.SaveAssets();
                Debug.Log("[DungeonBacklogWiringUtility] Wired all 7 Puteri Lean boon dialogues onto EnemySpawner.BoonOrbSpawner across Dungeons 1-5 and removed duplicate BoonOrbSpawner from Game Manager.prefab.");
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

            CleanGameManagerPrefabForBoons();
        }

        private static void CleanGameManagerPrefabForBoons()
        {
            GameObject gmContents = PrefabUtility.LoadPrefabContents(GameManagerPrefabPath);
            if (gmContents == null)
            {
                Debug.LogError($"[DungeonBacklogWiringUtility] Missing prefab at '{GameManagerPrefabPath}'.");
                return;
            }

            bool modified = false;
            try
            {
                // Keep DontDestroyOnLoad BoonManager off Game Manager root (which also hosts EnemySpawner).
                BoonManager[] rootBoonManagers = gmContents.GetComponents<BoonManager>();
                for (int i = 0; i < rootBoonManagers.Length; i++)
                {
                    if (rootBoonManagers[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(rootBoonManagers[i], true);
                        modified = true;
                    }
                }

                // Ensure a dedicated child GameObject named "BoonManager" hosts BoonManager.
                BoonManager childBoonManager = null;
                BoonManager[] childBoonManagers = gmContents.GetComponentsInChildren<BoonManager>(true);
                for (int i = 0; i < childBoonManagers.Length; i++)
                {
                    if (childBoonManagers[i] != null && childBoonManagers[i].gameObject != gmContents)
                    {
                        if (childBoonManager == null)
                        {
                            childBoonManager = childBoonManagers[i];
                        }
                        else
                        {
                            UnityEngine.Object.DestroyImmediate(childBoonManagers[i], true);
                            modified = true;
                        }
                    }
                }

                if (childBoonManager == null)
                {
                    Transform existingChild = gmContents.transform.Find("BoonManager");
                    GameObject childGo = existingChild != null ? existingChild.gameObject : new GameObject("BoonManager");
                    if (existingChild == null)
                    {
                        childGo.transform.SetParent(gmContents.transform, false);
                    }
                    childGo.AddComponent<BoonManager>();
                    modified = true;
                }
                else if (childBoonManager.gameObject.name != "BoonManager")
                {
                    childBoonManager.gameObject.name = "BoonManager";
                    modified = true;
                }

                BoonOrbSpawner[] duplicateOrbSpawners = gmContents.GetComponentsInChildren<BoonOrbSpawner>(true);
                for (int i = 0; i < duplicateOrbSpawners.Length; i++)
                {
                    if (duplicateOrbSpawners[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(duplicateOrbSpawners[i], true);
                        modified = true;
                    }
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(gmContents, GameManagerPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(gmContents);
            }
        }

        private static void WireBoonOrbDialogueInDungeonScene(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnemySpawner spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
            if (spawner == null)
            {
                Debug.LogWarning($"[DungeonBacklogWiringUtility] No EnemySpawner found in '{scenePath}'.");
                return;
            }

            EnsureBoonOrbSpawnerOnEnemySpawner(spawner);

            BoonOrbSpawner[] allOrbSpawners = UnityEngine.Object.FindObjectsByType<BoonOrbSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allOrbSpawners.Length; i++)
            {
                BoonOrbSpawner extra = allOrbSpawners[i];
                if (extra == null || extra.gameObject == spawner.gameObject)
                {
                    continue;
                }

                if (!PrefabUtility.IsPartOfPrefabInstance(extra) || PrefabUtility.IsAddedComponentOverride(extra))
                {
                    Debug.LogWarning($"[DungeonBacklogWiringUtility] Removing duplicate BoonOrbSpawner on '{extra.gameObject.name}' in '{scenePath}'.");
                    Undo.DestroyObjectImmediate(extra);
                }
                else
                {
                    Debug.LogError($"[DungeonBacklogWiringUtility] Found prefab-owned BoonOrbSpawner on '{extra.gameObject.name}' in '{scenePath}'; remove it from the source prefab.");
                }
            }

            BoonManager sceneBoonManager = UnityEngine.Object.FindFirstObjectByType<BoonManager>(FindObjectsInactive.Include);
            if (sceneBoonManager == null)
            {
                Debug.LogError($"[DungeonBacklogWiringUtility] No BoonManager found in '{scenePath}' after wiring; ensure Game Manager.prefab child 'BoonManager' is present.");
            }
            else if (sceneBoonManager.gameObject == spawner.gameObject)
            {
                Debug.LogError($"[DungeonBacklogWiringUtility] BoonManager is still on EnemySpawner root in '{scenePath}'.");
            }

            EnsureEventSystemInScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureBoonOrbSpawnerOnEnemySpawner(EnemySpawner spawner)
        {
            // Keep DontDestroyOnLoad BoonManager off EnemySpawner root (never touching its child "BoonManager").
            BoonManager[] strayRootBoonManagers = spawner.GetComponents<BoonManager>();
            for (int i = 0; i < strayRootBoonManagers.Length; i++)
            {
                BoonManager stray = strayRootBoonManagers[i];
                if (stray != null && (!PrefabUtility.IsPartOfPrefabInstance(stray) || PrefabUtility.IsAddedComponentOverride(stray)))
                {
                    Undo.DestroyObjectImmediate(stray);
                }
            }

            BoonOrbSpawner orbSpawner = spawner.GetComponent<BoonOrbSpawner>();
            if (orbSpawner == null)
            {
                orbSpawner = Undo.AddComponent<BoonOrbSpawner>(spawner.gameObject);
            }

            WireBoonOrbSpawner(orbSpawner);
            EditorUtility.SetDirty(spawner.gameObject);
        }

        private static void ConfigureDungeonScene(string scenePath, WaveSpec[] waveSpecs)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EnsurePrefabInstance<DialogueManager>(DialogueCanvasPrefabPath);
            EnsurePrefabInstance<BoonSelectionUI>(BoonSelectionCanvasPrefabPath);
            EnsurePlayerBoonRuntimeInScene();

            EnsureEventSystemInScene();
            EnemySpawner spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include);
            if (spawner != null)
            {
                EnsureBoonOrbSpawnerOnEnemySpawner(spawner);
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
            EnsureEventSystemInScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static bool EnsureEventSystemInScene()
        {
            EventSystem es = UnityEngine.Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            bool modified = false;

            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                return true;
            }

            if (!es.gameObject.activeSelf)
            {
                Undo.RecordObject(es.gameObject, "Activate EventSystem");
                es.gameObject.SetActive(true);
                modified = true;
            }

            if (!es.enabled)
            {
                Undo.RecordObject(es, "Enable EventSystem");
                es.enabled = true;
                modified = true;
            }

            StandaloneInputModule legacyModule = es.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Undo.DestroyObjectImmediate(legacyModule);
                modified = true;
            }

            InputSystemUIInputModule inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = Undo.AddComponent<InputSystemUIInputModule>(es.gameObject);
                modified = true;
            }

            if (!inputModule.enabled)
            {
                Undo.RecordObject(inputModule, "Enable InputSystemUIInputModule");
                inputModule.enabled = true;
                modified = true;
            }

            if (modified)
            {
                EditorUtility.SetDirty(es.gameObject);
            }

            return modified;
        }

        private static void EnsurePrefabInstance<T>(string prefabPath) where T : MonoBehaviour
        {
            if (UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include) != null)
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
            Player player = UnityEngine.Object.FindFirstObjectByType<Player>(FindObjectsInactive.Include);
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

            Undo.RecordObject(orbSpawner, "Wire BoonOrbSpawner Dialogues");
            SerializedObject so = new SerializedObject(orbSpawner);
            so.FindProperty("orbPrefab").objectReferenceValue = orbPrefab;

            SerializedProperty dialoguesProp = so.FindProperty("princessDialogues");
            dialoguesProp.ClearArray();

            for (int i = 0; i < AllPuteri.Length; i++)
            {
                BoonPrincess princess = AllPuteri[i];
                AddPrincessDialoguePool(
                    dialoguesProp,
                    princess,
                    $"{SequencesFolder}/Seq_{princess}_Route2.asset",
                    $"{SequencesFolder}/Seq_{princess}_Route1.asset",
                    $"{SequencesFolder}/Seq_{princess}_Intro.asset");
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(orbSpawner);
        }

        private static void AddPrincessDialoguePool(SerializedProperty poolsProp, BoonPrincess princess, params string[] seqPaths)
        {
            int idx = poolsProp.arraySize;
            poolsProp.InsertArrayElementAtIndex(idx);
            SerializedProperty poolElem = poolsProp.GetArrayElementAtIndex(idx);

            BoonPrincess[] enumValues = (BoonPrincess[])Enum.GetValues(typeof(BoonPrincess));
            int enumIdx = Array.IndexOf(enumValues, princess);
            poolElem.FindPropertyRelative("princess").enumValueIndex = enumIdx >= 0 ? enumIdx : (int)princess;

            SerializedProperty seqsProp = poolElem.FindPropertyRelative("sequences");
            seqsProp.ClearArray();
            for (int i = 0; i < seqPaths.Length; i++)
            {
                DialogueSequence seq = AssetDatabase.LoadAssetAtPath<DialogueSequence>(seqPaths[i]);
                if (seq == null)
                {
                    Debug.LogWarning($"[DungeonBacklogWiringUtility] Missing DialogueSequence asset at '{seqPaths[i]}'.");
                    continue;
                }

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
            SceneDoor door = UnityEngine.Object.FindFirstObjectByType<SceneDoor>(FindObjectsInactive.Include);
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
                UnityEngine.Object target = spawner.onAllWavesCompleted.GetPersistentTarget(i);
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
