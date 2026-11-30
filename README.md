# Cdax.Backup

Backup contracts, retention rules, bundle manifests and integrity checks for .NET.

- **Package:** `Cdax.Backup` (project `Module.Backup`)
- **Targets:** `net11.0` (current stable), with the `net12.0` preview as an advisory CI leg
- **Dependencies:** none beyond the .NET base library
- **Licence:** AGPL-3.0-only

The library is pure logic and contracts. It does no database, network or process work. Programs supply those through their own providers, which implement the contracts below.

## What it provides

| Area | Types | Purpose |
|---|---|---|
| Contracts | `IBackupTarget`, `IBackupEngine` | Offsite store and local base-backup engine that providers implement. |
| Records | `BackupRun`, `BackupSet`, `OffsiteSnapshot` | Run, base set and snapshot descriptions. |
| Enums | `BackupKind`, `BackupState` | Kind of run and run outcome. |
| Retention | `RetentionPlanner`, `RetentionPlan` | Which base sets to keep and where WAL can be trimmed. |
| Manifests | `BackupManifest`, `ManifestWriter`, `ManifestCodec`, `ManifestVerifier` | SHA-256 manifest of every file in a bundle. |
| Bundles | `BundleLayoutValidator`, `BundlePath` | Layout check and path normalisation. |
| Digests | `BackupSetDigest` | Size and SHA-256 of one file. |

## Usage

### Keep the newest base sets

```csharp
using Cdax.Backup;
using Cdax.Backup.Retention;

IReadOnlyList<BackupSet> sets = existingSets;
RetentionPlan plan = RetentionPlanner.Plan(sets, baseSetsKept: 3);

foreach (var old in plan.Delete)
{
    Console.WriteLine($"Delete {old.SetId} at {old.Path}");
}
// WAL older than plan.WalKeepFrom is not needed by any kept set.
```

`RetentionPlanner.Plan` throws `ArgumentOutOfRangeException` when `baseSetsKept` is below 1 and `InvalidOperationException` when the list is empty.

### Write a manifest for a bundle

```csharp
using System.Text;
using Cdax.Backup.Manifest;

var files = new (string Path, byte[] Bytes)[]
{
    ("vault/index.md", Encoding.UTF8.GetBytes("# Index\n")),
    ("data/charter.json", Encoding.UTF8.GetBytes("{}")),
};

BackupManifest manifest = ManifestWriter.Build(files);
byte[] manifestBytes = ManifestCodec.Serialize(manifest);
// Store manifestBytes as BundleLayoutValidator.ManifestPath ("MANIFEST.json") in the bundle.
```

Entries are sorted by path, so one set of files always produces the same bytes.

### Verify a bundle

```csharp
using Cdax.Backup.Manifest;

var parsed = ManifestCodec.TryParse(manifestBytes);
if (parsed.Manifest is null)
{
    throw new InvalidDataException(parsed.Error);
}

ManifestVerificationResult result = ManifestVerifier.Verify(parsed.Manifest, files);
foreach (var finding in result.Findings)
{
    Console.WriteLine($"{finding.Kind}: {finding.Path}");
}
```

Each finding is `Missing`, `Unexpected` or `HashMismatch`.

### Check a whole bundle, manifest included

```csharp
using Cdax.Backup.Manifest;

var allFiles = files.Append((BundleLayoutValidator.ManifestPath, manifestBytes)).ToArray();
BundleLayoutResult check = BundleLayoutValidator.Validate(allFiles);

if (!check.IsValid)
{
    // check.LayoutFindings lists a missing or malformed manifest.
    // check.Contents lists payload mismatches, when the manifest was readable.
}
```

### Use a different manifest format name

Manifests carry a `format` value. The default is `backup-manifest`. A program that wrote bundles under another name passes that name to read them:

```csharp
var legacy = ManifestCodec.TryParse(legacyBytes, formatName: "my-legacy-manifest");
```

### Digest one file

```csharp
using Cdax.Backup.Restore;

var digest = await BackupSetDigest.DescribeFileAsync("/backups/base.tar", ct);
if (digest is { } d)
{
    Console.WriteLine($"{d.SizeBytes} bytes, sha256:{d.Sha256Hex}");
}
```

It returns `null` when the file does not exist.

### Implement an offsite target

```csharp
using Cdax.Backup;

public sealed class FolderTarget : IBackupTarget
{
    public string Name => "folder";

    public Task<OffsiteSnapshot> PutDirectoryAsync(string localDirectory, IReadOnlyList<string> tags, CancellationToken ct) =>
        throw new NotImplementedException("Copy the directory and return its snapshot.");

    public Task<IReadOnlyList<OffsiteSnapshot>> ListAsync(CancellationToken ct) =>
        throw new NotImplementedException("Return snapshots, newest first.");
}
```

Providers own their storage, credentials and transport. This library never sends bytes anywhere.

## Design rules

- **Pure:** no I/O, except the one file read in `BackupSetDigest`.
- **No providers:** database tools, cloud or offsite clients, process runners and schedulers stay outside this library.
- **Portable:** namespaces are `Cdax.Backup*`, and nothing names a product or a tenant.
- **Stable format:** manifests are defined by `ManifestCodec`. Unknown JSON members are rejected, so a manifest cannot carry data a reader does not check.

## Build and test

```
dotnet build -c Release
dotnet format Module.Backup.slnx --verify-no-changes
dotnet run --project tests/Module.Backup.Tests -c Release
```

The solution builds with warnings as errors and generated XML documentation, so every public member needs a doc comment.

## Versioning

SemVer. Pre-1.0 minor versions may change the API. The first release is `0.1.0`.

## Licence

AGPL-3.0-only. Copyright The Bazaar Authors. See `LICENSE`.
