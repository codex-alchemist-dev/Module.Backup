using System.Security.Cryptography;
using System.Text;
using Cdax.Backup.Manifest;

namespace Cdax.Backup.Tests;

public sealed class ManifestTests
{
    private static (string Path, byte[] Bytes)[] Payload() =>
    [
        ("vault/index.md", Encoding.UTF8.GetBytes("# Index\n")),
        ("data/charter.json", Encoding.UTF8.GetBytes("{}")),
    ];

    private static string Hex(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    [Fact]
    public void BuildSortsEntriesAndHashesBytes()
    {
        var manifest = ManifestWriter.Build(Payload());

        Assert.Equal(["data/charter.json", "vault/index.md"], manifest.Entries.Select(e => e.Path));
        Assert.Equal(Hex(Encoding.UTF8.GetBytes("{}")), manifest.Entries[0].Sha256);
        Assert.Equal(2, manifest.Entries[0].Length);
    }

    [Fact]
    public void Sha256OfAbcMatchesTheStandardTestVector()
    {
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Hex("abc"u8.ToArray()));
    }

    [Fact]
    public void BuildRejectsDuplicatePathsAfterNormalisation()
    {
        var files = new[] { ("a/b.txt", new byte[] { 1 }), ("a\\b.txt", new byte[] { 2 }) };

        Assert.Throws<ArgumentException>(() => ManifestWriter.Build(files));
    }

    [Fact]
    public void SerializeThenParseRoundTrips()
    {
        var manifest = ManifestWriter.Build(Payload());

        var parsed = ManifestCodec.TryParse(ManifestCodec.Serialize(manifest));

        Assert.NotNull(parsed.Manifest);
        Assert.Null(parsed.Error);
        Assert.Equal(manifest.Entries, parsed.Manifest!.Entries);
    }

    [Fact]
    public void ParseRejectsADifferentFormatName()
    {
        var bytes = ManifestCodec.Serialize(ManifestWriter.Build(Payload()), "other-format");

        var parsed = ManifestCodec.TryParse(bytes);

        Assert.Null(parsed.Manifest);
        Assert.Contains("format", parsed.Error);
    }

    [Fact]
    public void LegacyFormatNameReadsWhenTheConsumerPassesIt()
    {
        var bytes = ManifestCodec.Serialize(ManifestWriter.Build(Payload()), "legacy-manifest");

        Assert.NotNull(ManifestCodec.TryParse(bytes, "legacy-manifest").Manifest);
    }

    [Fact]
    public void ParseRejectsUnknownMembers()
    {
        var json = Encoding.UTF8.GetBytes("""{"format":"backup-manifest","version":1,"hashAlgorithm":"SHA-256","entries":[],"extra":true}""");

        Assert.Null(ManifestCodec.TryParse(json).Manifest);
    }

    [Fact]
    public void ParseRejectsABadHash()
    {
        var json = Encoding.UTF8.GetBytes("""{"format":"backup-manifest","version":1,"hashAlgorithm":"SHA-256","entries":[{"path":"a","length":1,"sha256":"XYZ"}]}""");

        var parsed = ManifestCodec.TryParse(json);

        Assert.Null(parsed.Manifest);
        Assert.Contains("hash", parsed.Error);
    }

    [Fact]
    public void SerializeRejectsUnsortedEntries()
    {
        var sha = new string('a', 64);
        var manifest = new BackupManifest([new BackupManifestEntry("b", 1, sha), new BackupManifestEntry("a", 1, sha)]);

        Assert.Throws<ArgumentException>(() => ManifestCodec.Serialize(manifest));
    }

    [Fact]
    public void VerifyReportsMissingUnexpectedAndMismatchedFiles()
    {
        var manifest = ManifestWriter.Build(Payload());
        var actual = new[]
        {
            ("data/charter.json", Encoding.UTF8.GetBytes("changed")),
            ("extra.txt", Encoding.UTF8.GetBytes("new")),
        };

        var result = ManifestVerifier.Verify(manifest, actual);

        Assert.False(result.IsValid);
        Assert.Equal(
            [
                (ManifestFindingKind.HashMismatch, "data/charter.json"),
                (ManifestFindingKind.Unexpected, "extra.txt"),
                (ManifestFindingKind.Missing, "vault/index.md"),
            ],
            result.Findings.Select(f => (f.Kind, f.Path)));
    }

    [Fact]
    public void VerifyAcceptsAnExactMatch()
    {
        Assert.True(ManifestVerifier.Verify(ManifestWriter.Build(Payload()), Payload()).IsValid);
    }

    [Fact]
    public void LayoutIsMissingWithoutAManifest()
    {
        var result = BundleLayoutValidator.Validate(Payload());

        Assert.Equal(BundleLayoutFindingKind.ManifestMissing, Assert.Single(result.LayoutFindings).Kind);
        Assert.Null(result.Contents);
    }

    [Fact]
    public void LayoutIsValidWithAMatchingManifest()
    {
        var bytes = ManifestCodec.Serialize(ManifestWriter.Build(Payload()));
        var files = Payload().Append((BundleLayoutValidator.ManifestPath, bytes)).ToArray();

        Assert.True(BundleLayoutValidator.Validate(files).IsValid);
    }

    [Fact]
    public void LayoutIsMalformedWhenTheManifestListsItself()
    {
        var sha = new string('a', 64);
        var manifest = new BackupManifest([new BackupManifestEntry(BundleLayoutValidator.ManifestPath, 1, sha)]);
        var files = new[] { (BundleLayoutValidator.ManifestPath, ManifestCodec.Serialize(manifest)) };

        var result = BundleLayoutValidator.Validate(files);

        Assert.Equal(BundleLayoutFindingKind.ManifestMalformed, Assert.Single(result.LayoutFindings).Kind);
    }
}
