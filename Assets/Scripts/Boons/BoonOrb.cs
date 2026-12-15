using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gurindam.Boons
{
    /// <summary>
    /// World-space orb representing one of the 4 offered Puteri after clearing all waves.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class BoonOrb : MonoBehaviour
    {
        [SerializeField] private bool requireInteractKey = true;
        [SerializeField] private Key interactKey = Key.F;
        [SerializeField] private string interactActionName = "Interact";

        [Header("Interaction Prompt")]
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text promptTitleText;
        [SerializeField] private TMP_Text promptKeyText;
        [SerializeField] private float promptHeightOffset = 1.6f;
        [SerializeField] private bool billboardPromptToCamera = true;

        private BoonPrincess princess;
        private Action<BoonOrb> onInteracted;
        private InputAction interactAction;
        private Canvas promptCanvas;
        private bool playerInRange;
        private bool consumed;

        public BoonPrincess Princess => princess;
        public string CurrentBoonTitle => GetBoonTitle(princess);
        public string CurrentInteractKeyLabel => GetInteractKeyLabel(interactAction, interactKey);
        public bool IsPromptVisible => promptRoot != null && promptRoot.activeSelf;
        public TMP_Text PromptTitleText => promptTitleText;
        public TMP_Text PromptKeyText => promptKeyText;

        private void Awake()
        {
            ResolveInteractAction();
            EnsurePromptUI();
            RefreshPromptText();
            SetPromptVisible(false);
        }

        private void OnEnable()
        {
            ResolveInteractAction();
        }

        public void Initialize(BoonPrincess assignedPrincess, Action<BoonOrb> interactedCallback)
        {
            princess = assignedPrincess;
            onInteracted = interactedCallback;
            consumed = false;
            playerInRange = false;

            ResolveInteractAction();
            EnsurePromptUI();
            RefreshPromptText();
            SetPromptVisible(false);
        }

        private void Update()
        {
            if (consumed || !playerInRange || !requireInteractKey || Time.timeScale <= 0f || GameplayTimeController.HasActivePause)
            {
                return;
            }

            if (WasInteractPressedThisFrame())
            {
                Interact();
            }
        }

        private void LateUpdate()
        {
            if (billboardPromptToCamera &&
                promptRoot != null &&
                promptRoot.activeSelf &&
                Camera.main != null &&
                promptCanvas != null &&
                promptCanvas.renderMode == RenderMode.WorldSpace)
            {
                promptRoot.transform.rotation = Camera.main.transform.rotation;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (consumed || !IsPlayerCollider(other))
            {
                return;
            }

            playerInRange = true;
            if (!requireInteractKey)
            {
                Interact();
                return;
            }

            EnsurePromptUI();
            RefreshPromptText();
            SetPromptVisible(true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsPlayerCollider(other))
            {
                playerInRange = false;
                SetPromptVisible(false);
            }
        }

        public static string GetBoonTitle(BoonPrincess princess)
        {
            switch (princess)
            {
                case BoonPrincess.MayangSari:
                    return "Boon of the Unyielding Pillar";
                case BoonPrincess.MelurSari:
                    return "Boon of the Relentless Tempest";
                case BoonPrincess.KenangaWangi:
                    return "Boon of the Piercing Horizon";
                case BoonPrincess.CempakaIndah:
                    return "Boon of the Untraceable Gale";
                case BoonPrincess.KemuningEmas:
                    return "Boon of the Fatal Thread";
                case BoonPrincess.TanjungEmbun:
                    return "Boon of the Still Water";
                case BoonPrincess.BungaPurnama:
                    return "Boon of the Silent Dusk";
                default:
                    return $"Boon of {princess}";
            }
        }

        public static string GetInteractKeyLabel(InputAction action, Key fallbackKey = Key.F)
        {
            if (action != null)
            {
                string display = action.GetBindingDisplayString(
                    InputBinding.DisplayStringOptions.DontIncludeInteractions,
                    group: "Keyboard&Mouse");

                if (string.IsNullOrWhiteSpace(display))
                {
                    display = action.GetBindingDisplayString(
                        InputBinding.DisplayStringOptions.DontIncludeInteractions);
                }

                if (!string.IsNullOrWhiteSpace(display))
                {
                    return display.Trim().ToUpperInvariant();
                }
            }

            return fallbackKey != Key.None ? fallbackKey.ToString().ToUpperInvariant() : "F";
        }

        public static string FormatKeyPrompt(string keyLabel)
        {
            string label = string.IsNullOrWhiteSpace(keyLabel) ? "F" : keyLabel.Trim();
            return $"[{label}]";
        }

        private void ResolveInteractAction()
        {
            if (interactAction == null && !string.IsNullOrWhiteSpace(interactActionName) && InputSystem.actions != null)
            {
                interactAction = InputSystem.actions.FindAction(interactActionName);
            }
        }

        private bool WasInteractPressedThisFrame()
        {
            if (interactAction != null && interactAction.WasPressedThisFrame())
            {
                return true;
            }

            bool keyboardPressed = Keyboard.current != null &&
                                   interactKey != Key.None &&
                                   Keyboard.current[interactKey].wasPressedThisFrame;
            bool gamepadPressed = Gamepad.current != null &&
                                  Gamepad.current.buttonSouth.wasPressedThisFrame;
            return keyboardPressed || gamepadPressed;
        }

        private void EnsurePromptUI()
        {
            if (promptRoot != null)
            {
                if (promptCanvas == null)
                {
                    promptCanvas = promptRoot.GetComponentInParent<Canvas>();
                }
                return;
            }

            var canvasGo = new GameObject("InteractionPromptCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            promptCanvas = canvasGo.AddComponent<Canvas>();
            promptCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            promptCanvas.sortingOrder = 15;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var panelGo = new GameObject("PromptPanel", typeof(RectTransform));
            panelGo.transform.SetParent(canvasGo.transform, false);

            var panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 140f);
            panelRect.sizeDelta = new Vector2(560f, 116f);

            var bg = panelGo.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.09f, 0.07f, 0.92f);
            bg.raycastTarget = false;

            var border = panelGo.AddComponent<Outline>();
            border.effectColor = new Color(0.82f, 0.66f, 0.30f, 0.95f);
            border.effectDistance = new Vector2(2f, -2f);

            var layout = panelGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 16, 16);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            promptTitleText = CreatePromptText(
                "BoonTitleText",
                panelGo.transform,
                30f,
                enableAutoSize: true,
                minSize: 22f,
                maxSize: 32f,
                new Color(0.98f, 0.91f, 0.72f, 1f));

            promptKeyText = CreatePromptText(
                "InteractKeyText",
                panelGo.transform,
                26f,
                enableAutoSize: false,
                minSize: 26f,
                maxSize: 26f,
                new Color(1f, 0.82f, 0.35f, 1f));

            promptRoot = canvasGo;
            promptRoot.SetActive(false);
        }

        private static TMP_Text CreatePromptText(
            string objectName,
            Transform parent,
            float fontSize,
            bool enableAutoSize,
            float minSize,
            float maxSize,
            Color color)
        {
            var textGo = new GameObject(objectName);
            textGo.transform.SetParent(parent, false);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = enableAutoSize;
            if (enableAutoSize)
            {
                tmp.fontSizeMin = minSize;
                tmp.fontSizeMax = maxSize;
            }
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void RefreshPromptText()
        {
            if (promptTitleText != null)
            {
                promptTitleText.text = CurrentBoonTitle;
            }

            if (promptKeyText != null)
            {
                promptKeyText.text = FormatKeyPrompt(CurrentInteractKeyLabel);
            }
        }

        private void SetPromptVisible(bool visible)
        {
            if (promptRoot != null && promptRoot.activeSelf != visible)
            {
                promptRoot.SetActive(visible);
            }
        }

        private static bool IsPlayerCollider(Collider other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<Player>() != null;
        }

        private void Interact()
        {
            if (consumed)
            {
                return;
            }

            consumed = true;
            SetPromptVisible(false);
            onInteracted?.Invoke(this);
        }
    }
}
