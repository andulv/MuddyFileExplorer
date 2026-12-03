namespace MuddyFileExplorer.Tests;

public sealed class FileExplorerArchiveFormatsTests
{
    [Theory]
    [InlineData("bundle.zip", "bundle")]
    [InlineData("bundle.tar", "bundle")]
    [InlineData("bundle.tgz", "bundle")]
    [InlineData("bundle.tar.gz", "bundle")]
    [InlineData("BUNDLE.TAR.GZ", "BUNDLE")]
    [InlineData(".zip", "extracted")]
    [InlineData(".git.zip", "extracted")]
    [InlineData("CON.tgz", "extracted")]
    public void Supported_archive_suffix_is_removed_for_default_destination(string fileName, string expected)
    {
        Assert.True(FileExplorerArchiveFormats.IsSupported(fileName));
        Assert.Equal(expected, FileExplorerArchiveFormats.GetDefaultDestinationFolderName(fileName));
    }

    [Theory]
    [InlineData("bundle.gz")]
    [InlineData("bundle.7z")]
    [InlineData("bundle.rar")]
    [InlineData("bundle.zip.txt")]
    public void Unsupported_archive_suffix_is_not_offered(string fileName)
    {
        Assert.False(FileExplorerArchiveFormats.IsSupported(fileName));
    }
}
