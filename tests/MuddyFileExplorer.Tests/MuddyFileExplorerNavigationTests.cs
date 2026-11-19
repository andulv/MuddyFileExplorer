using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using ExplorerComponent = MuddyFileExplorer.Components.MuddyFileExplorer;

namespace MuddyFileExplorer.Tests;

public sealed class MuddyFileExplorerNavigationTests : IAsyncLifetime
{
    private readonly BunitContext _context = new();

    public MuddyFileExplorerNavigationTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _context.DisposeAsync();

    [Fact]
    public void First_render_loads_root_when_no_initial_folder_is_set()
    {
        var provider = new RecordingFileExplorerProvider();

        RenderExplorer(provider);

        Assert.Equal([null], provider.LoadedFolders);
    }

    [Fact]
    public void First_render_loads_initial_folder()
    {
        var provider = new RecordingFileExplorerProvider();

        RenderExplorer(provider, initialFolderId: "Code");

        Assert.Equal(["Code"], provider.LoadedFolders);
    }

    [Fact]
    public async Task Rerender_after_internal_navigation_does_not_reset_to_root()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        await cut.InvokeAsync(() => cut.Instance.NavigateToFolderAsync("Code"));
        var loadCount = provider.LoadedFolders.Count;

        cut.Render(parameters => parameters.Add(component => component.Provider, provider));

        Assert.Equal(loadCount, provider.LoadedFolders.Count);
        Assert.Equal([null, "Code"], provider.LoadedFolders);
    }

    [Fact]
    public async Task Navigate_to_root_uses_null_folder_request()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        await cut.InvokeAsync(() => cut.Instance.NavigateToFolderAsync(null));

        Assert.Equal(["Code", null], provider.LoadedFolders);
    }

    [Fact]
    public async Task Controlled_root_navigation_waits_for_the_host_folder_parameter()
    {
        var provider = new RecordingFileExplorerProvider();
        string? requestedFolder = "not requested";
        var cut = RenderExplorer(
            provider,
            selectedFolderId: "Code",
            folderNavigationRequested: folderId =>
            {
                requestedFolder = folderId;
                return Task.CompletedTask;
            });

        await cut.InvokeAsync(() => cut.Instance.NavigateToFolderAsync(string.Empty));

        Assert.Null(requestedFolder);
        Assert.Equal(["Code"], provider.LoadedFolders);

        cut.Render(parameters =>
        {
            parameters.Add(component => component.Provider, provider);
            parameters.Add(component => component.SelectedFolderId, null);
            parameters.Add(component => component.FolderNavigationRequested,
                EventCallback.Factory.Create<string?>(this, (string? _) => Task.CompletedTask));
        });

        Assert.Equal(["Code", null], provider.LoadedFolders);
    }

    [Fact]
    public async Task Uploading_in_another_folder_does_not_replay_the_previous_selection()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        cut.FindComponents<InputFile>()[^1].UploadFiles(
            InputFileContent.CreateFromText("first", "first.txt"),
            InputFileContent.CreateFromText("second", "second.txt"));
        Assert.Equal([("Code", "first.txt"), ("Code", "second.txt")], provider.UploadCalls);

        await cut.InvokeAsync(() => cut.Instance.NavigateToFolderAsync("Code/Sub"));
        cut.FindComponents<InputFile>()[^1].UploadFiles(
            InputFileContent.CreateFromText("third", "third.txt"));

        Assert.Equal([("Code", "first.txt"), ("Code", "second.txt"), ("Code/Sub", "third.txt")], provider.UploadCalls);
    }

    [Fact]
    public async Task Refresh_reloads_current_folder()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());

        Assert.Equal(["Code", "Code"], provider.LoadedFolders);
    }

    [Fact]
    public async Task Refresh_preserves_a_selected_item_that_still_exists()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, selectedItemId: "Code/a.cs");

        Assert.Contains("muddy-file-explorer-row-current", cut.Markup);

        await cut.InvokeAsync(() => cut.Instance.RefreshAsync());

        Assert.Contains("muddy-file-explorer-row-current", cut.Markup);
        Assert.Equal(["Code", "Code"], provider.LoadedFolders);
    }

    [Fact]
    public void Selected_item_on_first_render_loads_parent_folder()
    {
        var provider = new RecordingFileExplorerProvider();

        RenderExplorer(provider, selectedItemId: "Code/a.cs");

        Assert.Equal(["Code"], provider.LoadedFolders);
    }

    [Fact]
    public void Same_selected_item_does_not_reload_on_rerender()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, selectedItemId: "Code/a.cs");
        var loadCount = provider.LoadedFolders.Count;

        cut.Render(parameters =>
        {
            parameters.Add(component => component.Provider, provider);
            parameters.Add(component => component.SelectedItemId, "Code/a.cs");
        });

        Assert.Equal(loadCount, provider.LoadedFolders.Count);
    }

    [Fact]
    public void Non_null_selected_folder_loads_when_different_from_current_folder()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        cut.Render(parameters =>
        {
            parameters.Add(component => component.Provider, provider);
            parameters.Add(component => component.SelectedFolderId, "Code");
        });

        Assert.Equal([null, "Code"], provider.LoadedFolders);
    }

    private IRenderedComponent<ExplorerComponent> RenderExplorer(
        RecordingFileExplorerProvider provider,
        string? initialFolderId = null,
        string? selectedFolderId = null,
        string? selectedItemId = null,
        Func<string?, Task>? folderNavigationRequested = null)
    {
        var rendered = _context.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();

            builder.OpenComponent<ExplorerComponent>(1);
            builder.AddAttribute(2, nameof(ExplorerComponent.Provider), provider);
            builder.AddAttribute(3, nameof(ExplorerComponent.InitialFolderId), initialFolderId);
            builder.AddAttribute(4, nameof(ExplorerComponent.SelectedFolderId), selectedFolderId);
            builder.AddAttribute(5, nameof(ExplorerComponent.SelectedItemId), selectedItemId);
            if (folderNavigationRequested is not null)
            {
                builder.AddAttribute(6, nameof(ExplorerComponent.FolderNavigationRequested),
                    EventCallback.Factory.Create<string?>(this, folderNavigationRequested));
            }
            builder.CloseComponent();
        });

        return rendered.FindComponent<ExplorerComponent>();
    }

    private sealed class RecordingFileExplorerProvider : IFileExplorerProvider
    {
        public List<string?> LoadedFolders { get; } = [];

        public List<(string ItemId, string? DestinationFolderId)> MoveCalls { get; } = [];

        public List<(string ItemId, string? DestinationFolderId)> CopyCalls { get; } = [];

        public List<(string? FolderId, string FileName)> UploadCalls { get; } = [];

        public Task<FileExplorerFolderListing> ListFolderAsync(string? folderId, CancellationToken cancellationToken = default)
        {
            LoadedFolders.Add(folderId);
            return Task.FromResult(new FileExplorerFolderListing
            {
                FolderId = folderId,
                FolderName = folderId ?? "Files",
                Items = ItemsFor(folderId)
            });
        }

        public Task<FileExplorerOperationResult> CreateFolderAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> CreateFileAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> RenameAsync(string itemId, string newName, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> MoveAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
        {
            MoveCalls.Add((itemId, destinationFolderId));
            return Task.FromResult(FileExplorerOperationResult.Ok());
        }

        public Task<FileExplorerOperationResult> CopyAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
        {
            CopyCalls.Add((itemId, destinationFolderId));
            return Task.FromResult(FileExplorerOperationResult.Ok());
        }

        public Task<FileExplorerOperationResult> DeleteAsync(string itemId, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerDownloadResult> DownloadAsync(string itemId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<FileExplorerOperationResult> UploadAsync(
            string? parentFolderId,
            IBrowserFile file,
            long maxAllowedSize,
            IProgress<long>? progress = null,
            CancellationToken cancellationToken = default)
        {
            UploadCalls.Add((parentFolderId, file.Name));
            return Task.FromResult(FileExplorerOperationResult.Ok());
        }

        private static IReadOnlyList<FileExplorerItem> ItemsFor(string? folderId) =>
            folderId switch
            {
                null =>
                [
                    new FileExplorerItem { Id = "Code", Name = "Code", IsDirectory = true, Type = "Folder" },
                    new FileExplorerItem { Id = "readme.md", Name = "readme.md", Type = "Markdown" }
                ],
                "Code" =>
                [
                    new FileExplorerItem { Id = "Code/a.cs", ParentId = "Code", Name = "a.cs", Type = "Code" },
                    new FileExplorerItem { Id = "Code/Sub", ParentId = "Code", Name = "Sub", IsDirectory = true, Type = "Folder" }
                ],
                _ => []
            };
    }
}
