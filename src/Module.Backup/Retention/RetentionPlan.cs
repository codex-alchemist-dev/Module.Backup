namespace Cdax.Backup.Retention;

/// <summary>
/// What to keep and delete. <see cref="WalKeepFrom"/> is the start WAL segment of the oldest kept base set; WAL older
/// than it is not needed by any kept set.
/// </summary>
public sealed record RetentionPlan(IReadOnlyList<BackupSet> Keep, IReadOnlyList<BackupSet> Delete, string WalKeepFrom);
