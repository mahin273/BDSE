using System;
using System.IO;
using UnityEngine;

namespace BDSE.Save
{
    /// <summary>
    /// Manual JSON save export/import helper per docs/BDSE.md §10.
    /// </summary>
    public static class SaveExportService
    {
        public static bool ExportToFile(SaveData data, string destinationPath)
        {
            if (data == null || string.IsNullOrWhiteSpace(destinationPath))
            {
                return false;
            }

            try
            {
                string dir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(destinationPath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryImportFromFile(string sourcePath, out SaveData imported)
        {
            imported = null;
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(sourcePath);
                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.version < 1)
                {
                    return false;
                }

                imported = parsed;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
