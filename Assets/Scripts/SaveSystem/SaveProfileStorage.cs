using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Handles atomic JSON persistence for save profiles under Application.persistentDataPath.
    /// </summary>
    public static class SaveProfileStorage
    {
        private const string SavesFolderName = "Saves";
        private const string FileExtension = ".json";
        private const string TempExtension = ".tmp";
        private const string BackupExtension = ".bak";

        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, SavesFolderName);

        public static string GetProfilePath(string profileId)
        {
            string safeId = SanitizeProfileId(profileId);
            return Path.Combine(SavesDirectory, safeId + FileExtension);
        }

        public static bool Exists(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return false;
            return File.Exists(GetProfilePath(profileId));
        }

        public static bool Save(SaveProfileData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.profileId))
            {
                Debug.LogError("[SaveProfileStorage] Cannot save null profile or empty profileId.");
                return false;
            }

            try
            {
                Directory.CreateDirectory(SavesDirectory);

                data.TouchLastPlayed();
                string json = JsonUtility.ToJson(data, true);
                string targetPath = GetProfilePath(data.profileId);
                string tempPath = targetPath + TempExtension;
                string backupPath = targetPath + BackupExtension;

                File.WriteAllText(tempPath, json);

                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, backupPath);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveProfileStorage] Failed to save profile '{data.profileId}': {ex.Message}");
                return false;
            }
        }

        public static bool TryLoad(string profileId, out SaveProfileData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(profileId)) return false;

            string targetPath = GetProfilePath(profileId);
            if (!File.Exists(targetPath)) return false;

            try
            {
                string json = File.ReadAllText(targetPath);
                data = JsonUtility.FromJson<SaveProfileData>(json);
                if (data == null) return false;

                data.unlockedAbilities ??= new List<string>();
                data.collectedGurindamFragments ??= new List<string>();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveProfileStorage] Failed to load profile '{profileId}': {ex.Message}");
                return false;
            }
        }

        public static bool Delete(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return false;

            string targetPath = GetProfilePath(profileId);
            string backupPath = targetPath + BackupExtension;

            try
            {
                bool deleted = false;
                if (File.Exists(targetPath))
                {
                    File.Delete(targetPath);
                    deleted = true;
                }
                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }
                return deleted;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveProfileStorage] Failed to delete profile '{profileId}': {ex.Message}");
                return false;
            }
        }

        public static List<SaveProfileData> ListAllProfiles()
        {
            var profiles = new List<SaveProfileData>();
            if (!Directory.Exists(SavesDirectory)) return profiles;

            foreach (string filePath in Directory.GetFiles(SavesDirectory, "*" + FileExtension))
            {
                string profileId = Path.GetFileNameWithoutExtension(filePath);
                if (TryLoad(profileId, out SaveProfileData data))
                {
                    profiles.Add(data);
                }
            }

            profiles.Sort((a, b) => b.GetLastPlayedUtc().CompareTo(a.GetLastPlayedUtc()));
            return profiles;
        }

        private static string SanitizeProfileId(string profileId)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string sanitized = profileId.Trim();
            foreach (char c in invalid)
            {
                sanitized = sanitized.Replace(c, '_');
            }
            return sanitized;
        }
    }
}
