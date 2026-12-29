using System;
using System.IO;
using UnityEngine;

namespace BDSE.Save
{
    /// <summary>
    /// Atomic versioned JSON save/load with backup rotation and corruption fallback.
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        private const string SaveFileName = "bdse_save.json";
        private const string BackupFileName = "bdse_save.json.bak";
        private const string TempFileName = "bdse_save.json.tmp";

        private string _overrideDirectory;

        public string SaveDirectory => string.IsNullOrEmpty(_overrideDirectory)
            ? Application.persistentDataPath
            : _overrideDirectory;

        public string PrimaryPath => Path.Combine(SaveDirectory, SaveFileName);
        public string BackupPath => Path.Combine(SaveDirectory, BackupFileName);
        private string TempPath => Path.Combine(SaveDirectory, TempFileName);

        public void SetDirectoryForTests(string directory)
        {
            _overrideDirectory = directory;
        }

        public bool Save(SaveData data)
        {
            if (data == null)
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(SaveDirectory);
                data.version = SaveData.CurrentVersion;
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempPath, json);

                if (File.Exists(PrimaryPath))
                {
                    if (File.Exists(BackupPath))
                    {
                        File.Delete(BackupPath);
                    }

                    File.Move(PrimaryPath, BackupPath);
                }

                File.Move(TempPath, PrimaryPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SaveService.Save failed: {ex.Message}");
                TryDelete(TempPath);
                return false;
            }
        }

        public SaveData Load()
        {
            if (TryReadFile(PrimaryPath, out SaveData primary))
            {
                return MigrateIfNeeded(primary);
            }

            if (TryReadFile(BackupPath, out SaveData backup))
            {
                Debug.LogWarning("SaveService: primary save unreadable; restored from backup.");
                return MigrateIfNeeded(backup);
            }

            return SaveData.CreateDefault();
        }

        public void DeleteAllSaves()
        {
            TryDelete(PrimaryPath);
            TryDelete(BackupPath);
            TryDelete(TempPath);
        }

        private static bool TryReadFile(string path, out SaveData data)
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

                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.version < 1)
                {
                    return false;
                }

                if (parsed.ownedBuses == null) parsed.ownedBuses = new[] { "C2" };
                if (parsed.unlockedRoutes == null) parsed.unlockedRoutes = new string[0];
                if (parsed.installedPacks == null) parsed.installedPacks = new[] { "p1" };

                data = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static SaveData MigrateIfNeeded(SaveData data)
        {
            if (data.version < 2)
            {
                // v1 -> v2: introduce active bus selection, fuel, and condition defaults.
                data.activeBusId = (data.ownedBuses != null && data.ownedBuses.Length > 0 && !string.IsNullOrEmpty(data.ownedBuses[0]))
                    ? data.ownedBuses[0]
                    : "C2";
                data.activeBusFuel = 1.0f;
                data.activeBusCondition = 1.0f;
                data.version = 2;
            }

            if (string.IsNullOrWhiteSpace(data.activeBusId))
            {
                data.activeBusId = "C2";
            }

            data.activeBusFuel = Mathf.Clamp01(data.activeBusFuel);
            data.activeBusCondition = Mathf.Clamp01(data.activeBusCondition);

            if (data.version < 3)
            {
                data.tutorialCompleted = false;
                data.busPaintHex = "#2B6CB0";
                data.engineUpgradeTier = 0;
                data.version = 3;
            }

            if (string.IsNullOrWhiteSpace(data.busPaintHex))
            {
                data.busPaintHex = "#2B6CB0";
            }

            data.engineUpgradeTier = Mathf.Clamp(data.engineUpgradeTier, 0, 3);

            if (data.version < SaveData.CurrentVersion)
            {
                data.version = SaveData.CurrentVersion;
            }

            return data;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore cleanup failure for temp/backup files.
            }
        }
    }
}
