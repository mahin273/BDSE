namespace BDSE.Content
{
    /// <summary>
    /// Result code for offline content pack verification before unpacking.
    /// </summary>
    public enum ContentPackStatus
    {
        Valid = 0,
        MissingFile = 1,
        InvalidManifest = 2,
        InsufficientSpace = 3,
        VersionMismatch = 4,
        ChecksumMismatch = 5,
        IoError = 6
    }
}
