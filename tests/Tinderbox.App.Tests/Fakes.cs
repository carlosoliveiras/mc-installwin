using Tinderbox.Core;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App.Tests;

internal sealed class FakeLauncher : ILauncherService
{
    public LauncherState State { get; set; } = new(LauncherStatus.NotInstalled, null);

    public Exception? Failure { get; set; }

    public int StartCalls { get; private set; }

    public Task<LauncherState> GetStateAsync(CancellationToken ct) =>
        Failure is null ? Task.FromResult(State) : Task.FromException<LauncherState>(Failure);

    public Task StartAsync(CancellationToken ct)
    {
        StartCalls++;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }
}

internal sealed class FakeFabric : IFabricService
{
    public IReadOnlyList<GameVersion> Versions { get; set; } = [new("1.21.10", true), new("1.21.9", true)];

    public IReadOnlyList<GameProfile> Profiles { get; set; } = [];

    public Exception? InstallFailure { get; set; }

    public TaskCompletionSource? InstallGate { get; set; }

    public List<(string Version, bool WithApi)> InstallCalls { get; } = [];

    public Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct) => Task.FromResult(Versions);

    public Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct) => Task.FromResult(Profiles);

    public async Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion,
        bool withFabricApi,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        InstallCalls.Add((gameVersion, withFabricApi));
        progress?.Report(new OperationProgress("Downloading loader", 50, 100));
        if (InstallGate is not null)
        {
            await InstallGate.Task;
        }

        if (InstallFailure is not null)
        {
            throw InstallFailure;
        }

        var profile = Profile(gameVersion);
        Profiles = [profile];
        return new FabricInstallResult(profile, Created: true, FabricApi: null);
    }

    public static GameProfile Profile(string gameVersion) =>
        new($"tinderbox-fabric-{gameVersion}", $"Fabric {gameVersion}", ProfileKind.Fabric, gameVersion, "0.17.0", $"fabric-loader-0.17.0-{gameVersion}", "C:\\mc", 3);
}
