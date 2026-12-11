using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Persistent singleton managing the active save profile and progression state.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private bool autoSaveOnQuit = true;
        [SerializeField] private bool autoSaveOnPause = true;

        public SaveProfileData ActiveProfile { get; private set; }
        public bool HasActiveProfile => ActiveProfile != null;

        public event Action<SaveProfileData> OnProfileLoaded;
        public event Action<SaveProfileData> OnProfileSaved;
        public event Action<string> OnProfileDeleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (HasActiveProfile)
            {
                ActiveProfile.playTimeSeconds += Time.deltaTime;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && autoSaveOnPause && HasActiveProfile)
            {
                SaveActiveProfile();
            }
        }

        private void OnApplicationQuit()
        {
            if (autoSaveOnQuit && HasActiveProfile)
            {
                SaveActiveProfile();
            }
        }

        public SaveProfileData CreateProfile(string profileId, string profileName, string initialSceneName = "Arena")
        {
            if (SaveProfileStorage.Exists(profileId))
            {
                Debug.LogWarning($"[SaveManager] Profile '{profileId}' already exists.");
                return null;
            }

            var profile = new SaveProfileData
            {
                profileId = profileId,
                profileName = string.IsNullOrWhiteSpace(profileName) ? profileId : profileName,
                currentSceneName = initialSceneName
            };
            profile.TouchLastPlayed();

            if (SaveProfileStorage.Save(profile))
            {
                ActiveProfile = profile;
                OnProfileLoaded?.Invoke(ActiveProfile);
                return profile;
            }

            return null;
        }

        public bool LoadProfile(string profileId)
        {
            if (!SaveProfileStorage.TryLoad(profileId, out SaveProfileData loaded))
            {
                return false;
            }

            ActiveProfile = loaded;
            OnProfileLoaded?.Invoke(ActiveProfile);
            return true;
        }

        public bool SaveActiveProfile()
        {
            if (!HasActiveProfile) return false;

            bool saved = SaveProfileStorage.Save(ActiveProfile);
            if (saved)
            {
                OnProfileSaved?.Invoke(ActiveProfile);
            }
            return saved;
        }

        public bool DeleteProfile(string profileId)
        {
            bool deleted = SaveProfileStorage.Delete(profileId);
            if (deleted)
            {
                if (HasActiveProfile && string.Equals(ActiveProfile.profileId, profileId, StringComparison.OrdinalIgnoreCase))
                {
                    ActiveProfile = null;
                }
                OnProfileDeleted?.Invoke(profileId);
            }
            return deleted;
        }

        public IReadOnlyList<SaveProfileData> GetAllProfiles()
        {
            return SaveProfileStorage.ListAllProfiles();
        }

        public void AddHeritagePoints(int amount)
        {
            if (!HasActiveProfile || amount <= 0) return;
            long sum = (long)ActiveProfile.heritagePoints + amount;
            ActiveProfile.heritagePoints = sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        public bool UnlockAbility(string abilityId)
        {
            if (!HasActiveProfile || string.IsNullOrWhiteSpace(abilityId)) return false;
            if (ActiveProfile.unlockedAbilities.Contains(abilityId)) return false;

            ActiveProfile.unlockedAbilities.Add(abilityId);
            return true;
        }

        public bool CollectGurindamFragment(string fragmentId)
        {
            if (!HasActiveProfile || string.IsNullOrWhiteSpace(fragmentId)) return false;
            if (ActiveProfile.collectedGurindamFragments.Contains(fragmentId)) return false;

            ActiveProfile.collectedGurindamFragments.Add(fragmentId);
            return true;
        }

        public void SetCurrentScene(string sceneName)
        {
            if (!HasActiveProfile || string.IsNullOrWhiteSpace(sceneName)) return;
            ActiveProfile.currentSceneName = sceneName;
        }
    }
}
