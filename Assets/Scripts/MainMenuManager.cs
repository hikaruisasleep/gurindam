using Gurindam.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Drives the title screen buttons (mainmenu, save-selection, settings).
///
/// Public methods such as <see cref="doButtonPlay"/> and <see cref="doButtonQuit"/>
/// are UnityEvent entry points: select the GameObject holding this component in
/// the Button's OnClick() list and pick the method from the dropdown.
///
/// Scene names are kept in constants so they can be reused for wiring buttons
/// in the Inspector (Runtime Only, Void) without hardcoding strings per button.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    // Must match the assets in Assets/Scenes and the entries in
    // ProjectSettings/EditorBuildSettings.asset.
    public const string SaveSelectionSceneName = "save-selection";
    public const string SettingsSceneName = "Settings";
    public const string AboutSceneName = "About";
    public const string MainMenuSceneName = "mainmenu";
    public const string GameplaySceneName = "Arena";

    [Header("Scene Flow")]
    [Tooltip("Gameplay scene loaded by the Play button.")]
    [SerializeField] private string gameplaySceneName = GameplaySceneName;

    [Tooltip("Save-slot screen loaded by the New/Continue button. Leave empty to skip it.")]
    [SerializeField] private string saveSelectionSceneName = SaveSelectionSceneName;

    [Tooltip("Settings screen loaded by the Settings button. Leave empty to skip it.")]
    [SerializeField] private string settingsSceneName = SettingsSceneName;

    [Tooltip("About screen loaded by the About button. Leave empty to skip it.")]
    [SerializeField] private string aboutSceneName = AboutSceneName;

    [Tooltip("Title screen returned to by the Back button. Leave empty to just close the settings/save screen.")]
    [SerializeField] private string mainMenuSceneName = MainMenuSceneName;

    [Header("Save System")]
    [Tooltip("Default save profile ID used by doButtonContinue when no slot is active.")]
    [SerializeField] private string defaultProfileId = "slot1";

    /// <summary>Play button: opens the save-slot screen, or gameplay directly if none is set.</summary>
    public void doButtonPlay()
    {
        if (!string.IsNullOrWhiteSpace(saveSelectionSceneName))
        {
            LoadScene(saveSelectionSceneName);
            return;
        }

        doButtonContinue();
    }

    /// <summary>Save-slot button: ensures an active save profile and loads gameplay.</summary>
    public void doButtonContinue()
    {
        if (SaveManager.Instance != null && !SaveManager.Instance.HasActiveProfile)
        {
            LoadOrCreateProfile(defaultProfileId);
        }

        LoadScene(gameplaySceneName);
    }

    /// <summary>Save-slot button: loads an existing profile or creates it, then loads gameplay.</summary>
    public void doButtonSelectSlot(string profileId)
    {
        string resolvedId = string.IsNullOrWhiteSpace(profileId) ? defaultProfileId : profileId.Trim();
        LoadOrCreateProfile(resolvedId);
        LoadScene(gameplaySceneName);
    }

    /// <summary>New-save button: creates a profile (or loads it if it already exists), then loads gameplay.</summary>
    public void doButtonNewSave(string profileId)
    {
        SaveManager saveManager = SaveManager.Instance;
        if (saveManager != null)
        {
            string resolvedId = string.IsNullOrWhiteSpace(profileId)
                ? FindNextAvailableSlotId()
                : profileId.Trim();

            if (saveManager.CreateProfile(resolvedId, resolvedId, gameplaySceneName) == null)
            {
                LoadOrCreateProfile(resolvedId);
            }
        }

        LoadScene(gameplaySceneName);
    }

    /// <summary>Settings button.</summary>
    public void doButtonSettings()
    {
        LoadScene(settingsSceneName);
    }

    /// <summary>About button.</summary>
    public void doButtonAbout()
    {
        LoadScene(aboutSceneName);
    }

    /// <summary>Back button: returns to the title screen.</summary>
    public void doButtonBack()
    {
        if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            LoadScene(mainMenuSceneName);
            return;
        }

        doButtonQuit();
    }

    /// <summary>Quit button. Also stops Play Mode in the Editor.</summary>
    public void doButtonQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LoadOrCreateProfile(string profileId)
    {
        SaveManager saveManager = SaveManager.Instance;
        if (saveManager == null || string.IsNullOrWhiteSpace(profileId))
        {
            return;
        }

        if (saveManager.LoadProfile(profileId))
        {
            return;
        }

        if (saveManager.CreateProfile(profileId, profileId, gameplaySceneName) == null)
        {
            Debug.LogWarning($"[{nameof(MainMenuManager)}] Could not load or create save profile '{profileId}'.", this);
        }
    }

    private string FindNextAvailableSlotId()
    {
        for (int i = 1; i <= 99; i++)
        {
            string candidate = $"slot{i}";
            if (!SaveProfileStorage.Exists(candidate))
            {
                return candidate;
            }
        }

        return defaultProfileId;
    }

    private static void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError($"[{nameof(MainMenuManager)}] Button pressed but its target scene name is empty.", null);
            return;
        }

        // Runtime-only check: LoadScene fails at runtime for scenes missing from the build list.
        if (!Application.isEditor && !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"[{nameof(MainMenuManager)}] Scene '{sceneName}' is not in the build settings. " +
                "Add it via File > Build Profiles / Build Settings.",
                null);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
