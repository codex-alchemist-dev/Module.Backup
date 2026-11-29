using Cdax.Backup;

namespace Cdax.Backup.Tests;

/// <summary>A fake offsite target, to show what an implementer must provide.</summary>
internal sealed class FakeBackupTarget : IBackupTarget
{
    private readonly List<OffsiteSnapshot> _snapshots = [];

    public string Name => "fake";

    public Task<OffsiteSnapshot> PutDirectoryAsync(string localDirectory, IReadOnlyList<string> tags, CancellationToken ct)
    {
        var snapshot = new OffsiteSnapshot($"snap-{_snapshots.Count + 1}", DateTimeOffset.UnixEpoch, tags);
        _snapshots.Insert(0, snapshot);
        return Task.FromResult(snapshot);
    }

    public Task<IReadOnlyList<OffsiteSnapshot>> ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<OffsiteSnapshot>>(_snapshots.ToList());
}

/// <summary>A fake local engine that reports a fixed set.</summary>
internal sealed class FakeBackupEngine : IBackupEngine
{
    public string Name => "fake-engine";

    public Task<BackupSet> TakeBaseBackupAsync(string destinationDirectory, CancellationToken ct) =>
        Task.FromResult(new BackupSet("set-1", destinationDirectory, DateTimeOffset.UnixEpoch, 0, "000000010000000000000001"));
}

public sealed class ContractTests
{
    [Fact]
    public async Task AnOffsiteTargetListsNewestFirst()
    {
        var target = new FakeBackupTarget();

        await target.PutDirectoryAsync("/a", ["daily"], CancellationToken.None);
        await target.PutDirectoryAsync("/b", ["weekly"], CancellationToken.None);
        var listed = await target.ListAsync(CancellationToken.None);

        Assert.Equal(["snap-2", "snap-1"], listed.Select(s => s.SnapshotId));
        Assert.Equal("fake", target.Name);
    }

    [Fact]
    public async Task AnEngineReturnsTheSetItWrote()
    {
        var engine = new FakeBackupEngine();

        var set = await engine.TakeBaseBackupAsync("/data/base", CancellationToken.None);

        Assert.Equal("set-1", set.SetId);
        Assert.Equal("/data/base", set.Path);
    }

    [Fact]
    public void RecordsCompareByValue()
    {
        var at = new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
        var a = new BackupRun(Guid.Empty, BackupKind.Offsite, BackupState.Succeeded, at, at, 10, "s", null);
        var b = new BackupRun(Guid.Empty, BackupKind.Offsite, BackupState.Succeeded, at, at, 10, "s", null);

        Assert.Equal(a, b);
    }

    [Fact]
    public void EnumValuesCoverEveryKind()
    {
        Assert.Equal(4, Enum.GetValues<BackupKind>().Length);
        Assert.Equal(3, Enum.GetValues<BackupState>().Length);
    }
}
