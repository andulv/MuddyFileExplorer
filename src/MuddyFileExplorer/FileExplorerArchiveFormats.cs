namespace MuddyFileExplorer;

/// <summary>Identifies archive formats that file-explorer providers can unpack.</summary>
public static class FileExplorerArchiveFormats
{
    private static readonly string[] SupportedSuffixes = [".tar.gz", ".zip", ".tgz", ".tar"];

    public static bool IsSupported(string fileName)
        => GetSupportedSuffix(fileName) is not null;

    /// <summary>
    /// Returns the default sibling folder name used by the extract dialog. The
    /// archive suffix is removed, including compound suffixes such as .tar.gz.
    /// </summary>
    public static string GetDefaultDestinationFolderName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        var suffix = GetSupportedSuffix(name);
        var withoutSuffix = suffix is null ? Path.GetFileNameWithoutExtension(name) : name[..^suffix.Length];
        return IsSafeFolderName(withoutSuffix) ? withoutSuffix : "extracted";
    }

    private static bool IsSafeFolderName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name is "." or ".."
            || name.EndsWith(' ') || name.EndsWith('.'))
        {
            return false;
        }

        var normalized = name.TrimEnd(' ', '.');
        if (normalized.Equals(".git", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("git~1", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var nameWithoutExtension = normalized.Split('.')[0];
        return nameWithoutExtension.ToUpperInvariant() is not (
            "CON" or "PRN" or "AUX" or "NUL"
            or "COM1" or "COM2" or "COM3" or "COM4" or "COM5" or "COM6" or "COM7" or "COM8" or "COM9"
            or "LPT1" or "LPT2" or "LPT3" or "LPT4" or "LPT5" or "LPT6" or "LPT7" or "LPT8" or "LPT9");
    }

    private static string? GetSupportedSuffix(string fileName)
    {
        foreach (var suffix in SupportedSuffixes)
        {
            if (fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return suffix;
            }
        }

        return null;
    }
}
