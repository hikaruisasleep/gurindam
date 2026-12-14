using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gurindam.SaveSystem
{
    /// <summary>
    /// Inspection outcome for a save slot's primary and backup files.
    /// </summary>
    public enum SaveSlotStatus
    {
        Empty,
        Valid,
        RestoredFromBackup,
        Corrupt
    }

    /// <summary>
    /// Handles atomic JSON persistence for save profiles under Application.persistentDataPath.
    /// </summary>
    public static class SaveProfileStorage
    {
        private const string SavesFolderName = "Saves";
        private const string FileExtension = ".json";
        private const string TempExtension = ".tmp";
        private const string BackupExtension = ".bak";

        private const int CurrentSchemaVersion = 1;

        private static readonly HashSet<string> WindowsReservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        public static string SavesDirectoryOverride { get; set; }

        public static string SavesDirectory => !string.IsNullOrEmpty(SavesDirectoryOverride)
            ? SavesDirectoryOverride
            : Path.Combine(Application.persistentDataPath, SavesFolderName);

        public static string GetProfilePath(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId))
            {
                throw new ArgumentException("Profile ID cannot be null or whitespace.", nameof(profileId));
            }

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

            string tempPath = null;
            try
            {
                Directory.CreateDirectory(SavesDirectory);

                data.TouchLastPlayed();
                string json = JsonUtility.ToJson(data, true);
                string targetPath = GetProfilePath(data.profileId);
                tempPath = targetPath + TempExtension;
                string backupPath = targetPath + BackupExtension;

                using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                using (var writer = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                {
                    writer.Write(json);
                    writer.Flush();
                    fs.Flush(true);
                }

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
                if (!string.IsNullOrEmpty(tempPath) && File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { /* ignore cleanup failure */ }
                }
                return false;
            }
        }

        public static bool TryLoad(string profileId, out SaveProfileData data)
        {
            if (!TryInspectSlot(profileId, out SaveSlotStatus status, out data))
            {
                return false;
            }

            if (status == SaveSlotStatus.RestoredFromBackup)
            {
                Debug.LogWarning($"[SaveProfileStorage] Primary save for '{profileId}' was missing or corrupt; restored from backup.");
            }

            return true;
        }

        /// <summary>
        /// Inspects a save slot's primary (.json) and backup (.bak) files without bypassing schema validation.
        /// </summary>
        public static bool TryInspectSlot(string profileId, out SaveSlotStatus status, out SaveProfileData data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(profileId))
            {
                status = SaveSlotStatus.Empty;
                return false;
            }

            string targetPath = GetProfilePath(profileId);
            string backupPath = targetPath + BackupExtension;
            bool primaryExists = File.Exists(targetPath);
            bool backupExists = File.Exists(backupPath);

            if (!primaryExists && !backupExists)
            {
                status = SaveSlotStatus.Empty;
                return false;
            }

            if (primaryExists && TryDeserializeAndValidate(targetPath, profileId, out data))
            {
                status = SaveSlotStatus.Valid;
                return true;
            }

            if (backupExists && TryDeserializeAndValidate(backupPath, profileId, out data))
            {
                status = SaveSlotStatus.RestoredFromBackup;
                return true;
            }

            status = SaveSlotStatus.Corrupt;
            data = null;
            return false;
        }

        private static bool TryDeserializeAndValidate(string filePath, string profileId, out SaveProfileData data)
        {
            data = null;
            if (!File.Exists(filePath)) return false;

            try
            {
                string json = File.ReadAllText(filePath);
                data = JsonUtility.FromJson<SaveProfileData>(json);
                if (data == null || string.IsNullOrWhiteSpace(data.profileId))
                {
                    data = null;
                    return false;
                }

                if (data.schemaVersion != CurrentSchemaVersion)
                {
                    Debug.LogWarning($"[SaveProfileStorage] Unsupported schemaVersion {data.schemaVersion} for profile '{profileId}'.");
                    data = null;
                    return false;
                }

                data.unlockedAbilities ??= new List<string>();
                data.collectedGurindamFragments ??= new List<string>();
                data.seenDialogueSequenceIds ??= new List<string>();
                data.princessRoutes ??= new List<PrincessRouteProgress>();

                if (data.heritagePoints < 0) data.heritagePoints = 0;
                if (data.runsCleared < 0) data.runsCleared = 0;
                if (data.totalDeaths < 0) data.totalDeaths = 0;
                if (float.IsNaN(data.playTimeSeconds) || float.IsInfinity(data.playTimeSeconds) || data.playTimeSeconds < 0f)
                {
                    data.playTimeSeconds = 0f;
                }
                if (string.IsNullOrWhiteSpace(data.currentSceneName))
                {
                    data.currentSceneName = "Arena";
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveProfileStorage] Failed to load profile '{profileId}' from '{filePath}': {ex.Message}");
                data = null;
                return false;
            }
        }

        public static bool Delete(string profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId)) return false;

            string targetPath = GetProfilePath(profileId);
            string backupPath = targetPath + BackupExtension;
            string tempPath = targetPath + TempExtension;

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
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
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
            if (WindowsReservedNames.Contains(sanitized))
            {
                sanitized = "_" + sanitized;
            }
            return sanitized;
        }
    }
}
