using System.IO;
using Gurindam.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Idempotent Editor setup utility for Arena respawn dialogue assets, Game UI button, and Arena scene wiring.
    /// </summary>
    public static class ArenaRespawnDialogueSetupUtility
    {
        private const string SpeakersFolder = "Assets/ScriptableObjects/Dialogue/Speakers";
        private const string SequencesFolder = "Assets/ScriptableObjects/Dialogue/Sequences";
        private const string PlaceholderSpeakerPath = SpeakersFolder + "/Speaker_Placeholder.asset";
        private const string FirstRespawnSeqPath = SequencesFolder + "/Seq_Arena_Respawn_First.asset";
        private const string RepeatRespawnSeqPath = SequencesFolder + "/Seq_Arena_Respawn_Repeat.asset";
        private const string GameUIPrefabPath = "Assets/Prefabs/Game UI.prefab";
        private const string DialogueCanvasPrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";
        private const string ArenaScenePath = "Assets/Scenes/Arena.unity";

        [MenuItem("Gurindam/Dialogue/Setup Arena Respawn Dialogue")]
        public static void SetupArenaRespawnDialogue()
        {
            EnsureFolderExists(SpeakersFolder);
            EnsureFolderExists(SequencesFolder);

            DialogueSpeaker placeholderSpeaker = EnsurePlaceholderSpeaker();
            EnsureSequence(
                FirstRespawnSeqPath,
                "arena_respawn_first",
                true,
                placeholderSpeaker,
                "You awaken once more in the Sanctuary.");
            EnsureSequence(
                RepeatRespawnSeqPath,
                "arena_respawn_repeat",
                false,
                placeholderSpeaker,
                "Back in the Sanctuary. Gather your strength before venturing out again.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EnsureReturnToArenaButtonInGameUIPrefab();
            WireArenaScene();

            Debug.Log("[ArenaRespawnDialogueSetupUtility] Arena respawn dialogue setup complete.");
        }

        private static DialogueSpeaker EnsurePlaceholderSpeaker()
        {
            DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(PlaceholderSpeakerPath);
            if (speaker == null)
            {
                speaker = ScriptableObject.CreateInstance<DialogueSpeaker>();
                AssetDatabase.CreateAsset(speaker, PlaceholderSpeakerPath);
            }

            SerializedObject so = new SerializedObject(speaker);
            so.FindProperty("speakerId").stringValue = "placeholder";
            so.FindProperty("displayName").stringValue = string.Empty;
            so.FindProperty("subtitle").stringValue = string.Empty;
            so.FindProperty("defaultPortrait").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(speaker);
            return speaker;
        }

        private static DialogueSequence EnsureSequence(
            string assetPath,
            string sequenceId,
            bool playOnce,
            DialogueSpeaker speaker,
            string defaultLineText)
        {
            DialogueSequence sequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(assetPath);
            if (sequence == null)
            {
                sequence = ScriptableObject.CreateInstance<DialogueSequence>();
                AssetDatabase.CreateAsset(sequence, assetPath);
            }

            SerializedObject so = new SerializedObject(sequence);
            so.FindProperty("sequenceId").stringValue = sequenceId;
            so.FindProperty("pauseGameplay").boolValue = true;
            so.FindProperty("minRouteCount").intValue = 0;
            so.FindProperty("playOnce").boolValue = playOnce;

            SerializedProperty linesProp = so.FindProperty("lines");
            if (linesProp.arraySize == 0)
            {
                linesProp.arraySize = 1;
                SerializedProperty lineProp = linesProp.GetArrayElementAtIndex(0);
                lineProp.FindPropertyRelative("speaker").objectReferenceValue = speaker;
                lineProp.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                lineProp.FindPropertyRelative("text").stringValue = defaultLineText;
            }
            else
            {
                SerializedProperty lineProp = linesProp.GetArrayElementAtIndex(0);
                if (lineProp.FindPropertyRelative("speaker").objectReferenceValue == null)
                {
                    lineProp.FindPropertyRelative("speaker").objectReferenceValue = speaker;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        private static void EnsureReturnToArenaButtonInGameUIPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(GameUIPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[ArenaRespawnDialogueSetupUtility] Could not load prefab at '{GameUIPrefabPath}'.");
                return;
            }

            try
            {
                Transform gOver = FindNamedRecursive(prefabRoot.transform, "GOver");
                if (gOver == null)
                {
                    Debug.LogWarning($"[ArenaRespawnDialogueSetupUtility] Could not find 'GOver' in '{GameUIPrefabPath}'.");
                    return;
                }

                Transform existing = FindNamedRecursive(gOver, "ReturnToArenaButton");
                if (existing != null)
                {
                    Debug.Log("[ArenaRespawnDialogueSetupUtility] 'ReturnToArenaButton' already exists under 'GOver'.");
                    return;
                }

                GameObject btnGo = new GameObject("ReturnToArenaButton", typeof(RectTransform));
                btnGo.transform.SetParent(gOver, false);

                RectTransform rect = btnGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(260f, 54f);
                rect.anchoredPosition = new Vector2(0f, -120f);

                LayoutElement layout = btnGo.AddComponent<LayoutElement>();
                layout.preferredWidth = 260f;
                layout.preferredHeight = 54f;

                Image bg = btnGo.AddComponent<Image>();
                bg.color = new Color(0.22f, 0.22f, 0.28f, 1f);

                Button button = btnGo.AddComponent<Button>();
                button.targetGraphic = bg;

                GameObject textGo = new GameObject("Text (TMP)", typeof(RectTransform));
                textGo.transform.SetParent(btnGo.transform, false);
                RectTransform textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
                tmp.text = "Return to Arena";
                tmp.fontSize = 22f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Color.white;

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, GameUIPrefabPath);
                Debug.Log($"[ArenaRespawnDialogueSetupUtility] Added 'ReturnToArenaButton' under 'GOver' in '{GameUIPrefabPath}'.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void WireArenaScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[ArenaRespawnDialogueSetupUtility] Failed to open scene '{ArenaScenePath}'.");
                return;
            }

            DialogueSequence firstSequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(FirstRespawnSeqPath);
            DialogueSequence repeatSequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(RepeatRespawnSeqPath);
            if (firstSequence == null || repeatSequence == null)
            {
                Debug.LogError($"[ArenaRespawnDialogueSetupUtility] Failed to load respawn sequence assets ('{FirstRespawnSeqPath}', '{RepeatRespawnSeqPath}').");
                return;
            }

            DialogueManager dialogueManager = Object.FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
            if (dialogueManager == null)
            {
                GameObject dialoguePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialogueCanvasPrefabPath);
                if (dialoguePrefab != null)
                {
                    PrefabUtility.InstantiatePrefab(dialoguePrefab, scene);
                }
                else
                {
                    Debug.LogWarning($"[ArenaRespawnDialogueSetupUtility] Missing prefab at '{DialogueCanvasPrefabPath}'.");
                }
            }

            ArenaRespawnDialogueTrigger trigger = Object.FindFirstObjectByType<ArenaRespawnDialogueTrigger>(FindObjectsInactive.Include);
            if (trigger == null)
            {
                GameObject triggerGo = new GameObject("ArenaRespawnDialogueTrigger");
                Undo.RegisterCreatedObjectUndo(triggerGo, "Create ArenaRespawnDialogueTrigger");
                trigger = triggerGo.AddComponent<ArenaRespawnDialogueTrigger>();
            }

            SerializedObject so = new SerializedObject(trigger);
            so.Update();
            SerializedProperty listProp = so.FindProperty("respawnSequences");
            listProp.arraySize = 2;
            listProp.GetArrayElementAtIndex(0).objectReferenceValue = firstSequence;
            listProp.GetArrayElementAtIndex(1).objectReferenceValue = repeatSequence;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(trigger);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            Directory.CreateDirectory(assetFolderPath);
            AssetDatabase.Refresh();
        }

        private static Transform FindNamedRecursive(Transform current, string targetName)
        {
            if (current == null)
            {
                return null;
            }

            if (string.Equals(current.name, targetName, System.StringComparison.Ordinal))
            {
                return current;
            }

            for (int i = 0; i < current.childCount; i++)
            {
                Transform found = FindNamedRecursive(current.GetChild(i), targetName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
