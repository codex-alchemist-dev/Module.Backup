namespace Cdax.Backup;

/// <summary>
/// Offsite store. Implementations send only the bytes the caller hands over; nothing leaves the host unless the
/// operator configured a target.
/// </summary>
public interface IBackupTarget
{
    /// <summary>Stable name for logs and status displays, for example <c>restic-s3</c> or <c>fake</c>.</summary>
    string Name { get; }

    /// <summary>Uploads a local directory as one snapshot and returns its id.</summary>
    Task<OffsiteSnapshot> PutDirectoryAsync(string localDirectory, IReadOnlyList<string> tags, CancellationToken ct);

    /// <summary>Lists snapshots, newest first.</summary>
    Task<IReadOnlyList<OffsiteSnapshot>> ListAsync(CancellationToken ct);
}
