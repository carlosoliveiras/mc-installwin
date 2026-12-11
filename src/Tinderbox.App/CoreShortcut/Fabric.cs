namespace Tinderbox.Core.Fabric;

// shortcut: temporary copy of core-api.md §4.2, remove when Backend 3.5 merges.
// ContentInstallResult (§4.4) is reduced to a placeholder: the shell never reads it.
public sealed record ContentInstallResult;

public sealed record FabricInstallResult(GameProfile Profile, bool Created, ContentInstallResult? FabricApi);

public interface IFabricService
{
    Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct);

    Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct);

    Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion,
        bool withFabricApi,
        IProgress<OperationProgress>? progress,
        CancellationToken ct);
}
