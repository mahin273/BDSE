using System.IO;
using BDSE.Content;
using UnityEditor;
using UnityEngine;

namespace BDSE.EditorTools
{
    /// <summary>
    /// Builds versioned ContentPackManifest JSON files with SHA-256 checksums for region packs p1-p10.
    /// Ensures every downloadable pack complies with the BDSE < 2 GB limit and ContentPackValidator.
    /// </summary>
    public static class ContentPackBuilderEditor
    {
        private const long MaxPackBytes = 2L * 1024L * 1024L * 1024L;

        public static bool TryBuildManifest(string packId, string displayName, int version, string minGameVersion, string archivePath, out ContentPackManifest manifest, out string manifestPath)
        {
            manifest = null;
            manifestPath = null;

            if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
            {
                return false;
            }

            long size = new FileInfo(archivePath).Length;
            if (size <= 0 || size > MaxPackBytes)
            {
                return false;
            }

            string sha = ContentPackValidator.ComputeSha256Hex(archivePath);
            manifest = new ContentPackManifest
            {
                packId = packId,
                displayName = displayName,
                version = version,
                minGameVersion = minGameVersion,
                sizeBytes = size,
                sha256Hex = sha
            };

            string dir = Path.GetDirectoryName(archivePath) ?? ".";
            manifestPath = Path.Combine(dir, $"{packId}_manifest.json");
            File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true));
            return true;
        }
    }
}
