namespace Cdax.Backup;

/// <summary>What a backup run produced.</summary>
public enum BackupKind
{
    /// <summary>A physical base backup of a database data directory.</summary>
    BaseBackup,

    /// <summary>Retention cleanup of archived WAL and old base sets.</summary>
    Retention,

    /// <summary>A copy of local backup sets to an offsite target.</summary>
    Offsite,

    /// <summary>A restore into an empty target.</summary>
    Restore,
}
