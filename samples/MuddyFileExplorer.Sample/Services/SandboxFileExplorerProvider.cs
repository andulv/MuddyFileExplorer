using System.Buffers.Text;
using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Text;
using MuddyFileExplorer;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;

namespace MuddyFileExplorer.Sample.Services;

public sealed class SandboxFileExplorerProvider(
    SandboxSeedDataService seedData,
    ILogger<SandboxFileExplorerProvider> logger) : IFileExplorerProvider
{
    private readonly SandboxSeedDataService _seedData = seedData;
    private readonly string _rootPath = seedData.RootPath;

    public async Task<FileExplorerFolderListing> ListFolderAsync(string? folderId, CancellationToken cancellationToken = default)
    {
        _seedData.EnsureSeedData();

        var folderPath = ResolvePath(folderId);
        if (!Directory.Exists(folderPath))
        {
            logger.LogWarning("Folder not found: {Path}", folderPath);
            throw new DirectoryNotFoundException("Folder not found.");
        }

        var relativeFolder = ToRelative(folderPath);
        var items = new List<FileExplorerItem>();

        foreach (var directory in Directory.EnumerateDirectories(folderPath).OrderBy(Path.GetFileName))
        {
            var info = new DirectoryInfo(directory);
            items.Add(new FileExplorerItem
            {
                Id = EncodeId(ToRelative(directory)),
                ParentId = EncodeNullableId(relativeFolder),
                Name = info.Name,
                IsDirectory = true,
                Type = "Folder",
                ModifiedAt = info.LastWriteTimeUtc,
                CanDownload = true
            });
        }

        foreach (var file in Directory.EnumerateFiles(folderPath).OrderBy(Path.GetFileName))
        {
            var info = new FileInfo(file);
            var relative = ToRelative(file);
            items.Add(new FileExplorerItem
            {
                Id = EncodeId(relative),
                ParentId = EncodeNullableId(relativeFolder),
                Name = info.Name,
                IsDirectory = false,
                Size = info.Length,
                Type = GetFileType(info.Extension),
                ContentType = GetContentType(info.Extension),
                ModifiedAt = info.LastWriteTimeUtc,
                CanDownload = true,
                CanExtract = FileExplorerArchiveFormats.IsSupported(info.Name)
            });
        }

        await Task.Yield();

        return new FileExplorerFolderListing
        {
            FolderId = EncodeNullableId(relativeFolder),
            FolderName = string.IsNullOrEmpty(relativeFolder) ? "Files" : Path.GetFileName(folderPath),
            Breadcrumbs = BuildBreadcrumbs(relativeFolder),
            Items = items
        };
    }

    public Task<FileExplorerOperationResult> CreateFolderAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default)
    {
        var parent = ResolvePath(parentFolderId);
        var target = ResolveChild(parent, CleanName(name));

        if (Directory.Exists(target) || File.Exists(target))
        {
            logger.LogWarning("Create folder failed – name already exists: {Path}", target);
            return Task.FromResult(FileExplorerOperationResult.Fail("An item with that name already exists."));
        }

        Directory.CreateDirectory(target);
        logger.LogInformation("Folder created: {Path}", target);
        return Task.FromResult(FileExplorerOperationResult.Ok("Folder created."));
    }

    public Task<FileExplorerOperationResult> CreateFileAsync(string? parentFolderId, string name, CancellationToken cancellationToken = default)
    {
        var parent = ResolvePath(parentFolderId);
        var target = ResolveChild(parent, CleanName(name));

        if (File.Exists(target) || Directory.Exists(target))
        {
            logger.LogWarning("Create file failed – name already exists: {Path}", target);
            return Task.FromResult(FileExplorerOperationResult.Fail("An item with that name already exists."));
        }

        using var stream = File.Create(target);
        logger.LogInformation("File created: {Path}", target);
        return Task.FromResult(FileExplorerOperationResult.Ok("File created."));
    }

    public Task<FileExplorerOperationResult> RenameAsync(string itemId, string newName, CancellationToken cancellationToken = default)
    {
        var source = ResolvePath(itemId);
        var target = ResolveChild(Path.GetDirectoryName(source) ?? _rootPath, CleanName(newName));

        if (Directory.Exists(target) || File.Exists(target))
        {
            return Task.FromResult(FileExplorerOperationResult.Fail("An item with that name already exists."));
        }

        if (Directory.Exists(source))
        {
            Directory.Move(source, target);
            logger.LogInformation("Folder renamed: {Old} → {New}", source, target);
            return Task.FromResult(FileExplorerOperationResult.Ok("Folder renamed."));
        }

        if (File.Exists(source))
        {
            File.Move(source, target);
            logger.LogInformation("File renamed: {Old} → {New}", source, target);
            return Task.FromResult(FileExplorerOperationResult.Ok("File renamed."));
        }

        logger.LogWarning("Rename failed – item not found: {Path}", source);
        return Task.FromResult(FileExplorerOperationResult.Fail("Item not found."));
    }

    public Task<FileExplorerOperationResult> MoveAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
    {
        var source = ResolvePath(itemId);
        var destinationFolder = ResolvePath(destinationFolderId);
        var fileName = Path.GetFileName(source);
        var target = ResolveChild(destinationFolder, fileName);

        if (IsSameOrChild(source, destinationFolder))
        {
            logger.LogWarning("Move rejected – circular: {Source} → {Dest}", source, destinationFolder);
            return Task.FromResult(FileExplorerOperationResult.Fail("A folder cannot be moved into itself."));
        }

        // Moving an item into the folder it already lives in is a no-op.
        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(FileExplorerOperationResult.Ok("Item is already in the destination folder."));
        }

        if (Directory.Exists(target) || File.Exists(target))
        {
            target = ResolveUniqueName(destinationFolder, fileName);
        }

        if (Directory.Exists(source))
        {
            Directory.Move(source, target);
            logger.LogInformation("Folder moved: {Old} → {New}", source, target);
            return Task.FromResult(FileExplorerOperationResult.Ok("Folder moved."));
        }

        if (File.Exists(source))
        {
            File.Move(source, target);
            logger.LogInformation("File moved: {Old} → {New}", source, target);
            return Task.FromResult(FileExplorerOperationResult.Ok("File moved."));
        }

        logger.LogWarning("Move failed – item not found: {Path}", source);
        return Task.FromResult(FileExplorerOperationResult.Fail("Item not found."));
    }

    public async Task<FileExplorerOperationResult> CopyAsync(string itemId, string? destinationFolderId, CancellationToken cancellationToken = default)
    {
        var source = ResolvePath(itemId);
        var destinationFolder = ResolvePath(destinationFolderId);

        if (!Directory.Exists(destinationFolder))
        {
            logger.LogWarning("Copy failed – destination folder not found: {Path}", destinationFolder);
            return FileExplorerOperationResult.Fail("Destination folder not found.");
        }

        if (IsSameOrChild(source, destinationFolder))
        {
            logger.LogWarning("Copy rejected – circular: {Source} → {Dest}", source, destinationFolder);
            return FileExplorerOperationResult.Fail("A folder cannot be copied into itself.");
        }

        var fileName = Path.GetFileName(source);
        var target = ResolveChild(destinationFolder, fileName);
        if (Directory.Exists(target) || File.Exists(target))
        {
            target = ResolveUniqueName(destinationFolder, fileName);
        }

        if (Directory.Exists(source))
        {
            await CopyDirectoryAsync(source, target, cancellationToken);
            logger.LogInformation("Folder copied: {Source} → {Target}", source, target);
            return FileExplorerOperationResult.Ok("Folder copied.");
        }

        if (File.Exists(source))
        {
            await CopyFileAsync(source, target, cancellationToken);
            logger.LogInformation("File copied: {Source} → {Target}", source, target);
            return FileExplorerOperationResult.Ok("File copied.");
        }

        logger.LogWarning("Copy failed – item not found: {Path}", source);
        return FileExplorerOperationResult.Fail("Item not found.");
    }

    private static async Task CopyDirectoryAsync(string source, string target, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(target);

        foreach (var file in Directory.EnumerateFiles(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await CopyFileAsync(file, Path.Combine(target, Path.GetFileName(file)), cancellationToken);
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await CopyDirectoryAsync(directory, Path.Combine(target, Path.GetFileName(directory)), cancellationToken);
        }
    }

    private static async Task CopyFileAsync(string source, string target, CancellationToken cancellationToken)
    {
        const int bufferSize = 64 * 1024;
        await using var sourceStream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
        await using var destinationStream = new FileStream(target, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);
        await sourceStream.CopyToAsync(destinationStream, cancellationToken);
    }

    private string ResolveUniqueName(string parent, string fileName)
    {
        var nameOnly = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var index = 1;

        while (index < 10000)
        {
            var candidateName = index == 1 ? fileName : $"{nameOnly} ({index}){extension}";
            var candidate = ResolveChild(parent, candidateName);
            if (!File.Exists(candidate) && !Directory.Exists(candidate))
            {
                return candidate;
            }

            index++;
        }

        throw new InvalidOperationException("Could not resolve a unique name.");
    }

    public async Task<FileExplorerOperationResult> ExtractAsync(
        string itemId,
        string destinationFolderName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = ResolvePath(itemId);
            var name = CleanName(destinationFolderName);
            var parent = Path.GetDirectoryName(source) ?? _rootPath;
            var destination = ResolveChild(parent, name);
            if (File.Exists(destination) || Directory.Exists(destination))
            {
                return FileExplorerOperationResult.Fail("An item with that name already exists.");
            }

            if (!File.Exists(source) || !FileExplorerArchiveFormats.IsSupported(Path.GetFileName(source)))
            {
                return FileExplorerOperationResult.Fail("The item is not a supported archive.");
            }

            var temporary = Path.Combine(parent, $".extract-{Guid.NewGuid():N}");
            Directory.CreateDirectory(temporary);
            try
            {
                if (source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    ZipFile.ExtractToDirectory(source, temporary, overwriteFiles: false);
                }
                else
                {
                    await using var archive = File.OpenRead(source);
                    if (source.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
                        || source.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase))
                    {
                        await using var gzip = new GZipStream(archive, CompressionMode.Decompress);
                        TarFile.ExtractToDirectory(gzip, temporary, overwriteFiles: false);
                    }
                    else
                    {
                        TarFile.ExtractToDirectory(archive, temporary, overwriteFiles: false);
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();
                Directory.Move(temporary, destination);
            }
            catch
            {
                try { Directory.Delete(temporary, recursive: true); } catch { }
                throw;
            }

            logger.LogInformation("Archive extracted: {Source} → {Destination}", source, destination);
            return FileExplorerOperationResult.Ok($"Archive extracted to '{name}'.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Archive extraction failed: {ItemId}", itemId);
            return FileExplorerOperationResult.Fail(ex.Message);
        }
    }

    public Task<FileExplorerOperationResult> DeleteAsync(string itemId, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(itemId);

        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
            logger.LogInformation("Folder deleted: {Path}", path);
            return Task.FromResult(FileExplorerOperationResult.Ok("Folder deleted."));
        }

        if (File.Exists(path))
        {
            File.Delete(path);
            logger.LogInformation("File deleted: {Path}", path);
            return Task.FromResult(FileExplorerOperationResult.Ok("File deleted."));
        }

        logger.LogWarning("Delete failed – item not found: {Path}", path);
        return Task.FromResult(FileExplorerOperationResult.Fail("Item not found."));
    }

    public async Task<FileExplorerOperationResult> UploadAsync(
        string? folderId,
        IBrowserFile file,
        long maxAllowedSize,
        IProgress<long>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var folder = ResolvePath(folderId);
        var target = ResolveChild(folder, CleanName(file.Name));

        if (File.Exists(target))
        {
            logger.LogWarning("Upload rejected – file already exists: {Path}", target);
            return FileExplorerOperationResult.Fail("A file with that name already exists. Delete it first or rename the upload.");
        }

        await using var source = file.OpenReadStream(maxAllowedSize, cancellationToken);
        await using var destination = File.Create(target);
        var buffer = new byte[64 * 1024];
        long total = 0;

        while (true)
        {
            var read = await source.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                break;
            }

            await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            total += read;
            progress?.Report(total);
        }

        logger.LogInformation("File uploaded: {Path} ({Size} bytes)", target, total);
        return FileExplorerOperationResult.Ok("Upload complete.");
    }

    public Task<FileExplorerDownloadResult> DownloadAsync(string itemId, CancellationToken cancellationToken = default)
    {
        var path = ResolvePath(itemId);

        if (File.Exists(path))
        {
            var fileName = Path.GetFileName(path);
            var contentType = GetContentType(Path.GetExtension(fileName));
            return Task.FromResult(new FileExplorerDownloadResult(fileName, contentType, File.OpenRead(path)));
        }

        if (Directory.Exists(path))
        {
            var folderName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrWhiteSpace(folderName))
            {
                folderName = "folder";
            }

            var tempZip = Path.Combine(Path.GetTempPath(), $"muddy-sample-{Guid.NewGuid():N}.zip");
            ZipFile.CreateFromDirectory(path, tempZip, CompressionLevel.Fastest, includeBaseDirectory: false);

            var stream = new TempFileReadStream(tempZip);
            return Task.FromResult(new FileExplorerDownloadResult($"{folderName}.zip", "application/zip", stream));
        }

        throw new FileNotFoundException("Item not found.");
    }

    private sealed class TempFileReadStream(string tempFilePath)
        : FileStream(tempFilePath, FileMode.Open, FileAccess.Read, FileShare.Read)
    {
        private readonly string _tempFilePath = tempFilePath;

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            TryDeleteTempFile();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            TryDeleteTempFile();
        }

        private void TryDeleteTempFile()
        {
            try
            {
                if (File.Exists(_tempFilePath))
                {
                    File.Delete(_tempFilePath);
                }
            }
            catch
            {
                // Best-effort cleanup for temp archive file.
            }
        }
    }

    private IReadOnlyList<FileExplorerFolder> BuildBreadcrumbs(string relativeFolder)
    {
        var folders = new List<FileExplorerFolder>
        {
            new()
            {
                Id = EncodeId(string.Empty),
                Name = "Files",
                Path = "/"
            }
        };

        if (string.IsNullOrEmpty(relativeFolder))
        {
            return folders;
        }

        var current = string.Empty;
        foreach (var part in relativeFolder.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            current = string.IsNullOrEmpty(current) ? part : $"{current}/{part}";
            folders.Add(new FileExplorerFolder
            {
                Id = EncodeId(current),
                ParentId = EncodeNullableId(Path.GetDirectoryName(current)?.Replace('\\', '/')),
                Name = part,
                Path = "/" + current
            });
        }

        return folders;
    }

    private string ResolvePath(string? id)
    {
        _seedData.EnsureSeedData();

        var relative = DecodeId(id);
        var combined = Path.GetFullPath(Path.Combine(_rootPath, relative));

        if (!combined.StartsWith(_rootPath, StringComparison.Ordinal))
        {
            logger.LogError("Path traversal attempt detected: {Id} resolved to {Path}", id, combined);
            throw new InvalidOperationException("Invalid file path.");
        }

        return combined;
    }

    private string ResolveChild(string parent, string childName)
    {
        var combined = Path.GetFullPath(Path.Combine(parent, childName));
        if (!combined.StartsWith(_rootPath, StringComparison.Ordinal))
        {
            logger.LogError("Path traversal attempt in child resolution: {Parent}/{Child} resolved to {Path}", parent, childName, combined);
            throw new InvalidOperationException("Invalid file path.");
        }

        return combined;
    }

    private string ToRelative(string path)
    {
        var relative = Path.GetRelativePath(_rootPath, path);
        return relative == "." ? string.Empty : relative.Replace('\\', '/');
    }

    private static string? EncodeNullableId(string? relative) => relative is null ? null : EncodeId(relative);

    private static string EncodeId(string relative)
    {
        var bytes = Encoding.UTF8.GetBytes(relative);
        return Base64Url.EncodeToString(bytes);
    }

    private static string DecodeId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return string.Empty;
        }

        var bytes = Base64Url.DecodeFromChars(id);
        return Encoding.UTF8.GetString(bytes).Replace('\\', '/');
    }

    private static string CleanName(string name)
    {
        var cleaned = Path.GetFileName(name.Trim());
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new InvalidOperationException("Name is required.");
        }

        return cleaned;
    }

    private static bool IsSameOrChild(string source, string destination)
    {
        var normalizedSource = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var normalizedDestination = Path.GetFullPath(destination).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return normalizedDestination.StartsWith(normalizedSource, StringComparison.Ordinal);
    }

    private static string GetFileType(string extension) => extension.ToLowerInvariant() switch
    {
        ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" => "Image",
        ".pdf" => "PDF",
        ".md" or ".markdown" => "Markdown",
        ".txt" or ".log" => "Text",
        ".zip" or ".gz" or ".tar" or ".tgz" => "Archive",
        ".csv" or ".xlsx" => "Spreadsheet",
        ".cs" or ".razor" or ".json" or ".xml" or ".js" or ".ts" => "Code",
        _ => "File"
    };

    private static string GetContentType(string extension) => extension.ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        ".md" or ".markdown" or ".txt" or ".log" => "text/plain",
        ".csv" => "text/csv",
        ".json" => "application/json",
        ".zip" => "application/zip",
        _ => "application/octet-stream"
    };

}
