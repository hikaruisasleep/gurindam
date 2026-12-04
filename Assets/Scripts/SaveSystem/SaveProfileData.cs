using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Serializable data container for a single player save profile.
    /// </summary>
    [Serializable]
    public class SaveProfileData
    {
        public int schemaVersion = 1;
        public string profileId = string.Empty;
        public string profileName = "Scholar";
        public string lastPlayedUtc = string.Empty;
        public float playTimeSeconds = 0f;

        [Header("Progression")]
        public string currentSceneName = "Arena";
        public int heritagePoints = 0;
        public List<string> unlockedAbilities = new List<string>();
        public List<string> collectedGurindamFragments = new List<string>();

        public DateTime GetLastPlayedUtc()
        {
            if (DateTime.TryParse(lastPlayedUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                return parsed;
            }
            return DateTime.MinValue;
        }

        public void TouchLastPlayed()
        {
            lastPlayedUtc = DateTime.UtcNow.ToString("O");
        }
    }
}
