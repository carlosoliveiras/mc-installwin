namespace Tinderbox.Core.Launcher;

/// <summary>
/// String helpers for Windows paths that behave the same on every OS, so they can be unit tested on Linux.
/// </summary>
internal static class WindowsPath
{
    private static readonly char[] Separators = ['\\', '/'];

    public static string DirectoryOf(string path)
    {
        var trimmed = path.TrimEnd(Separators);
        var index = trimmed.LastIndexOfAny(Separators);
        return index <= 0 ? string.Empty : trimmed[..index];
    }

    /// <summary>True when <paramref name="path"/> is strictly inside <paramref name="folder"/>. Case-insensitive.</summary>
    public static bool IsInside(string path, string folder)
    {
        var root = Normalize(folder);
        if (root.Length == 0)
        {
            return false;
        }

        return Normalize(path).StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string path) => path.Replace('/', '\\').TrimEnd('\\');
}
