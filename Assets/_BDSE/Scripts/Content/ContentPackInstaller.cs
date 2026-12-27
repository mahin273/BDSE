using System;
using System.IO;
using UnityEngine;

namespace BDSE.Content
{
    /// <summary>
    /// Installs, verifies, updates, and deletes offline region content packs atomically.
    /// Flow per docs/BDSE.md: validate -> stage to .tmp -> rotate old to .bak -> move into place -> clean up.
    /// On any failure, removes temporary files and keeps the existing installed pack intact.
    /// </summary>
    public sealed class ContentPackInstaller
    {
        private const string ManifestFileName = "manifest.json";
        private const string PayloadFileName = "pack.bin";
        private const string TempSuffix = ".tmp";
        private const string BackupSuffix = ".bak";

        private readonly string _packsRoot;

        public string PacksRoot => _packsRoot;

        public ContentPackInstaller(string packsRoot)
        {
            if (string.IsNullOrWhiteSpace(packsRoot))
            {
                throw new ArgumentException("Packs root path must not be empty.", nameof(packsRoot));
            }

            _packsRoot = packsRoot;
        }

        public string GetPackDirectory(string packId)
        {
            return Path.Combine(_packsRoot, packId);
        }

        public bool IsPackInstalled(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId))
            {
                return false;
            }

            string dir = GetPackDirectory(packId);
            return File.Exists(Path.Combine(dir, ManifestFileName)) &&
                   File.Exists(Path.Combine(dir, PayloadFileName));
        }

        public bool TryGetInstalledManifest(string packId, out ContentPackManifest manifest)
        {
            manifest = null;
            if (!IsPackInstalled(packId))
            {
                return false;
            }

            try
            {
                string json = File.ReadAllText(Path.Combine(GetPackDirectory(packId), ManifestFileName));
                manifest = JsonUtility.FromJson<ContentPackManifest>(json);
                return manifest != null && !string.IsNullOrWhiteSpace(manifest.packId);
            }
            catch
            {
                return false;
            }
        }

        public ContentPackStatus InstallOrUpdate(
            ContentPackManifest manifest,
            string sourceArchivePath,
            string currentGameVersion,
            long availableFreeBytes)
        {
            ContentPackStatus status = ContentPackValidator.ValidatePack(
                manifest,
                sourceArchivePath,
                currentGameVersion,
                availableFreeBytes,
                out _);

            if (status != ContentPackStatus.Valid)
            {
                return status;
            }

            string finalDir = GetPackDirectory(manifest.packId);
            string tempDir = finalDir + TempSuffix;
            string backupDir = finalDir + BackupSuffix;

            try
            {
                Directory.CreateDirectory(_packsRoot);
                TryDeleteDirectory(tempDir);
                Directory.CreateDirectory(tempDir);

                File.Copy(sourceArchivePath, Path.Combine(tempDir, PayloadFileName), true);
                File.WriteAllText(Path.Combine(tempDir, ManifestFileName), JsonUtility.ToJson(manifest, true));

                // Atomic swap with rollback backup
                TryDeleteDirectory(backupDir);
                bool hadExisting = Directory.Exists(finalDir);
                if (hadExisting)
                {
                    Directory.Move(finalDir, backupDir);
                }

                try
                {
                    Directory.Move(tempDir, finalDir);
                }
                catch
                {
                    if (hadExisting && Directory.Exists(backupDir) && !Directory.Exists(finalDir))
                    {
                        Directory.Move(backupDir, finalDir);
                    }

                    throw;
                }

                TryDeleteDirectory(backupDir);
                return ContentPackStatus.Valid;
            }
            catch
            {
                TryDeleteDirectory(tempDir);
                return ContentPackStatus.IoError;
            }
        }

        public bool DeletePack(string packId)
        {
            if (string.IsNullOrWhiteSpace(packId))
            {
                return false;
            }

            string dir = GetPackDirectory(packId);
            if (!Directory.Exists(dir))
            {
                return false;
            }

            return TryDeleteDirectory(dir);
        }

        private static bool TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
