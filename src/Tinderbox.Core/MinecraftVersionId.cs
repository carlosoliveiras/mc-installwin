using System.Text.RegularExpressions;

namespace Tinderbox.Core;

/// <summary>Validation for version strings that end up in URLs and folder names.</summary>
internal static partial class MinecraftVersionId
{
    /// <summary>Same rule as the reference (mcmods.py:53): no path separators, no leading dot.</summary>
    [GeneratedRegex(@"^[0-9A-Za-z][0-9A-Za-z.+_-]*$")]
    private static partial Regex SafeVersion();

    public static bool IsSafe(string? value) => value is { Length: > 0 and <= 64 } && SafeVersion().IsMatch(value);

    public static void EnsureSafe(string? value, string what)
    {
        if (!IsSafe(value))
        {
            throw new TinderboxException(TinderboxErrorKind.InvalidData, $"The {what} \"{value}\" is not a valid version.");
        }
    }
}
