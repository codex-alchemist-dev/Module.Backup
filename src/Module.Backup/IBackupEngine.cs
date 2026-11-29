namespace Cdax.Backup;

/// <summary>
/// Local base-backup engine. A provider module implements this for one database tool or one platform. The contract
/// does not name a tool.
/// </summary>
public interface IBackupEngine
{
    /// <summary>Stable name, for example <c>pg_basebackup</c>.</summary>
    string Name { get; }

    /// <summary>Takes a base backup into <paramref name="destinationDirectory"/>, which must not exist yet.</summary>
    Task<BackupSet> TakeBaseBackupAsync(string destinationDirectory, CancellationToken ct);
}
