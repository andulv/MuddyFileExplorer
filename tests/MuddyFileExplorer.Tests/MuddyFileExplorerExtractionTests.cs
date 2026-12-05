using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using ExplorerComponent = MuddyFileExplorer.Components.MuddyFileExplorer;

namespace MuddyFileExplorer.Tests;

public sealed class MuddyFileExplorerExtractionTests : IAsyncLifetime
{
    private readonly BunitContext _context = new();

    public MuddyFileExplorerExtractionTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _context.DisposeAsync();

    [Fact]
    public async Task Extract_calls_provider_and_refreshes_after_success()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);
        var archive = cut.Instance.Items.Single();

        var success = await cut.InvokeAsync(() => cut.Instance.ExtractToFolderAsync(archive, "release"));

        Assert.True(success);
        Assert.Equal([("release.zip", "release")], provider.ExtractCalls);
        Assert.Equal(2, provider.ListCalls);
    }

    [Fact]
    public async Task Navigation_is_blocked_while_extraction_is_running()
    {
        var provider = new RecordingFileExplorerProvider { BlockExtraction = true };
        var cut = RenderExplorer(provider);
        var archive = cut.Instance.Items.Single();

        var pendingExtraction = cut.InvokeAsync(() => cut.Instance.ExtractToFolderAsync(archive, "release"));
        await provider.ExtractionStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await cut.InvokeAsync(() => cut.Instance.NavigateToFolderAsync("another-folder"));
        Assert.Equal(1, provider.ListCalls);

        provider.ReleaseExtraction.SetResult();
        Assert.True(await pendingExtraction);
        Assert.Equal(2, provider.ListCalls);
    }

    [Fact]
    public async Task Extract_rechecks_the_host_permission_before_calling_provider()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);
        var archive = cut.Instance.Items.Single();
        cut.Render(parameters =>
        {
            parameters.Add(component => component.Provider, provider);
            parameters.Add(component => component.AllowExtract, false);
        });

        var success = await cut.InvokeAsync(() => cut.Instance.ExtractToFolderAsync(archive, "release"));

        Assert.False(success);
        Assert.Empty(provider.ExtractCalls);
        Assert.Equal(1, provider.ListCalls);
    }

    private IRenderedComponent<ExplorerComponent> RenderExplorer(RecordingFileExplorerProvider provider)
    {
        var rendered = _context.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();

            builder.OpenComponent<ExplorerComponent>(1);
            builder.AddAttribute(2, nameof(ExplorerComponent.Provider), provider);
            builder.CloseComponent();
        });

        return rendered.FindComponent<ExplorerComponent>();
    }

    private sealed class RecordingFileExplorerProvider : IFileExplorerProvider
    {
        public List<(string ItemId, string DestinationFolderName)> ExtractCalls { get; } = [];

        public bool BlockExtraction { get; init; }

        public TaskCompletionSource ExtractionStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource ReleaseExtraction { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int ListCalls { get; private set; }

        public Task<FileExplorerFolderListing> ListFolderAsync(string? folderId, CancellationToken cancellationToken = default)
        {
            ListCalls++;
            return Task.FromResult(new FileExplorerFolderListing
            {
                FolderId = folderId,
                Items =
                [
                    new FileExplorerItem
                    {
                        Id = "release.zip",
                        Name = "release.zip",
                        Type = "Archive",
                        CanExtract = true,
                    }
                ]
            });
        }

        public Task<FileExplorerOperationResult> CreateFolderAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> CreateFileAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> RenameAsync(string itemId, string newName, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> MoveAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> CopyAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> DeleteAsync(string itemId, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerDownloadResult> DownloadAsync(string itemId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async Task<FileExplorerOperationResult> ExtractAsync(
            string itemId,
            string destinationFolderName,
            CancellationToken cancellationToken = default)
        {
            ExtractCalls.Add((itemId, destinationFolderName));
            if (BlockExtraction)
            {
                ExtractionStarted.SetResult();
                await ReleaseExtraction.Task.WaitAsync(cancellationToken);
            }

            return FileExplorerOperationResult.Ok();
        }

        public Task<FileExplorerOperationResult> UploadAsync(
            string? folderId,
            IBrowserFile file,
            long maxAllowedSize,
            IProgress<long>? progress = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());
    }
}
