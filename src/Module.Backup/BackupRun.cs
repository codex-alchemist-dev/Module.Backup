namespace Cdax.Backup;

/// <summary>Outcome state of one run. Runs are recorded before they start and finished after they end.</summary>
public enum BackupState
{
    Running,
    Succeeded,
    Failed,
}

/// <summary>
/// One backup or restore run. Byte counts and digests are measured, never estimated. <see cref="Detail"/> must never
/// hold secret values; the caller is responsible for that.
/// </summary>
public sealed record BackupRun(
    Guid RunId,
    BackupKind Kind,
    BackupState State,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    long Bytes,
    string? SetId,
    string? Detail);
