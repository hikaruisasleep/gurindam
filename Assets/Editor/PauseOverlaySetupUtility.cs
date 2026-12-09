using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.EditorTools
{
    /// <summary>
    /// Editor utilities to create a PauseOverlay inside Game UI.prefab and wire PauseMenuManager
    /// in the currently open gameplay scene.
    /// </summary>
    public static class PauseOverlaySetupUtility
    {
        private const string GameUIPrefabPath = "Assets/Prefabs/Game UI.prefab";

        [MenuItem("Gurindam/UI/Add PauseOverlay to Game UI Prefab")]
        public static void AddPauseOverlayToGameUIPrefab()
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(GameUIPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[PauseOverlaySetupUtility] Could not load prefab at '{GameUIPrefabPath}'.");
                return;
            }

            try
            {
                Transform existing = FindNamedRecursive(prefabRoot.transform, "PauseOverlay");
                if (existing != null)
                {
                    existing.gameObject.SetActive(false);
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, GameUIPrefabPath);
                    Debug.Log($"[PauseOverlaySetupUtility] 'PauseOverlay' already exists in '{GameUIPrefabPath}'. Ensured it starts inactive.");
                    return;
                }

                Transform canvasTransform = prefabRoot.GetComponentInChildren<Canvas>(true)?.transform ?? prefabRoot.transform;

                GameObject overlayGo = CreateUIObject("PauseOverlay", canvasTransform);
                RectTransform overlayRect = overlayGo.GetComponent<RectTransform>();
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                Image backdrop = overlayGo.AddComponent<Image>();
                backdrop.color = new Color(0.05f, 0.05f, 0.08f, 0.78f);

                GameObject panelGo = CreateUIObject("PausePanel", overlayGo.transform);
                RectTransform panelRect = panelGo.GetComponent<RectTransform>();
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.sizeDelta = new Vector2(360f, 340f);
                panelRect.anchoredPosition = Vector2.zero;

                Image panelBg = panelGo.AddComponent<Image>();
                panelBg.color = new Color(0.12f, 0.12f, 0.16f, 0.96f);

                VerticalLayoutGroup layout = panelGo.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(32, 32, 32, 32);
                layout.spacing = 16f;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childControlWidth = true;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                CreateLabel("TitleText", panelGo.transform, "PAUSED", 32f);
                CreateButton("ResumeButton", panelGo.transform, "Resume");
                CreateButton("RestartButton", panelGo.transform, "Restart");
                CreateButton("QuitButton", panelGo.transform, "Quit to Menu");

                overlayGo.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, GameUIPrefabPath);
                Debug.Log($"[PauseOverlaySetupUtility] Added 'PauseOverlay' to '{GameUIPrefabPath}'.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        [MenuItem("Gurindam/UI/Wire PauseMenuManager in Active Scene")]
        public static void WirePauseMenuManagerInActiveScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded)
            {
                Debug.LogWarning("[PauseOverlaySetupUtility] No loaded active scene found.");
                return;
            }

            PauseMenuManager manager = Object.FindFirstObjectByType<PauseMenuManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                GameObject mgrGo = new GameObject("PauseMenuManager");
                Undo.RegisterCreatedObjectUndo(mgrGo, "Create PauseMenuManager");
                manager = Undo.AddComponent<PauseMenuManager>(mgrGo);
            }
            else
            {
                Undo.RecordObject(manager, "Wire PauseMenuManager");
            }

            GameObject overlay = FindOverlayInScene(activeScene);
            if (overlay == null)
            {
                Debug.LogWarning(
                    $"[PauseOverlaySetupUtility] No 'PauseOverlay' found in scene '{activeScene.name}'. " +
                    "Run 'Gurindam/UI/Add PauseOverlay to Game UI Prefab' first and ensure Game UI is in the scene.",
                    manager);
                return;
            }

            Button resumeBtn = FindButton(overlay.transform, "ResumeButton", "Resume");
            Button restartBtn = FindButton(overlay.transform, "RestartButton", "Restart");
            Button quitBtn = FindButton(overlay.transform, "QuitButton", "Quit");

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("pauseOverlay").objectReferenceValue = overlay;
            if (resumeBtn != null)
            {
                so.FindProperty("firstSelectedButton").objectReferenceValue = resumeBtn.gameObject;
            }
            so.ApplyModifiedProperties();

            BindButtonListener(resumeBtn, manager.doButtonResume);
            BindButtonListener(restartBtn, manager.doButtonRestart);
            BindButtonListener(quitBtn, manager.doButtonQuitToMenu);

            overlay.SetActive(false);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log($"[PauseOverlaySetupUtility] Wired PauseMenuManager to '{overlay.name}' in scene '{activeScene.name}'.", manager);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void CreateLabel(string name, Transform parent, string text, float fontSize)
        {
            GameObject labelGo = CreateUIObject(name, parent);
            LayoutElement layout = labelGo.AddComponent<LayoutElement>();
            layout.preferredHeight = 48f;

            TextMeshProUGUI tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
        }

        private static Button CreateButton(string name, Transform parent, string label)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            LayoutElement layout = btnGo.AddComponent<LayoutElement>();
            layout.preferredHeight = 48f;

            Image bg = btnGo.AddComponent<Image>();
            bg.color = new Color(0.24f, 0.24f, 0.30f, 1f);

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
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;

            return button;
        }

        private static Button FindButton(Transform overlayRoot, string exactName, string fallbackContains)
        {
            Transform exact = FindNamedRecursive(overlayRoot, exactName);
            if (exact != null && exact.TryGetComponent(out Button exactBtn))
            {
                return exactBtn;
            }

            Button[] buttons = overlayRoot.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name.IndexOf(fallbackContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return buttons[i];
                }
            }

            return null;
        }

        private static void BindButtonListener(Button button, UnityAction action)
        {
            if (button == null || action == null)
            {
                return;
            }

            string methodName = action.Method.Name;
            Object targetObj = action.Target as Object;
            int count = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                if (button.onClick.GetPersistentTarget(i) == targetObj &&
                    button.onClick.GetPersistentMethodName(i) == methodName)
                {
                    return;
                }
            }

            Undo.RecordObject(button, $"Bind {button.name} onClick");
            UnityEventTools.AddPersistentListener(button.onClick, action);
            EditorUtility.SetDirty(button);
        }

        private static GameObject FindOverlayInScene(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject match = FindNamedRecursive(roots[i].transform, "PauseOverlay")?.gameObject
                    ?? FindNamedRecursive(roots[i].transform, "Pause Overlay")?.gameObject
                    ?? FindNamedRecursive(roots[i].transform, "PauseMenu")?.gameObject;
                if (match != null)
                {
                    return match;
                }
            }

            return null;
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
