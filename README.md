# Module.Backup

Backup contracts, retention rules, bundle manifests and integrity checks, as a shared library for .NET 11.

Namespace: `Cdax.Backup` (the project and repository are named `Module.Backup`).

## What is in this library

- Contracts: `IBackupTarget` (offsite store), `IBackupEngine` (local base-backup engine), and the record types `BackupRun`, `BackupSet`, `OffsiteSnapshot`, and the `BackupKind` and `BackupState` enums.
- `Retention.RetentionPlanner`: pure rules for which base sets to keep and where WAL can be trimmed.
- `Manifest.*`: a SHA-256 manifest of every file in a bundle (writer, codec, verifier, layout validator, path normalisation).
- `Restore.BackupSetDigest`: size and SHA-256 of a file.

## What is not in this library

Providers and policy stay in the program that uses the library: database tools (for example `pg_basebackup`), restic or other offsite clients, process runners, job schedulers, settings, encryption and recovery bundles, and any product-specific file filters or retention windows.

## Rules

- No third-party package dependencies. The library uses only the .NET base library.
- Pure logic and contracts only; no I/O beyond the single file digest.
- The manifest format name is a parameter. The default is `backup-manifest`. A consumer with bundles written under an older name passes that name to `ManifestCodec` and `BundleLayoutValidator`.

## Build and test

```
dotnet build -c Release
dotnet format Module.Backup.slnx --verify-no-changes
dotnet run --project tests/Module.Backup.Tests -c Release
```

Requires the .NET SDK pinned in `global.json` (11.0.100 or a later feature band).

## Licence

AGPL-3.0-only. See `LICENSE`.
