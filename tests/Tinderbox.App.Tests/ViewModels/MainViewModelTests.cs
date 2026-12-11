using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Tinderbox.App.ViewModels;
using Tinderbox.Core;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App.Tests.ViewModels;

public class MainViewModelTests
{
    private static readonly LauncherInstallation _store = new(LauncherKind.Store, "C:\\mc.exe", "2.31.1");

    private readonly FakeLauncher _launcher = new();
    private readonly FakeFabric _fabric = new();

    private MainViewModel Create(TimeSpan? pollInterval = null) => new(_launcher, _fabric, pollInterval);

    private static async Task<MainViewModel> LoadedAsync(MainViewModel vm)
    {
        await vm.RefreshStateAsync(CancellationToken.None);
        await vm.RefreshFabricCommand.ExecuteAsync(null);
        return vm;
    }

    [AvaloniaFact]
    public async Task Shows_not_installed_and_blocks_open()
    {
        var vm = Create();
        await vm.RefreshStateAsync(CancellationToken.None);

        Assert.Equal("Not installed", vm.LauncherText);
        Assert.False(vm.OpenLauncherCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Shows_installed_with_kind_and_version_and_allows_open()
    {
        _launcher.State = new(LauncherStatus.Installed, _store);
        var vm = Create();
        await vm.RefreshStateAsync(CancellationToken.None);

        Assert.Equal("Installed (Store, 2.31.1)", vm.LauncherText);
        Assert.True(vm.OpenLauncherCommand.CanExecute(null));

        await vm.OpenLauncherCommand.ExecuteAsync(null);
        Assert.Equal(1, _launcher.StartCalls);
    }

    [AvaloniaFact]
    public async Task Legacy_launcher_has_no_version_suffix()
    {
        _launcher.State = new(LauncherStatus.Installed, new(LauncherKind.Legacy, "C:\\l.exe", null));
        var vm = Create();
        await vm.RefreshStateAsync(CancellationToken.None);

        Assert.Equal("Installed (Legacy)", vm.LauncherText);
    }

    [AvaloniaFact]
    public async Task Running_shows_banner_flag_and_blocks_install_and_open()
    {
        _launcher.State = new(LauncherStatus.Running, _store);
        var vm = await LoadedAsync(Create());

        Assert.Equal("Running", vm.LauncherText);
        Assert.True(vm.IsLauncherRunning);
        Assert.False(vm.InstallFabricCommand.CanExecute(null));
        Assert.False(vm.OpenLauncherCommand.CanExecute(null));
    }

    [AvaloniaFact]
    public async Task Polling_follows_launcher_state_changes()
    {
        var vm = Create(TimeSpan.FromMilliseconds(10));
        using var cts = new CancellationTokenSource();
        var run = vm.RunAsync(cts.Token);

        _launcher.State = new(LauncherStatus.Running, _store);
        await WaitUntilAsync(() => vm.IsLauncherRunning);
        _launcher.State = new(LauncherStatus.Installed, _store);
        await WaitUntilAsync(() => !vm.IsLauncherRunning);

        await cts.CancelAsync();
        await run;
    }

    [AvaloniaFact]
    public async Task Install_uses_selected_version_without_fabric_api_and_refreshes_profiles()
    {
        var vm = await LoadedAsync(Create());
        Assert.Equal("1.21.10", vm.SelectedGameVersion?.Id);
        vm.SelectedGameVersion = vm.GameVersions[1];

        await vm.InstallFabricCommand.ExecuteAsync(null);

        Assert.Equal([("1.21.9", false)], _fabric.InstallCalls);
        Assert.Equal("Fabric 1.21.9", Assert.Single(vm.Profiles).Name);
        Assert.Equal("Fabric for 1.21.9 installed.", vm.StatusMessage);
        Assert.False(vm.IsInstalling);
    }

    [AvaloniaFact]
    public async Task Install_reports_progress_and_blocks_a_second_run()
    {
        _fabric.InstallGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var vm = await LoadedAsync(Create());

        var install = vm.InstallFabricCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        Assert.True(vm.IsInstalling);
        Assert.Equal("Downloading loader", vm.StatusMessage);
        Assert.False(vm.IsProgressIndeterminate);
        Assert.Equal(50, vm.ProgressValue);
        Assert.Equal(100, vm.ProgressMaximum);
        Assert.False(vm.InstallFabricCommand.CanExecute(null));

        _fabric.InstallGate.SetResult();
        await install;
        Assert.False(vm.IsInstalling);
    }

    [AvaloniaFact]
    public async Task Tinderbox_exception_shows_its_message()
    {
        _fabric.InstallFailure = new TinderboxException("Open Minecraft once and sign in.");
        var vm = await LoadedAsync(Create());

        await vm.InstallFabricCommand.ExecuteAsync(null);

        Assert.Equal("Open Minecraft once and sign in.", vm.ErrorMessage);
        Assert.True(vm.HasError);
        Assert.False(vm.IsInstalling);
    }

    [AvaloniaFact]
    public async Task Cancellation_shows_nothing()
    {
        _fabric.InstallFailure = new OperationCanceledException();
        var vm = await LoadedAsync(Create());

        await vm.InstallFabricCommand.ExecuteAsync(null);

        Assert.False(vm.HasError);
        Assert.Equal(string.Empty, vm.StatusMessage);
    }

    [AvaloniaFact]
    public async Task Unexpected_exception_shows_generic_text_not_its_message()
    {
        _fabric.InstallFailure = new InvalidOperationException("secret internals");
        var vm = await LoadedAsync(Create());

        await vm.InstallFabricCommand.ExecuteAsync(null);

        Assert.Equal(MainViewModel.GenericError, vm.ErrorMessage);
    }

    [AvaloniaFact]
    public async Task Launcher_start_failure_shows_message()
    {
        _launcher.State = new(LauncherStatus.Installed, _store);
        var vm = Create();
        await vm.RefreshStateAsync(CancellationToken.None);
        _launcher.Failure = new TinderboxException("No Minecraft Launcher found.");

        await vm.OpenLauncherCommand.ExecuteAsync(null);

        Assert.Equal("No Minecraft Launcher found.", vm.ErrorMessage);
    }

    [AvaloniaFact]
    public async Task Version_list_failure_shows_message_and_keeps_install_blocked()
    {
        var failing = new FailingVersionsFabric(new TinderboxException("Could not reach Fabric Meta."));
        var vm = new MainViewModel(_launcher, failing);

        await vm.RefreshFabricCommand.ExecuteAsync(null);

        Assert.Equal("Could not reach Fabric Meta.", vm.ErrorMessage);
        Assert.Empty(vm.GameVersions);
        Assert.False(vm.InstallFabricCommand.CanExecute(null));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }
}

internal sealed class FailingVersionsFabric(Exception failure) : IFabricService
{
    public Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct) =>
        Task.FromException<IReadOnlyList<GameVersion>>(failure);

    public Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct) => throw new NotSupportedException();

    public Task<FabricInstallResult> InstallOrUpdateAsync(string gameVersion, bool withFabricApi, IProgress<OperationProgress>? progress, CancellationToken ct) =>
        throw new NotSupportedException();
}
