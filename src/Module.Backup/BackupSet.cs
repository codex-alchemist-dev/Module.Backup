namespace Cdax.Backup;

/// <summary>A base backup set on local disk. <see cref="StartWal"/> is the WAL segment name the set starts from.</summary>
public sealed record BackupSet(
    string SetId,
    string Path,
    DateTimeOffset TakenAt,
    long Bytes,
    string StartWal);
