using System.Text.RegularExpressions;

namespace Tinderbox.Core.Fabric;

internal static partial class FabricVersionId
{
    /// <summary>Loader versions have no '-' (e.g. "0.20.1", "0.4.8+build.155"); game versions may ("26.4.1-rc-1").</summary>
    [GeneratedRegex(@"^fabric-loader-([0-9A-Za-z][0-9A-Za-z.+_]*)-([0-9A-Za-z][0-9A-Za-z.+_-]*)$")]
    private static partial Regex Pattern();

    public static string For(string loaderVersion, string gameVersion) => $"fabric-loader-{loaderVersion}-{gameVersion}";

    public static bool TryParse(string? versionId, out string loaderVersion, out string gameVersion)
    {
        var match = versionId is null ? Match.Empty : Pattern().Match(versionId);
        loaderVersion = match.Success ? match.Groups[1].Value : "";
        gameVersion = match.Success ? match.Groups[2].Value : "";
        return match.Success;
    }
}
