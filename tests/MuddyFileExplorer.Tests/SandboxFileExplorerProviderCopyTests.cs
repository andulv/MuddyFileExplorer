using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using MuddyFileExplorer.Sample.Services;

namespace MuddyFileExplorer.Tests;

public sealed class SandboxFileExplorerProviderCopyTests
{
    private static SandboxFileExplorerProvider CreateProvider(string root)
    {
        var environment = new FakeWebHostEnvironment { ContentRootPath = root };
        var seed = new SandboxSeedDataService(environment);
        return new SandboxFileExplorerProvider(seed, NopLogger<SandboxFileExplorerProvider>.Instance);
    }

    private static async Task<string> GetIdAsync(SandboxFileExplorerProvider provider, string? folderId, string name)
    {
        var listing = await provider.ListFolderAsync(folderId);
        return listing.Items.First(item => item.Name == name).Id;
    }

    [Fact]
    public async Task Copy_file_duplicates_and_keeps_source()
    {
        using var fixture = new TempRoot();
        File.WriteAllText(Path.Combine(fixture.Root, "x.txt"), "hello");
        var provider = CreateProvider(fixture.ContentRoot);

        var xId = await GetIdAsync(provider, null, "x.txt");
        var result = await provider.CopyAsync(xId, null);

        Assert.True(result.Success, result.Message);
        Assert.True(File.Exists(Path.Combine(fixture.Root, "x.txt")));
        Assert.Equal("hello", await File.ReadAllTextAsync(Path.Combine(fixture.Root, "x.txt")));
        Assert.True(File.Exists(Path.Combine(fixture.Root, "x (2).txt")));
        Assert.Equal("hello", await File.ReadAllTextAsync(Path.Combine(fixture.Root, "x (2).txt")));
    }

    [Fact]
    public async Task Copy_folder_is_recursive()
    {
        using var fixture = new TempRoot();
        Directory.CreateDirectory(Path.Combine(fixture.Root, "Src", "sub"));
        File.WriteAllText(Path.Combine(fixture.Root, "Src", "a.txt"), "a");
        File.WriteAllText(Path.Combine(fixture.Root, "Src", "sub", "b.txt"), "b");
        var provider = CreateProvider(fixture.ContentRoot);

        await provider.CreateFolderAsync(null, "Dest");
        var srcId = await GetIdAsync(provider, null, "Src");
        var destId = await GetIdAsync(provider, null, "Dest");

        var result = await provider.CopyAsync(srcId, destId);

        Assert.True(result.Success, result.Message);
        Assert.True(File.Exists(Path.Combine(fixture.Root, "Dest", "Src", "a.txt")));
        Assert.True(File.Exists(Path.Combine(fixture.Root, "Dest", "Src", "sub", "b.txt")));
        Assert.Equal("a", await File.ReadAllTextAsync(Path.Combine(fixture.Root, "Dest", "Src", "a.txt")));
    }

    [Fact]
    public async Task Copy_auto_rename_numbering_on_conflict()
    {
        using var fixture = new TempRoot();
        File.WriteAllText(Path.Combine(fixture.Root, "x.txt"), "1");
        var provider = CreateProvider(fixture.ContentRoot);

        var xId = await GetIdAsync(provider, null, "x.txt");

        Assert.True((await provider.CopyAsync(xId, null)).Success);
        Assert.True((await provider.CopyAsync(xId, null)).Success);

        Assert.True(File.Exists(Path.Combine(fixture.Root, "x (2).txt")));
        Assert.True(File.Exists(Path.Combine(fixture.Root, "x (3).txt")));
    }

    [Fact]
    public async Task Copy_into_own_descendant_is_rejected()
    {
        using var fixture = new TempRoot();
        Directory.CreateDirectory(Path.Combine(fixture.Root, "A", "B"));
        var provider = CreateProvider(fixture.ContentRoot);

        var aId = await GetIdAsync(provider, null, "A");
        var bId = await GetIdAsync(provider, aId, "B");

        var result = await provider.CopyAsync(aId, bId);

        Assert.False(result.Success);
        Assert.True(Directory.Exists(Path.Combine(fixture.Root, "A")));
    }

    [Fact]
    public async Task Copy_to_missing_destination_folder_fails()
    {
        using var fixture = new TempRoot();
        File.WriteAllText(Path.Combine(fixture.Root, "x.txt"), "1");
        var provider = CreateProvider(fixture.ContentRoot);

        var xId = await GetIdAsync(provider, null, "x.txt");

        var result = await provider.CopyAsync(xId, "bm9uZXhpc3RlbnQ"); // base64url of "nonexistent"

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Move_auto_renames_on_conflict()
    {
        using var fixture = new TempRoot();
        Directory.CreateDirectory(Path.Combine(fixture.Root, "Folder1"));
        File.WriteAllText(Path.Combine(fixture.Root, "Folder1", "a.txt"), "in-folder1");
        File.WriteAllText(Path.Combine(fixture.Root, "a.txt"), "at-root");
        var provider = CreateProvider(fixture.ContentRoot);

        var rootAId = await GetIdAsync(provider, null, "a.txt");
        var folder1Id = await GetIdAsync(provider, null, "Folder1");

        var result = await provider.MoveAsync(rootAId, folder1Id);

        Assert.True(result.Success, result.Message);
        Assert.False(File.Exists(Path.Combine(fixture.Root, "a.txt")));
        Assert.True(File.Exists(Path.Combine(fixture.Root, "Folder1", "a.txt")));
        Assert.True(File.Exists(Path.Combine(fixture.Root, "Folder1", "a (2).txt")));
    }

    [Fact]
    public async Task Moved_seed_file_is_not_resurrected_on_refresh()
    {
        using var fixture = new TempRoot();
        var provider = CreateProvider(fixture.ContentRoot);

        // First listing seeds the sandbox and writes the seed marker.
        var rootListing = await provider.ListFolderAsync(null);
        var readmeId = rootListing.Items.First(item => item.Name == "README.md").Id;
        var documentsId = rootListing.Items.First(item => item.Name == "Documents").Id;

        var move = await provider.MoveAsync(readmeId, documentsId);
        Assert.True(move.Success, move.Message);

        // A subsequent listing re-runs EnsureSeedData; the moved seed file must not reappear.
        var after = await provider.ListFolderAsync(null);

        Assert.DoesNotContain(after.Items, item => item.Name == "README.md");
    }

    private sealed class TempRoot : IDisposable
    {
        public string ContentRoot { get; } = Path.Combine(Path.GetTempPath(), "muddy-copy-test-" + Guid.NewGuid().ToString("N"));

        // Matches SandboxSeedDataService.RootPath = ContentRootPath/App_Data/FileExplorerSandbox.
        public string Root => Path.Combine(ContentRoot, "App_Data", "FileExplorerSandbox");

        public TempRoot() => Directory.CreateDirectory(Root);

        public void Dispose()
        {
            try { Directory.Delete(ContentRoot, recursive: true); }
            catch { /* best effort */ }
        }
    }

    private sealed class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = string.Empty;
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "tests";
    }

    private sealed class NopLogger<T> : ILogger<T>
    {
        public static readonly NopLogger<T> Instance = new();

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => false;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
        }

        private sealed class NullScope : IDisposable
        {
            public static readonly NullScope Instance = new();
            public void Dispose() { }
        }
    }
}
