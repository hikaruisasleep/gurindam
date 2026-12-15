using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gurindam.UI
{
    /// <summary>
    /// Controls the About screen: auto-scrolls credits smoothly, hands scroll control to the
    /// player on click or scroll input, and returns to the Main Menu when Escape is pressed.
    /// </summary>
    public class AboutScreenController : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IScrollHandler
    {
        [Header("Scroll")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private float autoScrollPixelsPerSecond = 55f;
        [SerializeField] private float startDelaySeconds = 4f;

        [Header("UI")]
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private string autoScrollHint = "Click or scroll to take control  •  ESC to return";
        [SerializeField] private string manualScrollHint = "Scroll to read  •  ESC to return";

        [Header("Navigation")]
        [SerializeField] private string mainMenuSceneName = "mainmenu";

        private bool autoScrollActive = true;
        private float elapsedSinceStart;
        private bool isReturning;

        public bool IsAutoScrollActive => autoScrollActive;

        private void Start()
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            if (scrollRect == null)
            {
                scrollRect = GetComponentInChildren<ScrollRect>(true);
            }

            if (scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 1f;
            }

            autoScrollActive = true;
            elapsedSinceStart = 0f;
            UpdateHintText();
        }

        private void Update()
        {
            if (WasReturnPressedThisFrame())
            {
                ReturnToMainMenu();
                return;
            }

            if (!autoScrollActive)
            {
                return;
            }

            if (WasManualTakeoverInputDetected())
            {
                StopAutoScroll();
                return;
            }

            elapsedSinceStart += Time.unscaledDeltaTime;
            if (elapsedSinceStart < startDelaySeconds || scrollRect == null || scrollRect.content == null)
            {
                return;
            }

            RectTransform viewport = scrollRect.viewport != null
                ? scrollRect.viewport
                : scrollRect.GetComponent<RectTransform>();

            if (viewport == null)
            {
                return;
            }

            float scrollableHeight = scrollRect.content.rect.height - viewport.rect.height;
            if (scrollableHeight <= 1f)
            {
                StopAutoScroll();
                return;
            }

            float deltaNormalized = (autoScrollPixelsPerSecond / scrollableHeight) * Time.unscaledDeltaTime;
            float nextPos = scrollRect.verticalNormalizedPosition - deltaNormalized;
            if (nextPos <= 0f)
            {
                scrollRect.verticalNormalizedPosition = 0f;
                StopAutoScroll();
            }
            else
            {
                scrollRect.verticalNormalizedPosition = nextPos;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            StopAutoScroll();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            StopAutoScroll();
        }

        public void OnScroll(PointerEventData eventData)
        {
            StopAutoScroll();
        }

        public void StopAutoScroll()
        {
            if (!autoScrollActive)
            {
                return;
            }

            autoScrollActive = false;
            UpdateHintText();
        }

        public void ReturnToMainMenu()
        {
            if (isReturning)
            {
                return;
            }

            isReturning = true;
            string target = string.IsNullOrWhiteSpace(mainMenuSceneName) ? "mainmenu" : mainMenuSceneName;
            SceneManager.LoadScene(target);
        }

        private void UpdateHintText()
        {
            if (hintText != null)
            {
                hintText.text = autoScrollActive ? autoScrollHint : manualScrollHint;
            }
        }

        private static bool WasReturnPressedThisFrame()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                return true;
            }

            return Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        }

        private static bool WasManualTakeoverInputDetected()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame ||
                    mouse.rightButton.wasPressedThisFrame ||
                    mouse.middleButton.wasPressedThisFrame)
                {
                    return true;
                }

                if (Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f)
                {
                    return true;
                }
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }

            return false;
        }
    }
}
