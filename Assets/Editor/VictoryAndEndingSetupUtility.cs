using System.Collections.Generic;
using System.IO;
using Gurindam.Boss.Cindaku;
using Gurindam.Dialogue;
using Gurindam.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Idempotent Editor utility to create the epilogue dialogue sequence, build
    /// <c>VictoryScreenCanvas.prefab</c> into <c>Dungeon Boss.unity</c>, and create/register
    /// <c>Ending.unity</c> with <see cref="GameEndingController"/>.
    /// </summary>
    public static class VictoryAndEndingSetupUtility
    {
        private const string EpilogueSequencePath = "Assets/ScriptableObjects/Dialogue/Sequences/Seq_Ending_Epilogue.asset";
        private const string MayangSpeakerPath = "Assets/ScriptableObjects/Dialogue/Speakers/Speaker_MayangSari.asset";
        private const string PlaceholderSpeakerPath = "Assets/ScriptableObjects/Dialogue/Speakers/Speaker_Placeholder.asset";
        private const string VictoryPrefabPath = "Assets/Prefabs/UI/VictoryScreenCanvas.prefab";
        private const string DialoguePrefabPath = "Assets/Prefabs/UI/DialogueCanvas.prefab";
        private const string DungeonBossScenePath = "Assets/Scenes/Dungeon/Dungeon Boss.unity";
        private const string EndingScenePath = "Assets/Scenes/Ending.unity";

        [MenuItem("Gurindam/UI/Setup Victory Screen and Ending Scene")]
        public static void SetupVictoryAndEnding()
        {
            CreateOrUpdateEpilogueSequence();
            AssetDatabase.SaveAssets();

            GameObject victoryPrefab = CreateOrUpdateVictoryPrefab();
            PlaceVictoryPrefabInDungeonBossScene(victoryPrefab);
            CreateOrUpdateEndingScene();
            EnsureSceneInBuildSettings(EndingScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[VictoryAndEndingSetupUtility] Victory screen and Ending scene setup complete.");
        }

        private static DialogueSequence CreateOrUpdateEpilogueSequence()
        {
            EnsureFolderExists("Assets/ScriptableObjects/Dialogue/Sequences");

            DialogueSpeaker speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(MayangSpeakerPath);
            if (speaker == null)
            {
                speaker = AssetDatabase.LoadAssetAtPath<DialogueSpeaker>(PlaceholderSpeakerPath);
            }

            DialogueSequence sequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(EpilogueSequencePath);
            if (sequence == null)
            {
                sequence = ScriptableObject.CreateInstance<DialogueSequence>();
                AssetDatabase.CreateAsset(sequence, EpilogueSequencePath);
            }

            var lines = new (DialogueSpeaker spk, string text)[]
            {
                (speaker, "The roar of Cindaku fades beneath the canopy. The ink of the fallen guardian settles into quiet earth."),
                (speaker, "Barang siapa memegang amanah, sinar gurindam tiada kan punah — whoever keeps the sacred trust, the verse's light shall never fade."),
                (speaker, "Carry this victory back to the Sanctuary, scholar. The sevenfold heritage endures through your hand.")
            };

            SerializedObject so = new SerializedObject(sequence);
            so.FindProperty("sequenceId").stringValue = "ending_epilogue";
            so.FindProperty("pauseGameplay").boolValue = true;
            so.FindProperty("minRouteCount").intValue = 0;
            so.FindProperty("playOnce").boolValue = false;

            SerializedProperty linesProp = so.FindProperty("lines");
            linesProp.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                SerializedProperty elem = linesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("speaker").objectReferenceValue = lines[i].spk;
                elem.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                elem.FindPropertyRelative("text").stringValue = lines[i].text;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sequence);
            return sequence;
        }

        private static GameObject CreateOrUpdateVictoryPrefab()
        {
            EnsureFolderExists("Assets/Prefabs/UI");

            GameObject canvasGo = new GameObject(
                "VictoryScreenCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(VictoryScreenUI));

            try
            {
                ConfigureCanvas(canvasGo, sortingOrder: 50);

                GameObject rootGo = CreateFullStretchPanel("VictoryRoot", canvasGo.transform, new Color(0.04f, 0.04f, 0.07f, 0.86f));
                GameObject cardGo = CreateCenteredCard("VictoryPanel", rootGo.transform, new Vector2(760f, 620f), new Color(0.10f, 0.11f, 0.16f, 0.97f));

                VerticalLayoutGroup layout = cardGo.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(36, 36, 32, 32);
                layout.spacing = 16f;
                layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                TMP_Text titleText = CreateLabel("TitleText", cardGo.transform, "CINDAKU VANQUISHED", 34f, FontStyles.Bold, 54f, TextAlignmentOptions.Center);
                TMP_Text clearsCountText = CreateLabel("ClearsCountText", cardGo.transform, "Runs Cleared: 0", 22f, FontStyles.Bold, 34f, TextAlignmentOptions.Center);
                TMP_Text boonsSummaryText = CreateLabel("BoonsSummaryText", cardGo.transform, "Active Boons: None", 19f, FontStyles.Normal, 180f, TextAlignmentOptions.TopLeft);
                TMP_Text routeTotalsText = CreateLabel("RouteTotalsText", cardGo.transform, "Puteri Route Totals:\nNone recorded yet", 19f, FontStyles.Normal, 140f, TextAlignmentOptions.TopLeft);

                GameObject buttonsRow = CreateUIObject("ButtonsRow", cardGo.transform);
                LayoutElement rowLayoutElement = buttonsRow.AddComponent<LayoutElement>();
                rowLayoutElement.preferredHeight = 56f;
                HorizontalLayoutGroup rowLayout = buttonsRow.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 16f;
                rowLayout.childAlignment = TextAnchor.MiddleCenter;
                rowLayout.childControlWidth = true;
                rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = true;
                rowLayout.childForceExpandHeight = true;

                Button continueBtn = CreateButton("ContinueButton", buttonsRow.transform, "Continue", new Color(0.18f, 0.44f, 0.30f, 1f));
                Button arenaBtn = CreateButton("ReturnToArenaButton", buttonsRow.transform, "Return to Arena", new Color(0.22f, 0.26f, 0.36f, 1f));
                Button mainMenuBtn = CreateButton("MainMenuButton", buttonsRow.transform, "Main Menu", new Color(0.30f, 0.22f, 0.24f, 1f));

                rootGo.SetActive(false);

                VictoryScreenUI victoryUi = canvasGo.GetComponent<VictoryScreenUI>();
                SerializedObject so = new SerializedObject(victoryUi);
                so.FindProperty("root").objectReferenceValue = rootGo;
                so.FindProperty("victoryDelaySeconds").floatValue = 1.5f;
                so.FindProperty("titleText").objectReferenceValue = titleText;
                so.FindProperty("boonsSummaryText").objectReferenceValue = boonsSummaryText;
                so.FindProperty("routeTotalsText").objectReferenceValue = routeTotalsText;
                so.FindProperty("clearsCountText").objectReferenceValue = clearsCountText;
                so.FindProperty("continueButton").objectReferenceValue = continueBtn;
                so.FindProperty("returnToArenaButton").objectReferenceValue = arenaBtn;
                so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(canvasGo, VictoryPrefabPath);
                return savedPrefab;
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        private static void PlaceVictoryPrefabInDungeonBossScene(GameObject victoryPrefab)
        {
            if (victoryPrefab == null || !File.Exists(DungeonBossScenePath))
            {
                Debug.LogWarning($"[VictoryAndEndingSetupUtility] Missing prefab or scene at '{DungeonBossScenePath}'.");
                return;
            }

            Scene bossScene = EditorSceneManager.OpenScene(DungeonBossScenePath, OpenSceneMode.Single);
            VictoryScreenUI existing = Object.FindFirstObjectByType<VictoryScreenUI>(FindObjectsInactive.Include);
            if (existing == null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(victoryPrefab, bossScene) as GameObject;
                if (instance != null)
                {
                    existing = instance.GetComponent<VictoryScreenUI>();
                }
            }

            if (existing != null)
            {
                CindakuBoss sceneBoss = Object.FindFirstObjectByType<CindakuBoss>(FindObjectsInactive.Include);
                if (sceneBoss != null)
                {
                    SerializedObject so = new SerializedObject(existing);
                    so.FindProperty("boss").objectReferenceValue = sceneBoss;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existing);
                }
            }

            EditorSceneManager.MarkSceneDirty(bossScene);
            EditorSceneManager.SaveScene(bossScene);
        }

        private static void CreateOrUpdateEndingScene()
        {
            EnsureFolderExists("Assets/Scenes");

            Scene endingScene = File.Exists(EndingScenePath)
                ? EditorSceneManager.OpenScene(EndingScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            DialogueSequence epilogueSequence = AssetDatabase.LoadAssetAtPath<DialogueSequence>(EpilogueSequencePath);

            EnsureMainCamera(endingScene);
            EnsureEventSystem(endingScene);
            EnsureDialogueCanvas(endingScene);
            EnsureGameEndingCanvas(endingScene, epilogueSequence);

            EditorSceneManager.MarkSceneDirty(endingScene);
            EditorSceneManager.SaveScene(endingScene, EndingScenePath);
        }

        private static void EnsureMainCamera(Scene scene)
        {
            Camera cam = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                SceneManager.MoveGameObjectToScene(camGo, scene);
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f, 1f);
        }

        private static void EnsureEventSystem(Scene scene)
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null)
            {
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(esGo, scene);
                return;
            }

            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void EnsureDialogueCanvas(Scene scene)
        {
            DialogueManager existing = Object.FindFirstObjectByType<DialogueManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return;
            }

            GameObject dialoguePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialoguePrefabPath);
            if (dialoguePrefab != null)
            {
                PrefabUtility.InstantiatePrefab(dialoguePrefab, scene);
            }
            else
            {
                Debug.LogWarning($"[VictoryAndEndingSetupUtility] Could not find '{DialoguePrefabPath}'.");
            }
        }

        private static void EnsureGameEndingCanvas(Scene scene, DialogueSequence epilogueSequence)
        {
            GameEndingController existing = Object.FindFirstObjectByType<GameEndingController>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject canvasGo = new GameObject(
                "GameEndingCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(GameEndingController));
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            ConfigureCanvas(canvasGo, sortingOrder: 40);

            GameObject creditsOverlay = CreateFullStretchPanel("CreditsOverlay", canvasGo.transform, new Color(0.04f, 0.04f, 0.07f, 0.92f));
            GameObject cardGo = CreateCenteredCard("CreditsPanel", creditsOverlay.transform, new Vector2(780f, 560f), new Color(0.10f, 0.11f, 0.16f, 0.98f));

            VerticalLayoutGroup layout = cardGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 36, 36);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateLabel("EndingHeaderText", cardGo.transform, "EPILOGUE", 32f, FontStyles.Bold, 48f, TextAlignmentOptions.Center);
            TMP_Text verseText = CreateLabel(
                "VerseText",
                cardGo.transform,
                "Barang siapa memegang amanah,\nSinar gurindam tiada kan punah.\nMay the sevenfold light endure.",
                22f,
                FontStyles.Italic,
                110f,
                TextAlignmentOptions.Center);
            TMP_Text runClearBadgeText = CreateLabel("RunClearBadgeText", cardGo.transform, "Runs Cleared: 0", 22f, FontStyles.Bold, 36f, TextAlignmentOptions.Center);
            TMP_Text creditsText = CreateLabel(
                "CreditsText",
                cardGo.transform,
                "THE ORIGIN OF GURINDAM\nA 3D Action-Roguelite Grounded in Malay Cultural Heritage\n\nThank you for playing.",
                19f,
                FontStyles.Normal,
                140f,
                TextAlignmentOptions.Center);

            GameObject buttonsRow = CreateUIObject("ButtonsRow", cardGo.transform);
            LayoutElement rowLayoutElement = buttonsRow.AddComponent<LayoutElement>();
            rowLayoutElement.preferredHeight = 56f;
            HorizontalLayoutGroup rowLayout = buttonsRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 20f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            Button arenaBtn = CreateButton("ReturnToArenaButton", buttonsRow.transform, "Return to Arena", new Color(0.22f, 0.26f, 0.36f, 1f));
            Button mainMenuBtn = CreateButton("MainMenuButton", buttonsRow.transform, "Main Menu", new Color(0.30f, 0.22f, 0.24f, 1f));

            creditsOverlay.SetActive(false);

            GameEndingController controller = canvasGo.GetComponent<GameEndingController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("endingSequence").objectReferenceValue = epilogueSequence;
            so.FindProperty("autoStartOnStart").boolValue = true;
            so.FindProperty("creditsOverlay").objectReferenceValue = creditsOverlay;
            so.FindProperty("verseText").objectReferenceValue = verseText;
            so.FindProperty("runClearBadgeText").objectReferenceValue = runClearBadgeText;
            so.FindProperty("creditsText").objectReferenceValue = creditsText;
            so.FindProperty("returnToArenaButton").objectReferenceValue = arenaBtn;
            so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, scenePath, System.StringComparison.OrdinalIgnoreCase))
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigureCanvas(GameObject canvasGo, int sortingOrder)
        {
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static GameObject CreateCenteredCard(string name, Transform parent, Vector2 size, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static TMP_Text CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            float preferredHeight,
            TextAlignmentOptions alignment)
        {
            GameObject go = CreateUIObject(name, parent);
            LayoutElement layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = preferredHeight;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color bgColor)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            Image bg = btnGo.AddComponent<Image>();
            bg.color = bgColor;

            Button button = btnGo.AddComponent<Button>();
            button.targetGraphic = bg;

            GameObject textGo = CreateUIObject("Text (TMP)", btnGo.transform);
            RectTransform textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return button;
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string normalized = folderPath.Replace('\\', '/');
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
