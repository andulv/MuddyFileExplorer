using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;
using MuddyFileExplorer;

namespace MuddyFileExplorer.Components;

public partial class MuddyFileExplorer : IAsyncDisposable
{
    private FileExplorerFolderListing? _listing;
    private readonly HashSet<FileExplorerItem> _selectedItems = [];
    private readonly List<FileExplorerUploadItem> _uploads = [];
    private string? _searchText;
    private string? _error;
    private string _operationText = "Ready";
    private bool _busy;
    private IJSObjectReference? _jsModule;
    private string? _currentFolderId;
    private FileExplorerItem? _currentItem;
    private bool _initialized;
    private readonly CancellationTokenSource _lifetimeCancellation = new();
    private bool _disposed;
    private NavigationRequest? _navigationRequest;
    private Clipboard? _clipboard;
    private readonly HashSet<string> _cutItemIds = [];
    private readonly HashSet<string> _clipboardItemIds = [];
    private ElementReference _breadcrumbElement;
    private bool _scrollBreadcrumbsToEnd;

    private sealed record NavigationRequest(string? DestinationFolderId);

    internal enum ClipboardMode { Copy, Cut }

    internal sealed record Clipboard(ClipboardMode Mode, IReadOnlyList<FileExplorerItem> Items);

    [Parameter, EditorRequired]
    public IFileExplorerProvider Provider { get; set; } = default!;

    [Parameter]
    public string? InitialFolderId { get; set; }

    /// <summary>
    /// Folder the explorer should display. Reactive: changing this value loads the
    /// folder. A host that supplies <see cref="FolderNavigationRequested"/> controls
    /// this value, including null for the root; otherwise null falls back to
    /// <see cref="InitialFolderId"/> on first render.
    /// </summary>
    [Parameter]
    public string? SelectedFolderId { get; set; }

    /// <summary>
    /// Item to highlight/select. Reactive. When set, the containing folder is derived
    /// and loaded if necessary, then the item is selected.
    /// </summary>
    [Parameter]
    public string? SelectedItemId { get; set; }

    private MudFileUpload<IReadOnlyList<IBrowserFile>>? _upload;

    [Parameter]
    public bool Dense { get; set; } = true;

    /// <summary>Use larger touch targets and a compact location line below 960px.</summary>
    [Parameter]
    public bool ResponsiveTouchLayout { get; set; }

    [Parameter]
    public bool MultiSelection { get; set; } = true;

    [Parameter]
    public bool AllowUpload { get; set; } = true;

    [Parameter]
    public bool AllowDownload { get; set; } = true;

    [Parameter]
    public bool AllowExtract { get; set; } = true;

    [Parameter]
    public bool AllowRename { get; set; } = true;

    [Parameter]
    public bool AllowCut { get; set; } = true;

    [Parameter]
    public bool AllowCopy { get; set; } = true;

    [Parameter]
    public bool AllowDelete { get; set; } = true;

    [Parameter]
    public bool AllowCreateFolder { get; set; } = true;

    [Parameter]
    public long MaxUploadFileSize { get; set; } = 100 * 1024 * 1024;

    [Parameter]
    public int MaximumUploadCount { get; set; } = 25;

    [Parameter]
    public string? AcceptedFileTypes { get; set; }

    [Parameter]
    public RenderFragment<FileExplorerItem>? CustomRowMenuItems { get; set; }

    /// <summary>
    /// Host-supplied controls at the end of the breadcrumb line, after the folder trail
    /// (for example a copy-path button or settings menu). None by default.
    /// </summary>
    [Parameter]
    public RenderFragment? BreadcrumbEndContent { get; set; }

    /// <summary>
    /// Host-supplied menu items at the end of the toolbar overflow menu, after the
    /// selection actions (for example filespace settings). None by default.
    /// </summary>
    [Parameter]
    public RenderFragment? MenuEndContent { get; set; }

    [Parameter]
    public EventCallback<IReadOnlyCollection<FileExplorerItem>> SelectedItemsChanged { get; set; }

    [Parameter]
    public EventCallback<FileExplorerItem> CurrentItemChanged { get; set; }

    /// <summary>
    /// Requests that the host navigate to a folder. When supplied, the host owns
    /// navigation state and must update <see cref="SelectedFolderId"/>. Root is null.
    /// </summary>
    [Parameter]
    public EventCallback<string?> FolderNavigationRequested { get; set; }

    [Parameter]
    public EventCallback<FileExplorerItemEventArgs> ItemOpened { get; set; }

    [Parameter]
    public EventCallback<FileExplorerOperationEventArgs> OperationCompleted { get; set; }

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        if (Provider is null)
        {
            return;
        }

        if (!_initialized)
        {
            _initialized = true;
            RequestFolder(SelectedItemId is not null
                ? GetParentFolderId(SelectedItemId)
                : FolderNavigationRequested.HasDelegate
                    ? SelectedFolderId
                    : SelectedFolderId ?? InitialFolderId);
        }
        else if (SelectedItemId is not null)
        {
            var parentFolderId = GetParentFolderId(SelectedItemId);
            if (!string.Equals(parentFolderId, _currentFolderId, StringComparison.Ordinal))
            {
                RequestFolder(parentFolderId);
            }
        }
        else if ((FolderNavigationRequested.HasDelegate || SelectedFolderId is not null)
                 && !string.Equals(SelectedFolderId, _currentFolderId, StringComparison.Ordinal))
        {
            RequestFolder(SelectedFolderId);
        }

        if (_busy)
        {
            return;
        }

        await ProcessNavigationRequestAsync();

        if (SelectedItemId is not null
            && !string.Equals(SelectedItemId, _currentItem?.Id, StringComparison.Ordinal))
        {
            await ApplyItemSelectionAsync(SelectedItemId, raiseChanged: false);
        }
    }

    private void RequestFolder(string? folderId)
    {
        _navigationRequest = new NavigationRequest(folderId);
    }

    private async Task ProcessNavigationRequestAsync()
    {
        var request = _navigationRequest;
        if (request is null)
        {
            return;
        }

        _navigationRequest = null;
        ClearItemSelection();
        await LoadFolderAsync(request.DestinationFolderId);
    }

    private static string? GetParentFolderId(string itemId)
    {
        var parentFolderId = Path.GetDirectoryName(itemId)?.Replace('\\', '/');
        return string.IsNullOrWhiteSpace(parentFolderId) ? null : parentFolderId;
    }

    private async Task ApplyItemSelectionAsync(string itemId, bool raiseChanged)
    {
        var item = _listing?.Items.FirstOrDefault(i => string.Equals(i.Id, itemId, StringComparison.Ordinal));
        if (item is not null)
        {
            _currentItem = item;
            _selectedItems.Clear();
            _selectedItems.Add(item);

            if (raiseChanged)
            {
                await TryInvokeAsync(() => CurrentItemChanged.InvokeAsync(item));
                await TryInvokeAsync(() => SelectedItemsChanged.InvokeAsync(_selectedItems));
            }
        }
    }

    private async Task TryInvokeAsync(Func<Task> action)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            await action();
        }
        catch
        {
            // Parent callback errors must never corrupt explorer state or surface
            // as a misleading explorer load/operation failure.
        }
    }

    private IEnumerable<FileExplorerItem> FilteredItems
    {
        get
        {
            var items = _listing?.Items ?? [];
            if (string.IsNullOrWhiteSpace(_searchText))
            {
                return items;
            }

            return items.Where(item =>
                item.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
                item.Type.Contains(_searchText, StringComparison.OrdinalIgnoreCase));
        }
    }

    private string StatusText
    {
        get
        {
            var items = _listing?.Items ?? [];
            var folders = items.Count(item => item.IsDirectory);
            var files = items.Count - folders;
            var totalSize = items.Where(item => !item.IsDirectory).Sum(item => item.Size ?? 0);

            var text = $"{folders} folders | {files} files | {FormatBytes(totalSize)}";

            if (_selectedItems.Count > 0)
            {
                text += $"  ·  {_selectedItems.Count} selected";
            }

            return text;
        }
    }

    private RenderFragment RowMenu(FileExplorerItem item) => builder =>
    {
        var sequence = 0;

        if (item.IsDirectory)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.FolderOpen);
            builder.AddAttribute(sequence++, "Label", "Open");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenItemAsync(item)));
            builder.CloseComponent();
        }

        if (CustomRowMenuItems is not null)
        {
            builder.AddContent(sequence++, CustomRowMenuItems(item));
        }

        if (AllowDownload && item.CanDownload)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.Download);
            builder.AddAttribute(sequence++, "Label", "Download");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DownloadAsync(item)));
            builder.CloseComponent();
        }

        if (AllowExtract && item.CanExtract)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.Unarchive);
            builder.AddAttribute(sequence++, "Label", "Extract");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ExtractAsync(item)));
            builder.CloseComponent();
        }

        if (AllowRename && item.CanRename)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.DriveFileRenameOutline);
            builder.AddAttribute(sequence++, "Label", "Rename");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RenameAsync(item)));
            builder.CloseComponent();
        }

        if (AllowCut && item.CanMove)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.ContentCut);
            builder.AddAttribute(sequence++, "Label", "Cut");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CutAsync(item)));
            builder.CloseComponent();
        }

        if (AllowCopy && item.CanCopy)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.ContentCopy);
            builder.AddAttribute(sequence++, "Label", "Copy");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyAsync(item)));
            builder.CloseComponent();
        }

        if (item.IsDirectory && HasClipboard && CanPaste)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.ContentPaste);
            builder.AddAttribute(sequence++, "Label", $"Paste into {item.Name}");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PasteAsync(item.Id)));
            builder.CloseComponent();
        }

        if (AllowDelete && item.CanDelete)
        {
            builder.OpenComponent<MudMenuItem>(sequence++);
            builder.AddAttribute(sequence++, "Icon", Icons.Material.Filled.Delete);
            builder.AddAttribute(sequence++, "IconColor", Color.Error);
            builder.AddAttribute(sequence++, "Label", "Delete");
            builder.AddAttribute(sequence++, "OnClick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteAsync(item)));
            builder.CloseComponent();
        }
    };

    private async Task LoadFolderAsync(string? folderId)
    {
        _busy = true;
        _error = null;
        _operationText = "Loading...";
        await InvokeAsync(StateHasChanged);

        try
        {
            _listing = await Provider.ListFolderAsync(folderId);
            _currentFolderId = _listing.FolderId;
            _scrollBreadcrumbsToEnd = true;
            _operationText = "Ready";
        }
        catch (Exception ex)
        {
            _error = ex.Message;
            _operationText = "Load failed";
        }
        finally
        {
            _busy = false;
            await InvokeAsync(StateHasChanged);
        }

    }

    public async Task RefreshAsync()
    {
        if (_busy || _disposed)
        {
            return;
        }

        var currentItemId = _currentItem?.Id;
        var selectedItemIds = _selectedItems.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);

        if (_navigationRequest is not null)
        {
            await ProcessNavigationRequestAsync();
        }
        else
        {
            await LoadFolderAsync(_currentFolderId);
        }

        RestoreItemSelection(currentItemId, selectedItemIds);
        await TryInvokeAsync(() => SelectedItemsChanged.InvokeAsync(_selectedItems));
    }

    private void ClearItemSelection()
    {
        _currentItem = null;
        _selectedItems.Clear();
    }

    private void RestoreItemSelection(string? currentItemId, IReadOnlySet<string> selectedItemIds)
    {
        var items = _listing?.Items ?? [];
        _currentItem = currentItemId is null
            ? null
            : items.FirstOrDefault(item => string.Equals(item.Id, currentItemId, StringComparison.Ordinal));

        _selectedItems.Clear();
        foreach (var item in items.Where(item => selectedItemIds.Contains(item.Id)))
        {
            _selectedItems.Add(item);
        }
    }

    /// <summary>
    /// Navigates internally when no host callback is supplied; otherwise requests
    /// that the host change <see cref="SelectedFolderId"/>.
    /// </summary>
    public async Task NavigateToFolderAsync(string? folderId)
    {
        if (_busy || _disposed)
        {
            return;
        }

        var destinationFolderId = string.IsNullOrWhiteSpace(folderId) ? null : folderId;
        if (FolderNavigationRequested.HasDelegate)
        {
            await TryInvokeAsync(() => FolderNavigationRequested.InvokeAsync(destinationFolderId));
            return;
        }

        RequestFolder(destinationFolderId);
        await ProcessNavigationRequestAsync();
        await TryInvokeAsync(() => SelectedItemsChanged.InvokeAsync(_selectedItems));
    }

    private async Task RowClickedAsync(DataGridRowClickEventArgs<FileExplorerItem> args)
    {
        if (_busy || _disposed)
        {
            return;
        }

        await SetCurrentItemAsync(args.Item);
        if (args.MouseEventArgs.Detail >= 2)
        {
            await OpenItemAsync(args.Item);
        }
    }

    private async Task SetCurrentItemAsync(FileExplorerItem item)
    {
        _currentItem = item;
        await TryInvokeAsync(() => CurrentItemChanged.InvokeAsync(item));
    }

    private async Task ActivateTouchItemAsync(FileExplorerItem item)
    {
        if (_busy || _disposed)
        {
            return;
        }

        if (!item.IsDirectory)
        {
            await SetCurrentItemAsync(item);
        }

        await OpenItemAsync(item);
    }

    private string RowClassFunc(FileExplorerItem item, int rowIndex)
    {
        var classes = new List<string>(3);
        if (_currentItem?.Id == item.Id)
        {
            classes.Add("muddy-file-explorer-row-current");
        }
        if (_clipboardItemIds.Contains(item.Id))
        {
            classes.Add("muddy-file-explorer-row-clipboard");
        }
        if (_cutItemIds.Contains(item.Id))
        {
            classes.Add("muddy-file-explorer-row-cut");
        }

        return string.Join(' ', classes);
    }

    private bool HasClipboard => _clipboard is not null && _clipboard.Items.Count > 0;

    // Paste is allowed only when the host still permits the clipboard's mode (AllowCut/AllowCopy).
    private bool CanPaste => _clipboard is not null
        && (_clipboard.Mode == ClipboardMode.Cut ? AllowCut : AllowCopy);

    private string CurrentFolderName => string.IsNullOrWhiteSpace(_listing?.FolderName)
        ? "this folder"
        : _listing.FolderName;

    private string PasteTooltipText => HasClipboard
        ? $"Paste {ClipboardItemCount} item(s) into {CurrentFolderName}"
        : "Clipboard is empty";

    internal int ClipboardItemCount => _clipboard?.Items.Count ?? 0;

    internal ClipboardMode? CurrentClipboardMode => _clipboard?.Mode;

    internal bool IsCutItem(FileExplorerItem item) => _cutItemIds.Contains(item.Id);

    internal IReadOnlyList<FileExplorerItem> Items => _listing?.Items ?? [];

    private string ClipboardHint => _clipboard switch
    {
        { Mode: ClipboardMode.Cut } clip => $"{clip.Items.Count} cut",
        { Mode: ClipboardMode.Copy } clip => $"{clip.Items.Count} copied",
        _ => string.Empty
    };

    private async Task SelectionChangedAsync(HashSet<FileExplorerItem> selected)
    {
        _selectedItems.Clear();
        foreach (var item in selected)
        {
            _selectedItems.Add(item);
        }

        await TryInvokeAsync(() => SelectedItemsChanged.InvokeAsync(_selectedItems));
    }

    private async Task OpenItemAsync(FileExplorerItem item)
    {
        if (_busy || _disposed)
        {
            return;
        }

        if (item.IsDirectory)
        {
            await NavigateToFolderAsync(item.Id);
            return;
        }

        await TryInvokeAsync(() => ItemOpened.InvokeAsync(new FileExplorerItemEventArgs(item)));
    }

    private async Task CreateFolderAsync()
    {
        var name = await PromptForNameAsync("New folder", "Folder name", "New folder");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var success = await RunOperationAsync("Create folder", null, () => Provider.CreateFolderAsync(_currentFolderId, name));
        if (success)
        {
            await SelectItemByNameAsync(name, isDirectory: true);
        }
    }

    private async Task CreateFileAsync()
    {
        var name = await PromptForNameAsync("New file", "File name", "New file.txt");
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var success = await RunOperationAsync("Create file", null, () => Provider.CreateFileAsync(_currentFolderId, name));
        if (success)
        {
            await SelectItemByNameAsync(name, isDirectory: false);
        }
    }

    private async Task SelectItemByNameAsync(string name, bool isDirectory)
    {
        var item = (_listing?.Items ?? [])
            .FirstOrDefault(i => i.IsDirectory == isDirectory && string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase));
        if (item is null)
        {
            return;
        }

        _currentItem = item;
        _selectedItems.Clear();
        _selectedItems.Add(item);
        await TryInvokeAsync(() => CurrentItemChanged.InvokeAsync(item));
        await TryInvokeAsync(() => SelectedItemsChanged.InvokeAsync(_selectedItems));
    }

    private async Task ExtractAsync(FileExplorerItem item)
    {
        var destinationFolderName = await PromptForNameAsync(
            "Extract archive",
            "Destination folder",
            FileExplorerArchiveFormats.GetDefaultDestinationFolderName(item.Name));
        if (string.IsNullOrWhiteSpace(destinationFolderName))
        {
            return;
        }

        await ExtractToFolderAsync(item, destinationFolderName);
    }

    internal async Task<bool> ExtractToFolderAsync(FileExplorerItem item, string destinationFolderName)
    {
        if (_disposed || !AllowExtract || !item.CanExtract || item.IsDirectory)
        {
            return false;
        }

        var success = await RunOperationAsync(
            "Extract",
            item,
            () => Provider.ExtractAsync(item.Id, destinationFolderName, _lifetimeCancellation.Token));
        if (success)
        {
            await SelectItemByNameAsync(destinationFolderName, isDirectory: true);
        }

        return success;
    }

    private async Task RenameAsync(FileExplorerItem item)
    {
        var name = await PromptForNameAsync("Rename", "Name", item.Name);
        if (string.IsNullOrWhiteSpace(name) || string.Equals(name, item.Name, StringComparison.Ordinal))
        {
            return;
        }

        await RunOperationAsync("Rename", item, () => Provider.RenameAsync(item.Id, name));
    }

    internal Task CutAsync(FileExplorerItem item) => CaptureClipboardAsync(ClipboardMode.Cut, [item]);

    internal Task CopyAsync(FileExplorerItem item) => CaptureClipboardAsync(ClipboardMode.Copy, [item]);

    internal Task CutSelectedAsync() => CaptureClipboardAsync(ClipboardMode.Cut, _selectedItems);

    internal Task CopySelectedAsync() => CaptureClipboardAsync(ClipboardMode.Copy, _selectedItems);

    internal Task CaptureClipboardForTestAsync(ClipboardMode mode, IEnumerable<FileExplorerItem> items) =>
        CaptureClipboardAsync(mode, items);

    private async Task CaptureClipboardAsync(ClipboardMode mode, IEnumerable<FileExplorerItem> source)
    {
        var items = source.Where(item => mode == ClipboardMode.Cut
            ? AllowCut && item.CanMove
            : AllowCopy && item.CanCopy).ToList();

        if (items.Count == 0)
        {
            // A new cut/copy attempt replaces the clipboard even when nothing is eligible.
            _clipboard = null;
            _cutItemIds.Clear();
            _clipboardItemIds.Clear();
            _operationText = mode == ClipboardMode.Cut ? "Nothing to cut" : "Nothing to copy";
            await InvokeAsync(StateHasChanged);
            return;
        }

        _clipboard = new Clipboard(mode, items);
        _cutItemIds.Clear();
        _clipboardItemIds.Clear();
        foreach (var item in items)
        {
            _clipboardItemIds.Add(item.Id);
            if (mode == ClipboardMode.Cut)
            {
                _cutItemIds.Add(item.Id);
            }
        }

        _operationText = mode == ClipboardMode.Cut ? $"{items.Count} cut" : $"{items.Count} copied";
        await InvokeAsync(StateHasChanged);
    }

    internal Task PasteAsync() => PasteAsync(_currentFolderId);

    internal async Task PasteAsync(string? targetFolderId)
    {
        if (_clipboard is null || _clipboard.Items.Count == 0)
        {
            return;
        }

        var mode = _clipboard.Mode;

        // Revalidate against the current host permission for this mode (AllowCut/AllowCopy
        // may have changed since the clipboard was captured).
        if (mode == ClipboardMode.Cut ? !AllowCut : !AllowCopy)
        {
            return;
        }

        // Revalidate per-item eligibility (CanMove/CanCopy flags may have changed).
        var eligible = _clipboard.Items
            .Where(item => mode == ClipboardMode.Cut ? item.CanMove : item.CanCopy)
            .ToList();

        // Cut-only: an item already in the target folder is a no-op move and counts as done.
        var skippedIds = new HashSet<string>(StringComparer.Ordinal);
        List<FileExplorerItem> toOperate;
        if (mode == ClipboardMode.Cut)
        {
            toOperate = [];
            foreach (var item in eligible)
            {
                if (string.Equals(item.ParentId, targetFolderId, StringComparison.Ordinal))
                {
                    skippedIds.Add(item.Id);
                }
                else
                {
                    toOperate.Add(item);
                }
            }
        }
        else
        {
            toOperate = eligible;
        }

        var succeededIds = new HashSet<string>(skippedIds, StringComparer.Ordinal);
        if (toOperate.Count > 0)
        {
            await RunBulkOperationAsync(
                mode == ClipboardMode.Cut ? "Cut" : "Copy",
                toOperate,
                async item =>
                {
                    var result = mode == ClipboardMode.Cut
                        ? await Provider.MoveAsync(item.Id, targetFolderId)
                        : await Provider.CopyAsync(item.Id, targetFolderId);
                    if (result.Success)
                    {
                        succeededIds.Add(item.Id);
                    }
                    return result;
                });
        }
        else
        {
            _operationText = mode == ClipboardMode.Cut ? "Cut complete" : "Copy complete";
        }

        // Prune successful (and cut same-folder no-op) items; keep failed items so the user can retry.
        var remaining = _clipboard.Items.Where(item => !succeededIds.Contains(item.Id)).ToList();
        if (remaining.Count == 0)
        {
            _clipboard = null;
            _cutItemIds.Clear();
            _clipboardItemIds.Clear();
        }
        else
        {
            _clipboard = _clipboard with { Items = remaining };
            var remainingIds = remaining.Select(item => item.Id).ToHashSet();
            _clipboardItemIds.IntersectWith(remainingIds);
            if (mode == ClipboardMode.Cut)
            {
                _cutItemIds.IntersectWith(remainingIds);
            }
        }

        await InvokeAsync(StateHasChanged);
    }

    private async Task DeleteAsync(FileExplorerItem item)
    {
        var parameters = new DialogParameters<FileExplorerConfirmDialog>
        {
            { dialog => dialog.Message, $"Delete '{item.Name}'? This cannot be undone." },
            { dialog => dialog.ConfirmText, "Delete" },
            { dialog => dialog.ConfirmColor, Color.Error }
        };

        var dialog = await DialogService.ShowAsync<FileExplorerConfirmDialog>("Delete", parameters, DialogOptions());
        var confirmed = await dialog.Result;
        if (confirmed is null || confirmed.Canceled || confirmed.Data is not true)
        {
            return;
        }

        await RunOperationAsync("Delete", item, () => Provider.DeleteAsync(item.Id));
    }

    private async Task DownloadAsync(FileExplorerItem item)
    {
        _error = null;
        _operationText = $"Downloading {item.Name}...";

        try
        {
            var download = await Provider.DownloadAsync(item.Id);
            await using var content = download.Content;
            using var streamRef = new DotNetStreamReference(content);

            var module = await GetJsModuleAsync();
            await module.InvokeVoidAsync("downloadFileFromStream", download.FileName, download.ContentType, streamRef);

            _operationText = $"Downloaded {download.FileName}";
            await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs("Download", item, FileExplorerOperationResult.Ok())));
        }
        catch (Exception ex)
        {
            _error = ex.Message;
            _operationText = "Download failed";
            await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs("Download", item, FileExplorerOperationResult.Fail(ex.Message))));
        }
    }

    private async Task<IJSObjectReference> GetJsModuleAsync()
    {
        try
        {
            _jsModule ??= await JsRuntime.InvokeAsync<IJSObjectReference>(
                "import",
                "./_content/MuddyFileExplorer/muddyFileExplorer.js");
            return _jsModule;
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException)
        {
            _jsModule = null;
            throw;
        }
    }

    /// <summary>
    /// Keeps the current folder visible when the trail is longer than the line:
    /// runs after the render that shows a newly loaded folder.
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_scrollBreadcrumbsToEnd)
        {
            return;
        }

        _scrollBreadcrumbsToEnd = false;
        try
        {
            await (await GetJsModuleAsync()).InvokeVoidAsync("scrollToEnd", _breadcrumbElement);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException)
        {
            // The trail still works; only the scroll-to-end convenience is lost.
        }
    }

    private bool HasNoSelection => _selectedItems.Count == 0;

    // The overflow menu exists only when it has something to offer: selection actions
    // (multi-selection explorers that allow them) or host-supplied items.
    private bool ShowOverflowMenu =>
        (MultiSelection && (AllowDownload || AllowCut || AllowCopy || AllowDelete))
        || MenuEndContent is not null;

    /// <summary>
    /// Deletes every selected item that allows deletion, after a single confirmation.
    /// </summary>
    private async Task DeleteSelectedAsync()
    {
        var items = _selectedItems.Where(i => i.CanDelete).ToList();
        if (items.Count == 0)
        {
            return;
        }

        var message = items.Count == 1
            ? $"Delete '{items[0].Name}'? This cannot be undone."
            : $"Delete {items.Count} selected items? This cannot be undone.";
        var parameters = new DialogParameters<FileExplorerConfirmDialog>
        {
            { dialog => dialog.Message, message },
            { dialog => dialog.ConfirmText, "Delete" },
            { dialog => dialog.ConfirmColor, Color.Error }
        };

        var dialog = await DialogService.ShowAsync<FileExplorerConfirmDialog>("Delete", parameters, DialogOptions());
        var confirmed = await dialog.Result;
        if (confirmed is null || confirmed.Canceled || confirmed.Data is not true)
        {
            return;
        }

        await RunBulkOperationAsync("Delete", items, item => Provider.DeleteAsync(item.Id));
    }

    /// <summary>
    /// Downloads every selected downloadable item (one browser download per item).
    /// </summary>
    private async Task DownloadSelectedAsync()
    {
        var items = _selectedItems.Where(i => i.CanDownload).ToList();
        if (items.Count == 0)
        {
            return;
        }

        _error = null;
        _operationText = $"Downloading {items.Count} items...";
        var module = await GetJsModuleAsync();
        var failed = 0;

        foreach (var item in items)
        {
            try
            {
                var download = await Provider.DownloadAsync(item.Id);
                await using var content = download.Content;
                using var streamRef = new DotNetStreamReference(content);
                await module.InvokeVoidAsync("downloadFileFromStream", download.FileName, download.ContentType, streamRef);
            }
            catch (Exception ex)
            {
                failed++;
                _error = $"{item.Name}: {ex.Message}";
            }
        }

        _operationText = failed == 0
            ? $"Downloaded {items.Count} items"
            : $"Downloaded {items.Count - failed}, {failed} failed";
        await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs(
            "Download",
            null,
            failed == 0
                ? FileExplorerOperationResult.Ok()
                : FileExplorerOperationResult.Fail($"{failed} failed"))));
    }

    /// <summary>
    /// Runs a provider operation across multiple items, aggregating success/failure and
    /// refreshing the listing once at the end. The spinner reflects explorer work only
    /// and is turned off before parent callbacks run.
    /// </summary>
    private async Task RunBulkOperationAsync(
        string name,
        IReadOnlyList<FileExplorerItem> items,
        Func<FileExplorerItem, Task<FileExplorerOperationResult>> operation)
    {
        _busy = true;
        _error = null;
        _operationText = $"{name} {items.Count} items...";
        await InvokeAsync(StateHasChanged);

        var succeeded = 0;
        var failures = new List<string>();
        try
        {
            foreach (var item in items)
            {
                try
                {
                    var result = await operation(item);
                    if (result.Success)
                    {
                        succeeded++;
                    }
                    else
                    {
                        failures.Add($"{item.Name}: {result.Message}");
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"{item.Name}: {ex.Message}");
                }
            }
        }
        finally
        {
            _busy = false;
            await InvokeAsync(StateHasChanged);
        }

        _operationText = failures.Count == 0
            ? $"{name} complete ({succeeded})"
            : $"{name}: {succeeded} ok, {failures.Count} failed";
        if (failures.Count > 0)
        {
            _error = string.Join("\n", failures);
        }

        await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs(
            name,
            null,
            failures.Count == 0
                ? FileExplorerOperationResult.Ok()
                : FileExplorerOperationResult.Fail($"{failures.Count} failed"))));

        await RefreshAsync();
    }

    private async Task QueueUploadsAsync(IReadOnlyList<IBrowserFile>? files)
    {
        if (files is null || files.Count == 0)
        {
            return;
        }

        var startIndex = _uploads.Count;
        foreach (var file in files)
        {
            _uploads.Add(new FileExplorerUploadItem
            {
                Name = file.Name,
                Size = file.Size
            });
        }

        await ProcessUploadsAsync(files, startIndex);
    }

    private async Task ProcessUploadsAsync(IReadOnlyList<IBrowserFile> files, int startIndex)
    {
        for (var index = 0; index < files.Count; index++)
        {
            var file = files[index];
            var upload = _uploads[startIndex + index];
            upload.Status = FileExplorerUploadStatus.Uploading;
            upload.Message = "Uploading";
            _operationText = $"Uploading {file.Name}";

            var progress = new Progress<long>(bytes =>
            {
                upload.BytesUploaded = bytes;
                InvokeAsync(StateHasChanged);
            });

            var result = await Provider.UploadAsync(_currentFolderId, file, MaxUploadFileSize, progress);
            upload.Message = result.Message;
            upload.Status = result.Success ? FileExplorerUploadStatus.Complete : FileExplorerUploadStatus.Failed;
            upload.BytesUploaded = result.Success ? upload.Size : upload.BytesUploaded;

            await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs("Upload", null, result)));
            StateHasChanged();
        }

        _operationText = "Upload queue complete";
        await RefreshAsync();
    }

    private async Task<bool> RunOperationAsync(string name, FileExplorerItem? item, Func<Task<FileExplorerOperationResult>> operation)
    {
        _busy = true;
        _error = null;
        _operationText = $"{name}...";
        await InvokeAsync(StateHasChanged);

        FileExplorerOperationResult result;
        try
        {
            result = await operation();
            if (!result.Success)
            {
                _error = result.Message;
            }
        }
        catch (OperationCanceledException)
        {
            result = FileExplorerOperationResult.Fail("Operation canceled.");
            _error = result.Message;
        }
        catch (Exception ex)
        {
            result = FileExplorerOperationResult.Fail(ex.Message);
            _error = ex.Message;
        }
        finally
        {
            _busy = false;
            if (!_disposed)
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        _operationText = result.Success ? $"{name} complete" : $"{name} failed";
        if (_disposed)
        {
            return result.Success;
        }

        await TryInvokeAsync(() => OperationCompleted.InvokeAsync(new FileExplorerOperationEventArgs(name, item, result)));

        if (result.Success || _navigationRequest is not null)
        {
            await RefreshAsync();
        }

        return result.Success;
    }

    private async Task<string?> PromptForNameAsync(string title, string label, string value)
    {
        var parameters = new DialogParameters<FileExplorerNameDialog>
        {
            { dialog => dialog.Label, label },
            { dialog => dialog.Value, value }
        };

        var dialog = await DialogService.ShowAsync<FileExplorerNameDialog>(title, parameters, DialogOptions());
        var result = await dialog.Result;
        return result is { Canceled: false, Data: string name } ? name.Trim() : null;
    }

    private static DialogOptions DialogOptions() => new()
    {
        CloseButton = true,
        CloseOnEscapeKey = true,
        MaxWidth = MaxWidth.ExtraSmall,
        FullWidth = true
    };

    private static string GetIcon(FileExplorerItem item)
    {
        if (item.IsDirectory)
        {
            return Icons.Material.Filled.Folder;
        }

        return item.Type.ToLowerInvariant() switch
        {
            "image" => Icons.Material.Filled.Image,
            "pdf" => Icons.Material.Filled.PictureAsPdf,
            "text" or "markdown" => Icons.Material.Filled.Article,
            "archive" => Icons.Material.Filled.FolderZip,
            "spreadsheet" => Icons.Material.Filled.TableChart,
            "code" => Icons.Material.Filled.Code,
            _ => Icons.Material.Filled.InsertDriveFile
        };
    }

    private static Color GetIconColor(FileExplorerItem item)
    {
        if (item.IsDirectory)
        {
            return Color.Warning;
        }

        return item.Type.ToLowerInvariant() switch
        {
            "image" => Color.Success,
            "pdf" => Color.Error,
            "code" => Color.Info,
            _ => Color.Default
        };
    }

    private static string FormatSize(FileExplorerItem item) => item.IsDirectory ? "-" : FormatBytes(item.Size ?? 0);

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value = (double)bytes;
        var unit = 0;

        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return unit == 0 ? $"{bytes} B" : $"{value:0.#} {units[unit]}";
    }

    private bool AllUploadsComplete => _uploads.Count > 0 && _uploads.All(u =>
        u.Status is FileExplorerUploadStatus.Complete or FileExplorerUploadStatus.Failed or FileExplorerUploadStatus.Canceled);

    private int ConsolidatedUploadPercent
    {
        get
        {
            if (_uploads.Count == 0) return 0;
            var totalSize = _uploads.Sum(u => u.Size);
            var totalUploaded = _uploads.Sum(u => u.BytesUploaded);
            return totalSize <= 0 ? 0 : (int)Math.Min(100, Math.Round(totalUploaded * 100d / totalSize));
        }
    }

    private Color GetConsolidatedUploadColor()
    {
        if (_uploads.Any(u => u.Status == FileExplorerUploadStatus.Failed)) return Color.Error;
        if (AllUploadsComplete) return Color.Success;
        return Color.Primary;
    }

    private string GetConsolidatedUploadText()
    {
        var completed = _uploads.Count(u => u.Status is FileExplorerUploadStatus.Complete or FileExplorerUploadStatus.Failed or FileExplorerUploadStatus.Canceled);
        var total = _uploads.Count;
        var current = _uploads.FirstOrDefault(u => u.Status == FileExplorerUploadStatus.Uploading);

        if (AllUploadsComplete)
        {
            var failed = _uploads.Count(u => u.Status == FileExplorerUploadStatus.Failed);
            var totalBytes = _uploads.Where(u => u.Status == FileExplorerUploadStatus.Complete).Sum(u => u.Size);
            return failed > 0
                ? $"{completed}/{total} done ({failed} failed)"
                : $"{total}/{total} done · {FormatBytes(totalBytes)}";
        }

        return current is not null
            ? $"{completed + 1}/{total} · {current.Name}"
            : $"{completed}/{total}";
    }

    private async Task DismissUploadsAsync()
    {
        _uploads.Clear();
        await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            _lifetimeCancellation.Cancel();
            _lifetimeCancellation.Dispose();
        }

        if (_jsModule is not null)
        {
            try
            {
                await _jsModule.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The circuit is already gone (reload, navigation away); the browser
                // drops the module with the page, so there is nothing left to release.
            }

            _jsModule = null;
        }
    }
}
