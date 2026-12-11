using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.Core;

// shortcut: stand-in until CoreServices.Create exists (Backend 3.4/3.5). Every call reports that Core is not connected.
internal sealed class UnwiredCore : ILauncherService, IFabricService
{
    private static TinderboxException NotConnected() =>
        new("The Tinderbox core is not connected in this build yet.");

    public Task<LauncherState> GetStateAsync(CancellationToken ct) => Task.FromException<LauncherState>(NotConnected());

    public Task StartAsync(CancellationToken ct) => Task.FromException(NotConnected());

    public Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct) =>
        Task.FromException<IReadOnlyList<GameVersion>>(NotConnected());

    public Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct) =>
        Task.FromException<IReadOnlyList<GameProfile>>(NotConnected());

    public Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion,
        bool withFabricApi,
        IProgress<OperationProgress>? progress,
        CancellationToken ct) =>
        Task.FromException<FabricInstallResult>(NotConnected());
}
