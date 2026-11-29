namespace Cdax.Backup;

/// <summary>A snapshot held by an offsite target.</summary>
public sealed record OffsiteSnapshot(string SnapshotId, DateTimeOffset TakenAt, IReadOnlyList<string> Tags);
