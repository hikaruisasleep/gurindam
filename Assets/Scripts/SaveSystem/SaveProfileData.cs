using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Tracks how many times a player has accepted boons from a given Puteri route.
    /// </summary>
    [Serializable]
    public class PrincessRouteProgress
    {
        public string princessKey = string.Empty;
        public int selectionsCount = 0;
    }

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
        public int runsCleared = 0;
        public int totalDeaths = 0;
        public List<string> unlockedAbilities = new List<string>();
        public List<string> collectedGurindamFragments = new List<string>();

        [Header("Dialogue & Boon Routes")]
        public List<string> seenDialogueSequenceIds = new List<string>();
        public List<PrincessRouteProgress> princessRoutes = new List<PrincessRouteProgress>();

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

        public bool HasSeenDialogue(string sequenceId)
        {
            if (string.IsNullOrEmpty(sequenceId) || seenDialogueSequenceIds == null)
            {
                return false;
            }

            return seenDialogueSequenceIds.Contains(sequenceId);
        }

        public bool MarkDialogueSeen(string sequenceId)
        {
            if (string.IsNullOrEmpty(sequenceId))
            {
                return false;
            }

            seenDialogueSequenceIds ??= new List<string>();
            if (seenDialogueSequenceIds.Contains(sequenceId))
            {
                return false;
            }

            seenDialogueSequenceIds.Add(sequenceId);
            return true;
        }

        public int GetPrincessRouteCount(string princessKey)
        {
            if (string.IsNullOrEmpty(princessKey) || princessRoutes == null)
            {
                return 0;
            }

            for (int i = 0; i < princessRoutes.Count; i++)
            {
                PrincessRouteProgress entry = princessRoutes[i];
                if (entry != null && entry.princessKey == princessKey)
                {
                    return entry.selectionsCount;
                }
            }

            return 0;
        }

        public int IncrementPrincessRoute(string princessKey)
        {
            if (string.IsNullOrEmpty(princessKey))
            {
                return 0;
            }

            princessRoutes ??= new List<PrincessRouteProgress>();
            for (int i = 0; i < princessRoutes.Count; i++)
            {
                PrincessRouteProgress entry = princessRoutes[i];
                if (entry != null && entry.princessKey == princessKey)
                {
                    entry.selectionsCount++;
                    return entry.selectionsCount;
                }
            }

            var created = new PrincessRouteProgress
            {
                princessKey = princessKey,
                selectionsCount = 1
            };
            princessRoutes.Add(created);
            return created.selectionsCount;
        }

        /// <summary>
        /// Increments runsCleared with saturation at int.MaxValue and returns the updated value.
        /// </summary>
        public int RecordRunClear()
        {
            if (runsCleared < 0)
            {
                runsCleared = 0;
            }

            if (runsCleared < int.MaxValue)
            {
                runsCleared++;
            }

            return runsCleared;
        }

        /// <summary>
        /// Increments totalDeaths with saturation at int.MaxValue and returns the updated value.
        /// </summary>
        public int RecordDeath()
        {
            if (totalDeaths < 0)
            {
                totalDeaths = 0;
            }

            if (totalDeaths < int.MaxValue)
            {
                totalDeaths++;
            }

            return totalDeaths;
        }
    }
}
