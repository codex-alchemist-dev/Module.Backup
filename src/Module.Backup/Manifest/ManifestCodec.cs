using System.Text.Json;

namespace Cdax.Backup.Manifest;

/// <summary>
/// JSON layout of a manifest file (UTF-8), written and read through the source-generated <see cref="ManifestJsonContext"/>.
/// Shape, with the default format name:
/// <code>
/// {"format":"backup-manifest","version":1,"hashAlgorithm":"SHA-256",
///  "entries":[{"path":"a.txt","length":3,"sha256":"&lt;64 lower-case hex&gt;"}]}
/// </code>
/// Entries must be unique and sorted by path (ordinal), so one manifest has one byte sequence. A consumer that
/// already wrote bundles under another format name passes that name to <see cref="Serialize"/> and
/// <see cref="TryParse"/> so the old files still read.
/// </summary>
public static class ManifestCodec
{
    /// <summary>Default value of the "format" member when a caller does not supply one.</summary>
    public const string DefaultFormatName = "backup-manifest";

    /// <summary>Writes a manifest as UTF-8 JSON.</summary>
    /// <param name="manifest">The manifest. Entries must be unique and sorted by path.</param>
    /// <param name="formatName">Value of the "format" member. Defaults to <see cref="DefaultFormatName"/>.</param>
    /// <returns>The serialised manifest bytes.</returns>
    /// <exception cref="ArgumentException">An entry has a bad path, length or hash, or entries are unsorted or duplicated.</exception>
    public static byte[] Serialize(BackupManifest manifest, string formatName = DefaultFormatName)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentException.ThrowIfNullOrEmpty(formatName);

        var entries = new List<ManifestEntryDto>(manifest.Entries.Count);
        string? previous = null;
        foreach (var entry in manifest.Entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var path = BundlePath.Normalize(entry.Path);
            if (previous is not null && string.CompareOrdinal(previous, path) >= 0)
            {
                throw new ArgumentException($"Manifest entries must be unique and sorted by path; '{path}' is out of order.", nameof(manifest));
            }

            var problem = CheckEntry(path, entry.Length, entry.Sha256);
            if (problem is not null)
            {
                throw new ArgumentException(problem, nameof(manifest));
            }

            previous = path;
            entries.Add(new ManifestEntryDto { Path = path, Length = entry.Length, Sha256 = entry.Sha256 });
        }

        var document = new ManifestDocumentDto
        {
            Format = formatName,
            Version = BackupManifest.FormatVersion,
            HashAlgorithm = BackupManifest.HashAlgorithm,
            Entries = entries,
        };
        return JsonSerializer.SerializeToUtf8Bytes(document, ManifestJsonContext.Default.ManifestDocumentDto);
    }

    /// <summary>Parses manifest bytes. Returns a manifest, or a parse error describing the first problem found.</summary>
    public static ManifestParseResult TryParse(ReadOnlySpan<byte> bytes, string formatName = DefaultFormatName)
    {
        ArgumentException.ThrowIfNullOrEmpty(formatName);

        ManifestDocumentDto? document;
        try
        {
            document = JsonSerializer.Deserialize(bytes, ManifestJsonContext.Default.ManifestDocumentDto);
        }
        catch (JsonException ex)
        {
            return ManifestParseResult.Fail($"Manifest is not valid manifest JSON: {ex.Message}");
        }

        if (document is null)
        {
            return ManifestParseResult.Fail("Manifest is empty.");
        }

        if (document.Format != formatName)
        {
            return ManifestParseResult.Fail($"Not a backup manifest of format '{formatName}' (found '{document.Format}').");
        }

        if (document.Version != BackupManifest.FormatVersion)
        {
            return ManifestParseResult.Fail($"Unsupported manifest version {document.Version}; this build reads version {BackupManifest.FormatVersion}.");
        }

        if (document.HashAlgorithm != BackupManifest.HashAlgorithm)
        {
            return ManifestParseResult.Fail($"Unsupported hash algorithm '{document.HashAlgorithm}'; expected {BackupManifest.HashAlgorithm}.");
        }

        if (document.Entries is null)
        {
            return ManifestParseResult.Fail("Manifest has no entries list.");
        }

        var entries = new List<BackupManifestEntry>(document.Entries.Count);
        string? previous = null;
        for (var i = 0; i < document.Entries.Count; i++)
        {
            var dto = document.Entries[i];
            if (dto is null || dto.Path is null || dto.Sha256 is null)
            {
                return ManifestParseResult.Fail($"Entry {i + 1} is missing its path or sha256.");
            }

            string path;
            try
            {
                path = BundlePath.Normalize(dto.Path);
            }
            catch (ArgumentException ex)
            {
                return ManifestParseResult.Fail($"Entry {i + 1}: {ex.Message}");
            }

            if (path != dto.Path)
            {
                return ManifestParseResult.Fail($"Entry {i + 1} path is not in normalised form.");
            }

            var problem = CheckEntry(path, dto.Length, dto.Sha256);
            if (problem is not null)
            {
                return ManifestParseResult.Fail($"Entry {i + 1}: {problem}");
            }

            if (previous is not null && string.CompareOrdinal(previous, path) >= 0)
            {
                return ManifestParseResult.Fail($"Entry {i + 1} is out of order or duplicates a path.");
            }

            previous = path;
            entries.Add(new BackupManifestEntry(path, dto.Length, dto.Sha256));
        }

        return ManifestParseResult.Ok(new BackupManifest(entries));
    }

    /// <summary>Returns a description of the first problem with one entry, or null when the entry is well formed.</summary>
    private static string? CheckEntry(string path, long length, string sha256)
    {
        if (length < 0)
        {
            return $"'{path}' has a negative length.";
        }

        if (sha256.Length != 64 || !sha256.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'))
        {
            return $"'{path}' has a hash that is not 64 lower-case hex digits.";
        }

        return null;
    }
}

/// <summary>Outcome of <see cref="ManifestCodec.TryParse"/>: a manifest, or an error message.</summary>
public sealed record ManifestParseResult(BackupManifest? Manifest, string? Error)
{
    /// <summary>Creates a successful parse result.</summary>
    public static ManifestParseResult Ok(BackupManifest manifest) => new(manifest, null);

    /// <summary>Creates a failed parse result.</summary>
    public static ManifestParseResult Fail(string error) => new(null, error);
}
