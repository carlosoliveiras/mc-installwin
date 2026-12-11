namespace Tinderbox.Core;

/// <summary>A Minecraft version from Fabric Meta. Ids use the new numbering too ("26.4", "26.4.1-rc-1"); never parse them as numbers.</summary>
public sealed record GameVersion(string Id, bool Stable);

public enum ProfileKind
{
    Fabric,
    Modpack,
}

/// <summary>A launcher profile that Tinderbox can manage.</summary>
/// <param name="Key">Key in launcher_profiles.json "profiles".</param>
/// <param name="LoaderVersion">Fabric loader version; null for a vanilla modpack.</param>
/// <param name="VersionId">lastVersionId, e.g. "fabric-loader-0.20.1-1.21.10".</param>
/// <param name="GameDirectory">Absolute.</param>
/// <param name="ModCount">Number of *.jar files in GameDirectory\mods.</param>
public sealed record GameProfile(
    string Key,
    string Name,
    ProfileKind Kind,
    string GameVersion,
    string? LoaderVersion,
    string VersionId,
    string GameDirectory,
    int ModCount);
