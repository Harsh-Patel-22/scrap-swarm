using System;
using System.IO;
using UnityEngine;

namespace ScrapSwarm.Save
{
    /// <summary>
    /// Reads and writes SaveData as JSON in one folder (Application.persistentDataPath in the game, a temp
    /// folder in tests). Plain C#, so the file handling is unit tested.
    ///
    /// Safety rules (spec 4.10):
    /// - Save writes the whole file to save.tmp first, then swaps it in for save.json. A crash mid-write
    ///   leaves a half-written save.tmp, never a half-written save.json.
    /// - Load never throws. A missing or unreadable file means defaults (and a warning when it was corrupt).
    ///   If save.json is bad but a complete save.tmp exists (a crash between writing and swapping), that is used.
    /// - Every load passes through Migrate, so older formats are upgraded in one place.
    /// </summary>
    public sealed class SaveSystem
    {
        public const string FileName = "save.json";
        public const string TempFileName = "save.tmp";

        public SaveSystem(string directory)
        {
            FilePath = Path.Combine(directory, FileName);
            TempPath = Path.Combine(directory, TempFileName);
        }

        public string FilePath { get; }
        public string TempPath { get; }

        public SaveData Load()
        {
            if (TryRead(FilePath, out SaveData data))
            {
                return data;
            }

            if (TryRead(TempPath, out data))
            {
                Debug.LogWarning("[Save] " + FileName + " was missing or unreadable; recovered the last complete save from " + TempFileName + ".");
                return data;
            }

            if (File.Exists(FilePath))
            {
                Debug.LogWarning("[Save] " + FilePath + " is corrupt. Starting with a fresh save.");
            }

            return new SaveData();
        }

        /// <summary>Writes the save safely. Returns false (and logs) if the disk write failed; the game carries on.</summary>
        public bool Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
                SwapTempIntoPlace();
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Save] Could not write the save: " + exception.Message);
                return false;
            }
        }

        public void Delete()
        {
            File.Delete(FilePath); // File.Delete doesn't throw when the file is missing
            File.Delete(TempPath);
        }

        /// <summary>
        /// Upgrades older save data to the current format, one version step at a time.
        /// Called on every load; a save that's already current passes through unchanged.
        /// </summary>
        public static SaveData Migrate(SaveData data)
        {
            if (data.version > SaveData.CurrentVersion)
            {
                // Written by a newer build (say, after a downgrade). Keep what we understand rather than wiping it.
                Debug.LogWarning("[Save] Save version " + data.version + " is newer than this build (" + SaveData.CurrentVersion + ").");
            }

            if (data.version < 1)
            {
                // 0 → 1: version 0 files predate the version field and the settings/stats blocks.
                // Missing blocks are filled with defaults below; nothing else changed.
                data.version = 1;
            }

            // Future steps go here: if (data.version < 2) { ...; data.version = 2; }

            Sanitize(data);
            return data;
        }

        // A hand-edited or damaged file can still parse; make sure the game never sees nulls or negative values.
        private static void Sanitize(SaveData data)
        {
            data.shopLevels ??= new System.Collections.Generic.List<ShopLevel>();
            data.settings ??= new SettingsData();
            data.stats ??= new StatsData();

            data.coins = Mathf.Max(0, data.coins);
            data.shopLevels.RemoveAll(entry => entry == null || string.IsNullOrEmpty(entry.id));
            foreach (ShopLevel entry in data.shopLevels)
            {
                entry.level = Mathf.Max(0, entry.level);
            }

            data.settings.musicVolume = Mathf.Clamp01(data.settings.musicVolume);
            data.settings.sfxVolume = Mathf.Clamp01(data.settings.sfxVolume);
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                // Start from defaults with version 0, then overwrite with what the file has: a file without a
                // "version" field reads as version 0, and fields the file lacks keep their default values.
                var parsed = new SaveData { version = 0 };
                JsonUtility.FromJsonOverwrite(json, parsed);
                data = Migrate(parsed);
                return true;
            }
            catch (Exception)
            {
                return false; // not valid JSON: treated as corrupt by the caller
            }
        }

        private void SwapTempIntoPlace()
        {
            if (!File.Exists(FilePath))
            {
                File.Move(TempPath, FilePath);
                return;
            }

            try
            {
                // Replaces the old file in one step where the file system supports it.
                File.Replace(TempPath, FilePath, null);
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException || exception is IOException)
            {
                // Some platforms' file systems can't Replace (the Web build's in-browser file system may report it as
                // an IOException rather than PlatformNotSupported). Delete then move: if a crash lands in between,
                // save.json is gone but save.tmp is complete, and Load falls back to it.
                File.Delete(FilePath);
                File.Move(TempPath, FilePath);
            }
        }
    }
}
