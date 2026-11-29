using Cdax.Backup.Manifest;

namespace Cdax.Backup.Tests;

public sealed class BundlePathTests
{
    [Theory]
    [InlineData("a.txt", "a.txt")]
    [InlineData("dir\\sub\\a.txt", "dir/sub/a.txt")]
    [InlineData("dir/sub/a.txt", "dir/sub/a.txt")]
    public void NormalizesSeparators(string input, string expected) =>
        Assert.Equal(expected, BundlePath.Normalize(input));

    [Theory]
    [InlineData("")]
    [InlineData("/etc/passwd")]
    [InlineData("C:/data/a.txt")]
    [InlineData("a/../b")]
    [InlineData("a/./b")]
    [InlineData("a//b")]
    [InlineData("a\tb")]
    public void RejectsUnsafePaths(string input) =>
        Assert.Throws<ArgumentException>(() => BundlePath.Normalize(input));
}
