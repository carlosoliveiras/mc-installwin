namespace Tinderbox.Core.Fabric;

/// <param name="Created">False when an existing profile was updated.</param>
/// <remarks>The FabricApi member of contract §4.2 is added with task 4.3 (Content).</remarks>
public sealed record FabricInstallResult(GameProfile Profile, bool Created);

public interface IFabricService
{
    /// <summary>Stable game versions from Fabric Meta, newest first.</summary>
    Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct);

    /// <summary>Fabric and modpack profiles in launcher_profiles.json. Empty when the file does not exist.</summary>
    Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct);

    /// <summary>
    /// Installs the newest stable loader for <paramref name="gameVersion"/> and creates or updates its profile.
    /// The launcher must be closed. Throws <see cref="TinderboxException"/> (ProfilesMissing, LauncherRunning,
    /// Network, InvalidData, NotSupported).
    /// </summary>
    /// <param name="withFabricApi">Not available before task 4.3; true throws NotSupported and changes nothing.</param>
    Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion,
        bool withFabricApi,
        IProgress<OperationProgress>? progress,
        CancellationToken ct);
}
