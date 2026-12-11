namespace Tinderbox.Core;

// shortcut: temporary copy of core-api.md §1.2/§3, remove when Backend 3.4/3.5 merge.
public sealed record OperationProgress(string Message, long Completed = 0, long? Total = null);

public sealed record GameVersion(string Id, bool Stable);

public enum ProfileKind
{
    Fabric,
    Modpack,
}

public sealed record GameProfile(
    string Key,
    string Name,
    ProfileKind Kind,
    string GameVersion,
    string? LoaderVersion,
    string VersionId,
    string GameDirectory,
    int ModCount);
