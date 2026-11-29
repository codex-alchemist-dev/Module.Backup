namespace Cdax.Backup;

/// <summary>Outcome state of one run. Runs are recorded before they start and finished after they end.</summary>
public enum BackupState
{
    /// <summary>The run has started and has not finished.</summary>
    Running,
    /// <summary>The run finished without error.</summary>
    Succeeded,
    /// <summary>The run ended with an error.</summary>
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
