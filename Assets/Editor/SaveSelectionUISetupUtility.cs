using Gurindam.SaveSystem;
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
    /// Idempotently builds and wires the 3-slot Save Selection UI inside Assets/Scenes/save-selection.unity.
    /// </summary>
    public static class SaveSelectionUISetupUtility
    {
        private const string SaveSelectionScenePath = "Assets/Scenes/save-selection.unity";
        private const string RootObjectName = "SaveSelectionRoot";

        [MenuItem("Gurindam/UI/Setup Save Selection UI")]
        public static void SetupSaveSelectionUI()
        {
            Scene scene = EditorSceneManager.OpenScene(SaveSelectionScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[SaveSelectionUISetupUtility] Failed to open scene '{SaveSelectionScenePath}'.");
                return;
            }

            EnsureEventSystem();
            Canvas canvas = EnsureCanvas();

            Transform existingRoot = canvas.transform.Find(RootObjectName);
            if (existingRoot != null)
            {
                Object.DestroyImmediate(existingRoot.gameObject);
            }

            GameObject rootGo = CreateUIObject(RootObjectName, canvas.transform);
            StretchFull(rootGo.GetComponent<RectTransform>());

            Image rootBg = rootGo.AddComponent<Image>();
            rootBg.color = new Color(0.06f, 0.07f, 0.10f, 1f);

            SaveSelectionUI saveSelectionUI = rootGo.AddComponent<SaveSelectionUI>();

            // Main vertical layout container
            GameObject mainContainer = CreateUIObject("MainContainer", rootGo.transform);
            RectTransform mainRect = mainContainer.GetComponent<RectTransform>();
            StretchFull(mainRect, 60f, 60f, 40f, 40f);

            VerticalLayoutGroup mainLayout = mainContainer.AddComponent<VerticalLayoutGroup>();
            mainLayout.spacing = 24f;
            mainLayout.childAlignment = TextAnchor.UpperCenter;
            mainLayout.childControlWidth = true;
            mainLayout.childControlHeight = true;
            mainLayout.childForceExpandWidth = true;
            mainLayout.childForceExpandHeight = false;

            // Title
            TMP_Text titleText = CreateText("TitleText", mainContainer.transform, "SELECT SCHOLAR PROFILE", 40f, FontStyles.Bold, TextAlignmentOptions.Center, 64f);
            titleText.color = new Color(0.95f, 0.90f, 0.76f, 1f);

            // Status Banner (hidden by default)
            GameObject statusBanner = CreateUIObject("StatusBanner", mainContainer.transform);
            LayoutElement bannerLayout = statusBanner.AddComponent<LayoutElement>();
            bannerLayout.preferredHeight = 48f;
            Image bannerBg = statusBanner.AddComponent<Image>();
            bannerBg.color = new Color(0.45f, 0.18f, 0.14f, 0.95f);

            TMP_Text statusBannerText = CreateText("StatusBannerText", statusBanner.transform, string.Empty, 20f, FontStyles.Normal, TextAlignmentOptions.Center, 48f);
            StretchFull(statusBannerText.rectTransform, 16f, 16f, 4f, 4f);
            statusBanner.SetActive(false);

            // Slots container
            GameObject slotsRow = CreateUIObject("SlotsContainer", mainContainer.transform);
            LayoutElement slotsRowLayoutElement = slotsRow.AddComponent<LayoutElement>();
            slotsRowLayoutElement.flexibleHeight = 1f;
            slotsRowLayoutElement.preferredHeight = 560f;

            HorizontalLayoutGroup slotsLayout = slotsRow.AddComponent<HorizontalLayoutGroup>();
            slotsLayout.spacing = 28f;
            slotsLayout.childAlignment = TextAnchor.MiddleCenter;
            slotsLayout.childControlWidth = true;
            slotsLayout.childControlHeight = true;
            slotsLayout.childForceExpandWidth = true;
            slotsLayout.childForceExpandHeight = true;

            var builtCards = new SaveSelectionUI.SlotCardUI[SaveSelectionUI.SlotCount];
            for (int i = 0; i < SaveSelectionUI.SlotCount; i++)
            {
                builtCards[i] = BuildSlotCard(slotsRow.transform, i);
            }

            // Footer with Back button
            GameObject footer = CreateUIObject("Footer", mainContainer.transform);
            LayoutElement footerLayoutElem = footer.AddComponent<LayoutElement>();
            footerLayoutElem.preferredHeight = 60f;
            HorizontalLayoutGroup footerLayout = footer.AddComponent<HorizontalLayoutGroup>();
            footerLayout.childAlignment = TextAnchor.MiddleCenter;
            footerLayout.childControlWidth = false;
            footerLayout.childControlHeight = false;

            Button backButton = CreateButton("BackButton", footer.transform, "Back to Main Menu", new Vector2(280f, 52f), new Color(0.22f, 0.24f, 0.30f, 1f));

            // Delete Confirmation Modal
            GameObject modalGo = CreateUIObject("DeleteConfirmationModal", rootGo.transform);
            StretchFull(modalGo.GetComponent<RectTransform>());
            Image modalBackdrop = modalGo.AddComponent<Image>();
            modalBackdrop.color = new Color(0.02f, 0.02f, 0.04f, 0.82f);

            GameObject modalPanel = CreateUIObject("ModalPanel", modalGo.transform);
            RectTransform modalPanelRect = modalPanel.GetComponent<RectTransform>();
            modalPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalPanelRect.sizeDelta = new Vector2(520f, 260f);
            Image modalPanelBg = modalPanel.AddComponent<Image>();
            modalPanelBg.color = new Color(0.14f, 0.15f, 0.20f, 1f);

            VerticalLayoutGroup modalLayout = modalPanel.AddComponent<VerticalLayoutGroup>();
            modalLayout.padding = new RectOffset(32, 32, 28, 28);
            modalLayout.spacing = 24f;
            modalLayout.childAlignment = TextAnchor.MiddleCenter;
            modalLayout.childControlWidth = true;
            modalLayout.childControlHeight = true;
            modalLayout.childForceExpandWidth = true;
            modalLayout.childForceExpandHeight = false;

            TMP_Text deleteConfirmText = CreateText("DeleteConfirmationText", modalPanel.transform, "Delete this save slot?", 22f, FontStyles.Normal, TextAlignmentOptions.Center, 84f);

            GameObject modalButtons = CreateUIObject("ModalButtons", modalPanel.transform);
            LayoutElement modalButtonsLayoutElem = modalButtons.AddComponent<LayoutElement>();
            modalButtonsLayoutElem.preferredHeight = 52f;
            HorizontalLayoutGroup modalButtonsLayout = modalButtons.AddComponent<HorizontalLayoutGroup>();
            modalButtonsLayout.spacing = 20f;
            modalButtonsLayout.childAlignment = TextAnchor.MiddleCenter;
            modalButtonsLayout.childControlWidth = true;
            modalButtonsLayout.childControlHeight = true;
            modalButtonsLayout.childForceExpandWidth = true;
            modalButtonsLayout.childForceExpandHeight = true;

            Button confirmDeleteButton = CreateButton("ConfirmDeleteButton", modalButtons.transform, "Confirm", new Vector2(180f, 50f), new Color(0.65f, 0.18f, 0.18f, 1f));
            Button cancelDeleteButton = CreateButton("CancelDeleteButton", modalButtons.transform, "Cancel", new Vector2(180f, 50f), new Color(0.24f, 0.26f, 0.32f, 1f));

            modalGo.SetActive(false);

            // Wire SerializedObject fields
            WireSaveSelectionUI(
                saveSelectionUI,
                builtCards,
                statusBanner,
                statusBannerText,
                modalGo,
                deleteConfirmText,
                confirmDeleteButton,
                cancelDeleteButton,
                backButton);

            EditorUtility.SetDirty(saveSelectionUI);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[SaveSelectionUISetupUtility] Save Selection UI setup complete and saved.");
        }

        private static SaveSelectionUI.SlotCardUI BuildSlotCard(Transform parent, int index)
        {
            int slotNumber = index + 1;
            string profileId = $"slot{slotNumber}";
            string defaultName = $"Scholar {slotNumber}";

            GameObject cardGo = CreateUIObject($"SlotCard_{slotNumber}", parent);
            Image cardBg = cardGo.AddComponent<Image>();
            cardBg.color = new Color(0.12f, 0.13f, 0.18f, 0.96f);

            VerticalLayoutGroup layout = cardGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            TMP_Text headerText = CreateText("SlotHeaderText", cardGo.transform, $"SLOT {slotNumber}", 20f, FontStyles.Bold, TextAlignmentOptions.Center, 32f);
            headerText.color = new Color(0.70f, 0.74f, 0.84f, 1f);

            TMP_Text profileNameText = CreateText("ProfileNameText", cardGo.transform, defaultName, 28f, FontStyles.Bold, TextAlignmentOptions.Center, 40f);
            profileNameText.color = Color.white;

            TMP_Text statusText = CreateText("StatusText", cardGo.transform, "Empty", 18f, FontStyles.Italic, TextAlignmentOptions.Center, 28f);
            statusText.color = new Color(0.85f, 0.78f, 0.52f, 1f);

            TMP_Text metadataText = CreateText("MetadataText", cardGo.transform, "Empty Slot", 19f, FontStyles.Normal, TextAlignmentOptions.TopLeft, 180f);
            metadataText.GetComponent<LayoutElement>().flexibleHeight = 1f;
            metadataText.color = new Color(0.86f, 0.88f, 0.92f, 1f);

            TMP_InputField nameInput = CreateInputField("NameInputField", cardGo.transform, defaultName);

            Button createButton = CreateButton("CreateButton", cardGo.transform, "Create Profile", new Vector2(0f, 48f), new Color(0.18f, 0.46f, 0.34f, 1f));
            Button loadButton = CreateButton("LoadButton", cardGo.transform, "Load Profile", new Vector2(0f, 48f), new Color(0.20f, 0.38f, 0.62f, 1f));
            Button deleteButton = CreateButton("DeleteButton", cardGo.transform, "Delete", new Vector2(0f, 44f), new Color(0.55f, 0.18f, 0.18f, 1f));

            return new SaveSelectionUI.SlotCardUI
            {
                profileId = profileId,
                defaultProfileName = defaultName,
                root = cardGo,
                slotHeaderText = headerText,
                profileNameText = profileNameText,
                metadataText = metadataText,
                statusText = statusText,
                nameInputField = nameInput,
                createButton = createButton,
                loadButton = loadButton,
                deleteButton = deleteButton
            };
        }

        private static void WireSaveSelectionUI(
            SaveSelectionUI ui,
            SaveSelectionUI.SlotCardUI[] cards,
            GameObject statusBannerRoot,
            TMP_Text statusBannerText,
            GameObject deleteModal,
            TMP_Text deleteConfirmText,
            Button confirmDeleteButton,
            Button cancelDeleteButton,
            Button backButton)
        {
            SerializedObject so = new SerializedObject(ui);
            SerializedProperty cardsProp = so.FindProperty("slotCards");
            cardsProp.arraySize = cards.Length;

            for (int i = 0; i < cards.Length; i++)
            {
                SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("profileId").stringValue = cards[i].profileId;
                elem.FindPropertyRelative("defaultProfileName").stringValue = cards[i].defaultProfileName;
                elem.FindPropertyRelative("root").objectReferenceValue = cards[i].root;
                elem.FindPropertyRelative("slotHeaderText").objectReferenceValue = cards[i].slotHeaderText;
                elem.FindPropertyRelative("profileNameText").objectReferenceValue = cards[i].profileNameText;
                elem.FindPropertyRelative("metadataText").objectReferenceValue = cards[i].metadataText;
                elem.FindPropertyRelative("statusText").objectReferenceValue = cards[i].statusText;
                elem.FindPropertyRelative("nameInputField").objectReferenceValue = cards[i].nameInputField;
                elem.FindPropertyRelative("createButton").objectReferenceValue = cards[i].createButton;
                elem.FindPropertyRelative("loadButton").objectReferenceValue = cards[i].loadButton;
                elem.FindPropertyRelative("deleteButton").objectReferenceValue = cards[i].deleteButton;
            }

            so.FindProperty("statusBannerRoot").objectReferenceValue = statusBannerRoot;
            so.FindProperty("statusBannerText").objectReferenceValue = statusBannerText;
            so.FindProperty("deleteConfirmationModal").objectReferenceValue = deleteModal;
            so.FindProperty("deleteConfirmationText").objectReferenceValue = deleteConfirmText;
            so.FindProperty("confirmDeleteButton").objectReferenceValue = confirmDeleteButton;
            so.FindProperty("cancelDeleteButton").objectReferenceValue = cancelDeleteButton;
            so.FindProperty("backButton").objectReferenceValue = backButton;
            so.FindProperty("gameplaySceneName").stringValue = "Arena";
            so.FindProperty("mainMenuSceneName").stringValue = "mainmenu";
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Canvas EnsureCanvas()
        {
            Canvas existing = Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (existing != null)
            {
                return existing;
            }

            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null)
            {
                return;
            }

            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            TextAlignmentOptions alignment,
            float preferredHeight)
        {
            GameObject go = CreateUIObject(name, parent);
            LayoutElement layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = preferredHeight;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 size, Color bgColor)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            RectTransform rect = btnGo.GetComponent<RectTransform>();
            if (size.x > 0f)
            {
                rect.sizeDelta = size;
            }

            LayoutElement layout = btnGo.AddComponent<LayoutElement>();
            layout.preferredHeight = size.y > 0f ? size.y : 48f;
            if (size.x > 0f)
            {
                layout.preferredWidth = size.x;
            }

            Image bg = btnGo.AddComponent<Image>();
            bg.color = bgColor;

            Button button = btnGo.AddComponent<Button>();
            button.targetGraphic = bg;

            TMP_Text tmp = CreateText("Text (TMP)", btnGo.transform, label, 20f, FontStyles.Bold, TextAlignmentOptions.Center, 0f);
            StretchFull(tmp.rectTransform);
            return button;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string defaultText)
        {
            GameObject inputGo = CreateUIObject(name, parent);
            LayoutElement layout = inputGo.AddComponent<LayoutElement>();
            layout.preferredHeight = 46f;

            Image bg = inputGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.12f, 1f);

            GameObject textAreaGo = CreateUIObject("Text Area", inputGo.transform);
            RectTransform textAreaRect = textAreaGo.GetComponent<RectTransform>();
            StretchFull(textAreaRect, 12f, 12f, 6f, 6f);
            textAreaGo.AddComponent<RectMask2D>();

            TMP_Text placeholder = CreateText("Placeholder", textAreaGo.transform, "Enter scholar name...", 18f, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, 0f);
            StretchFull(placeholder.rectTransform);
            placeholder.color = new Color(0.55f, 0.58f, 0.65f, 0.75f);

            TMP_Text textComponent = CreateText("Text", textAreaGo.transform, string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, 0f);
            StretchFull(textComponent.rectTransform);
            textComponent.color = Color.white;

            TMP_InputField inputField = inputGo.AddComponent<TMP_InputField>();
            inputField.targetGraphic = bg;
            inputField.textViewport = textAreaRect;
            inputField.textComponent = textComponent;
            inputField.placeholder = placeholder;
            inputField.characterLimit = 24;
            inputField.text = defaultText;

            return inputField;
        }
    }
}
