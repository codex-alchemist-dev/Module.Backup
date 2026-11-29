using System.Text;
using Cdax.Backup.Manifest;
using Cdax.Backup.Restore;
using Cdax.Backup.Retention;

namespace Cdax.Backup.Tests;

/// <summary>Runs the calls shown in README.md, so the documented usage stays true.</summary>
public sealed class ReadmeExamplesTests
{
    [Fact]
    public void RetentionExampleKeepsNewestAndDeletesTheRest()
    {
        var at = new DateTimeOffset(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
        IReadOnlyList<BackupSet> sets =
        [
            new BackupSet("a", "/a", at.AddDays(-3), 1, "w1"),
            new BackupSet("b", "/b", at.AddDays(-2), 1, "w2"),
            new BackupSet("c", "/c", at.AddDays(-1), 1, "w3"),
            new BackupSet("d", "/d", at, 1, "w4"),
        ];

        var plan = RetentionPlanner.Plan(sets, baseSetsKept: 3);

        Assert.Equal(["a"], plan.Delete.Select(s => s.SetId));
        Assert.Equal("w2", plan.WalKeepFrom);
    }

    [Fact]
    public void ManifestExampleRoundTripsAndVerifies()
    {
        var files = new (string Path, byte[] Bytes)[]
        {
            ("vault/index.md", Encoding.UTF8.GetBytes("# Index\n")),
            ("data/charter.json", Encoding.UTF8.GetBytes("{}")),
        };

        var manifest = ManifestWriter.Build(files);
        var manifestBytes = ManifestCodec.Serialize(manifest);
        var parsed = ManifestCodec.TryParse(manifestBytes);

        Assert.NotNull(parsed.Manifest);
        Assert.True(ManifestVerifier.Verify(parsed.Manifest, files).IsValid);
    }

    [Fact]
    public void BundleExampleReportsAMissingManifestAndAGoodOne()
    {
        var files = new (string Path, byte[] Bytes)[] { ("a.txt", "x"u8.ToArray()) };
        var manifestBytes = ManifestCodec.Serialize(ManifestWriter.Build(files));

        Assert.False(BundleLayoutValidator.Validate(files).IsValid);
        Assert.True(BundleLayoutValidator.Validate(files.Append((BundleLayoutValidator.ManifestPath, manifestBytes)).ToArray()).IsValid);
    }

    [Fact]
    public void LegacyFormatExampleReadsWithItsName()
    {
        var bytes = ManifestCodec.Serialize(ManifestWriter.Build([("a", "x"u8.ToArray())]), "my-legacy-manifest");

        Assert.NotNull(ManifestCodec.TryParse(bytes, formatName: "my-legacy-manifest").Manifest);
    }

    [Fact]
    public async Task DigestExampleReturnsNullForMissingFile()
    {
        var digest = await BackupSetDigest.DescribeFileAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), CancellationToken.None);

        Assert.Null(digest);
    }
}
