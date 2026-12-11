using Tinderbox.Core;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App;

// shortcut: non-Windows dev stub. CoreServices.Create works on Windows only, so Linux/macOS dev runs get this.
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
