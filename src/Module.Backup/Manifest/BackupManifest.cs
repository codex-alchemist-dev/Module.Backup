namespace Cdax.Backup.Manifest;

/// <summary>
/// A manifest of every file in a bundle, sorted by path (ordinal). The digest is SHA-256. The file layout is defined
/// by <see cref="ManifestCodec"/>.
/// </summary>
public sealed record BackupManifest(IReadOnlyList<BackupManifestEntry> Entries)
{
    /// <summary>Version of the text layout written by <see cref="ManifestCodec"/>.</summary>
    public const int FormatVersion = 1;

    /// <summary>Digest name written in the manifest header.</summary>
    public const string HashAlgorithm = "SHA-256";
}
