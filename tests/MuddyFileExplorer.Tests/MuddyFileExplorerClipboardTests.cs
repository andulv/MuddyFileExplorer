using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using ExplorerComponent = MuddyFileExplorer.Components.MuddyFileExplorer;

namespace MuddyFileExplorer.Tests;

public sealed class MuddyFileExplorerClipboardTests : IAsyncLifetime
{
    private readonly BunitContext _context = new();

    public MuddyFileExplorerClipboardTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _context.DisposeAsync();

    [Fact]
    public async Task Copy_captures_selection_into_clipboard_in_copy_mode()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        var readme = FindItem(cut, "readme.md");
        await cut.InvokeAsync(() => cut.Instance.CopyAsync(readme));

        Assert.Equal(1, cut.Instance.ClipboardItemCount);
        Assert.Equal(ExplorerComponent.ClipboardMode.Copy, cut.Instance.CurrentClipboardMode);
        Assert.Empty(provider.CopyCalls);
    }

    [Fact]
    public async Task Cut_captures_selection_into_clipboard_in_cut_mode_and_dims_item()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        var readme = FindItem(cut, "readme.md");
        await cut.InvokeAsync(() => cut.Instance.CutAsync(readme));

        Assert.Equal(1, cut.Instance.ClipboardItemCount);
        Assert.Equal(ExplorerComponent.ClipboardMode.Cut, cut.Instance.CurrentClipboardMode);
        Assert.True(cut.Instance.IsCutItem(readme));
    }

    [Fact]
    public async Task Paste_in_copy_mode_calls_provider_copy_and_clears_clipboard_on_success()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var source = FindItem(cut, "a.cs");
        await cut.InvokeAsync(() => cut.Instance.CopyAsync(source));
        await cut.InvokeAsync(() => cut.Instance.PasteAsync());

        Assert.Equal([("Code/a.cs", "Code")], provider.CopyCalls);
        Assert.Empty(provider.MoveCalls);
        Assert.Equal(0, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task Paste_in_cut_mode_calls_provider_move()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var source = FindItem(cut, "a.cs");
        await cut.InvokeAsync(() => cut.Instance.CutAsync(source));
        // Paste into root so the item (parent "Code") is not same-folder-skipped.
        await cut.InvokeAsync(() => cut.Instance.PasteAsync(null));

        Assert.Equal([("Code/a.cs", null)], provider.MoveCalls);
        Assert.Empty(provider.CopyCalls);
        // Cut clears the clipboard on success.
        Assert.Equal(0, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task Paste_into_folder_passes_that_folder_as_target()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        var readme = FindItem(cut, "readme.md");
        await cut.InvokeAsync(() => cut.Instance.CopyAsync(readme));

        await cut.InvokeAsync(() => cut.Instance.PasteAsync("Code"));

        Assert.Equal([("readme.md", "Code")], provider.CopyCalls);
    }

    [Fact]
    public async Task Copy_partial_failure_retains_failed_item_and_prunes_succeeded()
    {
        var provider = new RecordingFileExplorerProvider
        {
            FailingCopyItemIds = { "Code/a.cs" }
        };
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var a = FindItem(cut, "a.cs");
        var sub = FindItem(cut, "Sub");
        await cut.InvokeAsync(() => cut.Instance.CaptureClipboardForTestAsync(
            ExplorerComponent.ClipboardMode.Copy, [a, sub]));

        await cut.InvokeAsync(() => cut.Instance.PasteAsync(null));

        Assert.Equal([("Code/a.cs", null), ("Code/Sub", null)], provider.CopyCalls);
        Assert.Equal(1, cut.Instance.ClipboardItemCount);
        Assert.Equal(ExplorerComponent.ClipboardMode.Copy, cut.Instance.CurrentClipboardMode);
    }

    [Fact]
    public async Task Cut_partial_failure_retains_failed_item_and_prunes_succeeded()
    {
        var provider = new RecordingFileExplorerProvider
        {
            FailingMoveItemIds = { "Code/a.cs" }
        };
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var a = FindItem(cut, "a.cs");
        var sub = FindItem(cut, "Sub");
        await cut.InvokeAsync(() => cut.Instance.CaptureClipboardForTestAsync(
            ExplorerComponent.ClipboardMode.Cut, [a, sub]));

        // Paste into root (null) so neither item is same-folder-skipped.
        await cut.InvokeAsync(() => cut.Instance.PasteAsync(null));

        Assert.Equal([("Code/a.cs", null), ("Code/Sub", null)], provider.MoveCalls);
        // The failed item stays in the clipboard and dimmed; the succeeded one is removed.
        Assert.Equal(1, cut.Instance.ClipboardItemCount);
        Assert.True(cut.Instance.IsCutItem(a));
        Assert.False(cut.Instance.IsCutItem(sub));
    }

    [Fact]
    public async Task Cut_into_own_folder_is_a_noop_and_clears_clipboard()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var source = FindItem(cut, "a.cs");
        await cut.InvokeAsync(() => cut.Instance.CutAsync(source));
        await cut.InvokeAsync(() => cut.Instance.PasteAsync());

        Assert.Empty(provider.MoveCalls);
        Assert.Equal(0, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task Copy_into_own_folder_still_calls_provider_copy()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider, initialFolderId: "Code");

        var source = FindItem(cut, "a.cs");
        await cut.InvokeAsync(() => cut.Instance.CopyAsync(source));
        await cut.InvokeAsync(() => cut.Instance.PasteAsync());

        Assert.Equal([("Code/a.cs", "Code")], provider.CopyCalls);
        Assert.Equal(0, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task New_cut_replaces_existing_clipboard()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        var readme = FindItem(cut, "readme.md");
        await cut.InvokeAsync(() => cut.Instance.CopyAsync(readme));
        await cut.InvokeAsync(() => cut.Instance.CutAsync(readme));

        Assert.Equal(ExplorerComponent.ClipboardMode.Cut, cut.Instance.CurrentClipboardMode);
        Assert.Equal(1, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task Paste_respects_current_allow_flag_after_rerender()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        await cut.InvokeAsync(() => cut.Instance.CutAsync(FindItem(cut, "readme.md")));
        Assert.Equal(1, cut.Instance.ClipboardItemCount);

        // Host disables cut after the clipboard was captured.
        cut.Render(parameters => parameters.Add(component => component.AllowCut, false));

        await cut.InvokeAsync(() => cut.Instance.PasteAsync(null));

        Assert.Empty(provider.MoveCalls);
        // Clipboard is retained but paste is blocked.
        Assert.Equal(1, cut.Instance.ClipboardItemCount);
    }

    [Fact]
    public async Task Cut_with_no_eligible_items_clears_existing_clipboard()
    {
        var provider = new RecordingFileExplorerProvider();
        var cut = RenderExplorer(provider);

        await cut.InvokeAsync(() => cut.Instance.CopyAsync(FindItem(cut, "readme.md")));
        Assert.Equal(1, cut.Instance.ClipboardItemCount);

        var locked = new FileExplorerItem { Id = "locked", Name = "locked", CanMove = false };
        await cut.InvokeAsync(() => cut.Instance.CaptureClipboardForTestAsync(
            ExplorerComponent.ClipboardMode.Cut, [locked]));

        Assert.Equal(0, cut.Instance.ClipboardItemCount);
    }

    private static FileExplorerItem FindItem(IRenderedComponent<ExplorerComponent> cut, string name) =>
        cut.Instance.Items.FirstOrDefault(i => i.Name == name)
        ?? throw new InvalidOperationException($"Item '{name}' not rendered.");

    private IRenderedComponent<ExplorerComponent> RenderExplorer(
        RecordingFileExplorerProvider provider,
        string? initialFolderId = null)
    {
        var rendered = _context.Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();

            builder.OpenComponent<ExplorerComponent>(1);
            builder.AddAttribute(2, nameof(ExplorerComponent.Provider), provider);
            builder.AddAttribute(3, nameof(ExplorerComponent.InitialFolderId), initialFolderId);
            builder.CloseComponent();
        });

        return rendered.FindComponent<ExplorerComponent>();
    }

    private sealed class RecordingFileExplorerProvider : IFileExplorerProvider
    {
        public HashSet<string> FailingMoveItemIds { get; } = [];
        public HashSet<string> FailingCopyItemIds { get; } = [];

        public List<(string ItemId, string? DestinationFolderId)> MoveCalls { get; } = [];
        public List<(string ItemId, string? DestinationFolderId)> CopyCalls { get; } = [];

        public Task<FileExplorerFolderListing> ListFolderAsync(string? folderId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new FileExplorerFolderListing
            {
                FolderId = folderId,
                FolderName = folderId ?? "Files",
                Items = ItemsFor(folderId)
            });

        public Task<FileExplorerOperationResult> CreateFolderAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> CreateFileAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> RenameAsync(string itemId, string newName, CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        public Task<FileExplorerOperationResult> MoveAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
        {
            MoveCalls.Add((itemId, destinationFolderId));
            return Task.FromResult(FailingMoveItemIds.Contains(itemId)
                ? FileExplorerOperationResult.Fail("blocked")
                : FileExplorerOperationResult.Ok());
        }

        public Task<FileExplorerOperationResult> CopyAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
        {
            CopyCalls.Add((itemId, destinationFolderId));
            return Task.FromResult(FailingCopyItemIds.Contains(itemId)
                ? FileExplorerOperationResult.Fail("blocked")
                : FileExplorerOperationResult.Ok());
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
            CancellationToken cancellationToken = default) =>
            Task.FromResult(FileExplorerOperationResult.Ok());

        private static IReadOnlyList<FileExplorerItem> ItemsFor(string? folderId) =>
            folderId switch
            {
                null =>
                [
                    new FileExplorerItem { Id = "Code", Name = "Code", IsDirectory = true, Type = "Folder" },
                    new FileExplorerItem { Id = "readme.md", ParentId = null, Name = "readme.md", Type = "Markdown" }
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
