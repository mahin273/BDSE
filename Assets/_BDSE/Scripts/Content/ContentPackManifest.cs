using System;

namespace BDSE.Content
{
    /// <summary>
    /// Metadata manifest shipped with each offline BDSE region content pack.
    /// </summary>
    [Serializable]
    public sealed class ContentPackManifest
    {
        public string packId;
        public string displayName;
        public int version;
        public string minGameVersion;
        public long sizeBytes;
        public string sha256Hex;
    }
}
