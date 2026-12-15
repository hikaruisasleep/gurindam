using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pause overlay controller for gameplay scenes (Arena, Dungeons).
///
/// Drop this component on a GameObject that is always active, assign the
/// overlay root (inactive by default) and point the Buttons' OnClick() list at
/// <see cref="doButtonResume"/>, <see cref="doButtonRestart"/> and
/// <see cref="doButtonQuitToMenu"/>.
///
/// Pausing sets <see cref="Time.timeScale"/> to 0, so the overlay itself must
/// animate and read input with unscaled time.
/// </summary>
public class PauseMenuManager : MonoBehaviour
{
    [Header("Overlay")]
    [Tooltip("Root of the pause overlay. Left inactive on play and toggled when pausing.")]
    [SerializeField] private GameObject pauseOverlay;

    [Tooltip("Optional first button to select when the overlay opens, for gamepad navigation.")]
    [SerializeField] private GameObject firstSelectedButton;

    [Header("Input")]
    [Tooltip("Optional explicit action. Leave empty to use the built-in Escape / gamepad Start polling.")]
    [SerializeField] private InputActionReference pauseAction;

    [Tooltip("Poll the Escape key and the gamepad Start button directly. Works with no Inspector wiring.")]
    [SerializeField] private bool pollPauseKeys = true;

    [Header("Time")]
    [Tooltip("Time scale applied while paused. 0 freezes gameplay completely.")]
    [SerializeField] private float pausedTimeScale = 0f;

    [Tooltip("Mute audio while paused by toggling AudioListener.pause.")]
    [SerializeField] private bool pauseAudio = true;

    [Header("Scene Flow")]
    [Tooltip("Scene loaded by the Quit button. Leave empty to quit the application instead.")]
    [SerializeField] private string mainMenuSceneName = "mainmenu";

    [Tooltip("Scene reloaded by the Restart button. Leave empty to use the active scene.")]
    [SerializeField] private string gameplaySceneName = "Arena";

    [Header("Cursor")]
    [Tooltip("Unlocks the cursor while paused and restores it on resume.")]
    [SerializeField] private bool manageCursor = true;

    [Header("Confirmation Dialog")]
    [Tooltip("Require confirmation before Restart or Quit to Menu forfeits the current run.")]
    [SerializeField] private bool requireExitConfirmation = true;
    [SerializeField] private GameObject confirmDialogRoot;
    [SerializeField] private TMP_Text confirmTitleText;
    [SerializeField] private TMP_Text confirmMessageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    public enum PendingExitAction
    {
        None = 0,
        Restart = 1,
        QuitToMenu = 2
    }

    private bool isPaused;
    private bool cursorWasVisible;
    private CursorLockMode previousCursorLockMode;
    private PendingExitAction pendingExitAction = PendingExitAction.None;

    /// <summary>True while the game is paused.</summary>
    public bool IsPaused => isPaused;

    /// <summary>True while the Restart / Quit confirmation dialog is visible.</summary>
    public bool IsConfirmationOpen => confirmDialogRoot != null && confirmDialogRoot.activeSelf;

    /// <summary>The exit action awaiting confirmation, if any.</summary>
    public PendingExitAction CurrentPendingAction => pendingExitAction;

    public TMP_Text ConfirmTitleText => confirmTitleText;
    public TMP_Text ConfirmMessageText => confirmMessageText;

    private void Awake()
    {
        ResolveSceneReferences();
        CloseConfirmation();
        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(false);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (isPaused)
        {
            Resume();
        }

        ResolveSceneReferences();
        CloseConfirmation();
        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(false);
        }
    }

    private void ResolveSceneReferences()
    {
        if (pauseOverlay == null)
        {
            pauseOverlay = FindOverlayInScene(SceneManager.GetActiveScene());
        }

        if (firstSelectedButton == null && pauseOverlay != null)
        {
            var firstBtn = pauseOverlay.GetComponentInChildren<UnityEngine.UI.Button>(true);
            if (firstBtn != null)
            {
                firstSelectedButton = firstBtn.gameObject;
            }
        }
    }

    private static GameObject FindOverlayInScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return null;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            GameObject match = FindNamedRecursive(roots[i].transform, "PauseOverlay")
                ?? FindNamedRecursive(roots[i].transform, "Pause Overlay")
                ?? FindNamedRecursive(roots[i].transform, "PauseMenu");
            if (match != null)
            {
                return match;
            }
        }

        return null;
    }

    private static GameObject FindNamedRecursive(Transform current, string targetName)
    {
        if (current == null)
        {
            return null;
        }

        if (string.Equals(current.name, targetName, System.StringComparison.Ordinal))
        {
            return current.gameObject;
        }

        for (int i = 0; i < current.childCount; i++)
        {
            GameObject found = FindNamedRecursive(current.GetChild(i), targetName);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.performed += OnPauseActionPerformed;
            pauseAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (pauseAction != null && pauseAction.action != null)
        {
            pauseAction.action.performed -= OnPauseActionPerformed;
        }

        // Never leave the game frozen if this component is disabled mid-pause.
        if (isPaused)
        {
            Resume();
        }
    }

    private void Update()
    {
        if (pauseAction != null && pauseAction.action != null)
        {
            return; // handled by the action callback
        }

        if (!pollPauseKeys)
        {
            return;
        }

        // Poll devices directly so pausing works without any Inspector wiring.
        // Unscaled time is irrelevant here: these are per-frame edge reads.
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
            return;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null && gamepad.startButton.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    private void OnPauseActionPerformed(InputAction.CallbackContext context)
    {
        TogglePause();
    }

    /// <summary>Pauses if running, closes confirmation if open, or resumes if paused.</summary>
    public void TogglePause()
    {
        if (isPaused)
        {
            if (IsConfirmationOpen)
            {
                CloseConfirmation();
                SelectButton(firstSelectedButton);
                return;
            }

            Resume();
        }
        else
        {
            Pause();
        }
    }

    /// <summary>Freezes gameplay and shows the overlay.</summary>
    public void Pause()
    {
        if (isPaused)
        {
            return;
        }

        if (pauseOverlay == null)
        {
            ResolveSceneReferences();
        }

        if (pauseOverlay == null)
        {
            Debug.LogWarning($"[{nameof(PauseMenuManager)}] Cannot pause: pauseOverlay is not assigned or found in the active scene.", this);
            return;
        }

        isPaused = true;
        GameplayTimeController.AcquirePause(this, pausedTimeScale);

        if (pauseAudio)
        {
            AudioListener.pause = true;
        }

        if (manageCursor)
        {
            cursorWasVisible = Cursor.visible;
            previousCursorLockMode = Cursor.lockState;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        CloseConfirmation();

        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(true);
        }

        SelectButton(firstSelectedButton);
    }

    /// <summary>Restores gameplay and hides the overlay. Safe to call when not paused.</summary>
    public void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        CloseConfirmation();
        isPaused = false;
        GameplayTimeController.ReleasePause(this);

        if (pauseAudio)
        {
            AudioListener.pause = false;
        }

        if (manageCursor)
        {
            Cursor.visible = cursorWasVisible;
            Cursor.lockState = previousCursorLockMode;
        }

        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(false);
        }
    }

    /// <summary>Resume button.</summary>
    public void doButtonResume()
    {
        Resume();
    }

    /// <summary>Restart button: prompts for confirmation (forfeits current run) or reloads immediately.</summary>
    public void doButtonRestart()
    {
        if (requireExitConfirmation)
        {
            OpenConfirmation(PendingExitAction.Restart);
            return;
        }

        ExecuteRestart();
    }

    /// <summary>Quit button: prompts for confirmation (forfeits current run) or returns to menu immediately.</summary>
    public void doButtonQuitToMenu()
    {
        if (requireExitConfirmation)
        {
            OpenConfirmation(PendingExitAction.QuitToMenu);
            return;
        }

        ExecuteQuitToMenu();
    }

    /// <summary>Confirms the pending Restart or Quit to Menu action.</summary>
    public void doButtonConfirmExit()
    {
        PendingExitAction action = pendingExitAction;
        CloseConfirmation();

        switch (action)
        {
            case PendingExitAction.Restart:
                ExecuteRestart();
                break;
            case PendingExitAction.QuitToMenu:
                ExecuteQuitToMenu();
                break;
        }
    }

    /// <summary>Cancels the pending Restart or Quit to Menu action and returns to the pause menu.</summary>
    public void doButtonCancelExit()
    {
        CloseConfirmation();
        SelectButton(firstSelectedButton);
    }

    private void ExecuteRestart()
    {
        Resume();
        GameplayTimeController.ResetAll();
        LoadScene(string.IsNullOrWhiteSpace(gameplaySceneName)
            ? SceneManager.GetActiveScene().name
            : gameplaySceneName);
    }

    private void ExecuteQuitToMenu()
    {
        Resume();
        GameplayTimeController.ResetAll();

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        LoadScene(mainMenuSceneName);
    }

    private void OpenConfirmation(PendingExitAction action)
    {
        pendingExitAction = action;
        EnsureConfirmDialogUI();

        if (confirmTitleText != null)
        {
            confirmTitleText.text = action == PendingExitAction.Restart
                ? "Restart Run?"
                : "Quit to Menu?";
        }

        if (confirmMessageText != null)
        {
            confirmMessageText.text = action == PendingExitAction.Restart
                ? "Restarting will forfeit your current run and all active boons."
                : "Quitting will forfeit your current run and return to the main menu.";
        }

        if (confirmDialogRoot != null)
        {
            confirmDialogRoot.transform.SetAsLastSibling();
            confirmDialogRoot.SetActive(true);
        }

        SelectButton(cancelButton != null ? cancelButton.gameObject : null);
    }

    private void CloseConfirmation()
    {
        pendingExitAction = PendingExitAction.None;
        if (confirmDialogRoot != null && confirmDialogRoot.activeSelf)
        {
            confirmDialogRoot.SetActive(false);
        }
    }

    private void EnsureConfirmDialogUI()
    {
        if (confirmDialogRoot == null && pauseOverlay != null)
        {
            BuildDefaultConfirmDialogUI(pauseOverlay.transform);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(doButtonConfirmExit);
            confirmButton.onClick.AddListener(doButtonConfirmExit);
        }

        if (cancelButton != null)
        {
            cancelButton.onClick.RemoveListener(doButtonCancelExit);
            cancelButton.onClick.AddListener(doButtonCancelExit);
        }
    }

    private void BuildDefaultConfirmDialogUI(Transform parent)
    {
        var backdropGo = new GameObject("ConfirmDialog", typeof(RectTransform));
        backdropGo.transform.SetParent(parent, false);

        var backdropRect = backdropGo.GetComponent<RectTransform>();
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        var backdropImg = backdropGo.AddComponent<Image>();
        backdropImg.color = new Color(0.03f, 0.03f, 0.05f, 0.72f);

        var panelGo = new GameObject("ConfirmPanel", typeof(RectTransform));
        panelGo.transform.SetParent(backdropGo.transform, false);

        var panelRect = panelGo.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(480f, 250f);
        panelRect.anchoredPosition = Vector2.zero;

        var panelBg = panelGo.AddComponent<Image>();
        panelBg.color = new Color(0.11f, 0.09f, 0.07f, 0.98f);

        var border = panelGo.AddComponent<Outline>();
        border.effectColor = new Color(0.82f, 0.66f, 0.30f, 0.95f);
        border.effectDistance = new Vector2(2f, -2f);

        var layout = panelGo.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 24, 24);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        confirmTitleText = CreateDialogText("ConfirmTitleText", panelGo.transform, 28f, FontStyles.Bold, new Color(0.98f, 0.91f, 0.72f, 1f));
        confirmMessageText = CreateDialogText("ConfirmMessageText", panelGo.transform, 20f, FontStyles.Normal, new Color(0.92f, 0.90f, 0.86f, 1f));

        var buttonRow = new GameObject("ButtonRow", typeof(RectTransform));
        buttonRow.transform.SetParent(panelGo.transform, false);
        var rowLayout = buttonRow.AddComponent<HorizontalLayoutGroup>();
        rowLayout.spacing = 16f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = true;

        var rowElement = buttonRow.AddComponent<LayoutElement>();
        rowElement.minHeight = 48f;
        rowElement.preferredHeight = 50f;

        cancelButton = CreateDialogButton("CancelButton", buttonRow.transform, "Cancel", new Color(0.24f, 0.24f, 0.28f, 1f));
        confirmButton = CreateDialogButton("ConfirmButton", buttonRow.transform, "Confirm", new Color(0.62f, 0.20f, 0.18f, 1f));

        confirmDialogRoot = backdropGo;
        confirmDialogRoot.SetActive(false);
    }

    private static TMP_Text CreateDialogText(string name, Transform parent, float fontSize, FontStyles style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateDialogButton(string name, Transform parent, string label, Color bgColor)
    {
        var btnGo = new GameObject(name, typeof(RectTransform));
        btnGo.transform.SetParent(parent, false);

        var img = btnGo.AddComponent<Image>();
        img.color = bgColor;

        var btn = btnGo.AddComponent<Button>();
        btn.targetGraphic = img;

        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(btnGo.transform, false);
        var textRect = textGo.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        var tmp = textGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        return btn;
    }

    private static void SelectButton(GameObject buttonObj)
    {
        if (buttonObj != null && UnityEngine.EventSystems.EventSystem.current != null)
        {
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(buttonObj);
        }
    }

    private static void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError($"[{nameof(PauseMenuManager)}] No scene name configured for this button.", null);
            return;
        }

        // Runtime-only check: LoadScene fails for scenes missing from the build list.
        if (!Application.isEditor && !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"[{nameof(PauseMenuManager)}] Scene '{sceneName}' is not in the build settings.",
                null);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
