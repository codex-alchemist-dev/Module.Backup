using Cdax.Backup.Restore;

namespace Cdax.Backup.Tests;

public sealed class BackupSetDigestTests
{
    [Fact]
    public async Task ReturnsNullForAMissingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        Assert.Null(await BackupSetDigest.DescribeFileAsync(path, CancellationToken.None));
    }

    [Fact]
    public async Task HashesAndSizesARealFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await File.WriteAllBytesAsync(path, "abc"u8.ToArray(), CancellationToken.None);

            var digest = await BackupSetDigest.DescribeFileAsync(path, CancellationToken.None);

            Assert.NotNull(digest);
            Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", digest.Value.Sha256Hex);
            Assert.Equal(3, digest.Value.SizeBytes);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
