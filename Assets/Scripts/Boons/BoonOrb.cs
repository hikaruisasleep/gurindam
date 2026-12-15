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
            if (billboardPromptToCamera && promptRoot != null && promptRoot.activeSelf && Camera.main != null)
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
                return;
            }

            var rootGo = new GameObject("InteractionPrompt");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, promptHeightOffset, 0f);
            rootGo.transform.localScale = Vector3.one * 0.006f;

            var canvas = rootGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 50;

            var rootRect = rootGo.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(460f, 110f);

            var bg = rootGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.10f, 0.85f);
            bg.raycastTarget = false;

            var layout = rootGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 12, 12);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            promptTitleText = CreatePromptText(
                "BoonTitleText",
                rootGo.transform,
                24f,
                enableAutoSize: true,
                minSize: 18f,
                maxSize: 28f,
                new Color(0.98f, 0.91f, 0.72f, 1f));

            promptKeyText = CreatePromptText(
                "InteractKeyText",
                rootGo.transform,
                24f,
                enableAutoSize: false,
                minSize: 24f,
                maxSize: 24f,
                new Color(1f, 0.82f, 0.35f, 1f));

            promptRoot = rootGo;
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
