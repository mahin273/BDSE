using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BDSE.Content
{
    /// <summary>
    /// Validates offline content packs (manifest, free space, game version, streaming SHA-256 checksum).
    /// Streams files in 64 KB chunks so packs up to 2 GB stay memory-safe on 6 GB phones.
    /// </summary>
    public static class ContentPackValidator
    {
        private const int BufferSizeBytes = 65536;

        public static ContentPackStatus ValidatePack(
            ContentPackManifest manifest,
            string archivePath,
            string currentGameVersion,
            long availableFreeBytes,
            out string computedSha256Hex)
        {
            computedSha256Hex = null;

            if (manifest == null ||
                string.IsNullOrWhiteSpace(manifest.packId) ||
                string.IsNullOrWhiteSpace(manifest.sha256Hex) ||
                manifest.sizeBytes <= 0)
            {
                return ContentPackStatus.InvalidManifest;
            }

            if (!IsVersionCompatible(manifest.minGameVersion, currentGameVersion))
            {
                return ContentPackStatus.VersionMismatch;
            }

            // Require archive size * 2 headroom for unpack + move safety.
            long requiredBytes = manifest.sizeBytes * 2L;
            if (availableFreeBytes < requiredBytes)
            {
                return ContentPackStatus.InsufficientSpace;
            }

            if (string.IsNullOrWhiteSpace(archivePath) || !File.Exists(archivePath))
            {
                return ContentPackStatus.MissingFile;
            }

            try
            {
                computedSha256Hex = ComputeSha256Hex(archivePath);
            }
            catch
            {
                return ContentPackStatus.IoError;
            }

            return string.Equals(computedSha256Hex, manifest.sha256Hex.Trim(), StringComparison.OrdinalIgnoreCase)
                ? ContentPackStatus.Valid
                : ContentPackStatus.ChecksumMismatch;
        }

        public static string ComputeSha256Hex(string filePath)
        {
            using FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSizeBytes);
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(stream);
            StringBuilder sb = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
            {
                sb.Append(hash[i].ToString("x2"));
            }

            return sb.ToString();
        }

        public static bool IsVersionCompatible(string minVersion, string currentVersion)
        {
            if (string.IsNullOrWhiteSpace(minVersion))
            {
                return true;
            }

            if (!Version.TryParse(minVersion, out Version minVer) ||
                !Version.TryParse(currentVersion, out Version curVer))
            {
                return false;
            }

            return curVer >= minVer;
        }
    }
}
