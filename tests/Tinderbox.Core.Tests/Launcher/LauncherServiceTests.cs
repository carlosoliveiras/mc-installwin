using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests.Launcher;

public class LauncherServiceTests
{
    private const string Legacy = @"C:\Program Files (x86)\Minecraft Launcher\MinecraftLauncher.exe";
    private readonly FakeLauncherPlatform _platform = new();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Nothing_installed_is_NotInstalled()
    {
        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(new LauncherState(LauncherStatus.NotInstalled, null), state);
    }

    [Fact]
    public async Task Store_package_is_found_by_family()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage("1.2.3.0");

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal("Microsoft.4297127D64EC6_8wekyb3d8bbwe", _platform.RequestedFamily);
        Assert.Equal(LauncherStatus.Installed, state.Status);
        Assert.Equal(LauncherKind.Store, state.Installation!.Kind);
        Assert.Equal(_platform.Package.ExecutablePath, state.Installation.ExecutablePath);
        Assert.Equal("1.2.3.0", state.Installation.Version);
    }

    [Fact]
    public async Task Store_wins_over_legacy()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.ExistingFiles.Add(Legacy);

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherKind.Store, state.Installation!.Kind);
    }

    [Fact]
    public async Task Legacy_launcher_is_the_fallback()
    {
        _platform.ExistingFiles.Add(Legacy);

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(new LauncherState(LauncherStatus.Installed, new LauncherInstallation(LauncherKind.Legacy, Legacy, null)), state);
    }

    [Fact]
    public async Task Legacy_path_unknown_is_NotInstalled()
    {
        _platform.LegacyLauncherPath = null;

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherStatus.NotInstalled, state.Status);
    }

    [Fact]
    public async Task Existing_override_wins()
    {
        const string custom = @"D:\Games\Launcher\MinecraftLauncher.exe";
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.ExistingFiles.Add(custom);

        var state = await new LauncherService(_platform, custom).GetStateAsync(_ct);

        Assert.Equal(custom, state.Installation!.ExecutablePath);
    }

    [Fact]
    public async Task Missing_override_is_ignored()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();

        var state = await new LauncherService(_platform, @"D:\gone\MinecraftLauncher.exe").GetStateAsync(_ct);

        Assert.Equal(LauncherKind.Store, state.Installation!.Kind);
    }

    [Theory]
    [InlineData("Minecraft", @"C:\Program Files\WindowsApps\Microsoft.4297127D64EC6_1.2.3.0_x64__8wekyb3d8bbwe\Minecraft.exe")]
    [InlineData("Minecraft", @"c:\program files\windowsapps\MICROSOFT.4297127D64EC6_1.2.3.0_X64__8WEKYB3D8BBWE\x\Minecraft.exe")]
    [InlineData("Minecraft", null)]
    public async Task Store_launcher_process_is_Running(string name, string? imagePath)
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.Processes.Add(new RunningProcess(name, imagePath));

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherStatus.Running, state.Status);
        Assert.Equal(LauncherKind.Store, state.Installation!.Kind);
    }

    [Theory]
    [InlineData(@"C:\Users\me\Downloads\Minecraft.exe")]
    [InlineData(@"C:\Program Files\WindowsApps\Microsoft.4297127D64EC6_1.2.3.0_x64__8wekyb3d8bbwe2\Minecraft.exe")]
    public async Task Same_name_from_another_folder_is_not_Running(string imagePath)
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.Processes.Add(new RunningProcess("Minecraft", imagePath));

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherStatus.Installed, state.Status);
    }

    [Fact]
    public async Task Legacy_process_is_Running()
    {
        _platform.ExistingFiles.Add(Legacy);
        _platform.Processes.Add(new RunningProcess("MinecraftLauncher", Legacy));

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherStatus.Running, state.Status);
    }

    [Fact]
    public async Task Legacy_process_counts_when_Store_launcher_is_preferred()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.ExistingFiles.Add(Legacy);
        _platform.Processes.Add(new RunningProcess("MinecraftLauncher", Legacy));

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(LauncherStatus.Running, state.Status);
        Assert.Equal(LauncherKind.Store, state.Installation!.Kind);
    }

    [Fact]
    public async Task Launcher_process_without_known_install_counts_as_Running()
    {
        _platform.Processes.Add(new RunningProcess("MinecraftLauncher", @"E:\Portable\MinecraftLauncher.exe"));

        var state = await new LauncherService(_platform).GetStateAsync(_ct);

        Assert.Equal(new LauncherState(LauncherStatus.Running, null), state);
    }

    [Fact]
    public async Task Start_store_launcher_through_AppsFolder()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage() with { ApplicationId = "Minecraft" };

        await new LauncherService(_platform).StartAsync(_ct);

        var command = Assert.Single(_platform.Started);
        Assert.EndsWith("explorer.exe", command.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(@"shell:AppsFolder\Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft", command.Arguments);
    }

    [Fact]
    public async Task Start_legacy_launcher_runs_the_exe_in_its_folder()
    {
        _platform.ExistingFiles.Add(Legacy);

        await new LauncherService(_platform).StartAsync(_ct);

        Assert.Equal(new LaunchCommand(Legacy, "", @"C:\Program Files (x86)\Minecraft Launcher"), Assert.Single(_platform.Started));
    }

    [Fact]
    public async Task Start_does_nothing_when_already_running()
    {
        _platform.Package = FakeLauncherPlatform.StorePackage();
        _platform.Processes.Add(new RunningProcess("Minecraft", _platform.Package.ExecutablePath));

        await new LauncherService(_platform).StartAsync(_ct);

        Assert.Empty(_platform.Started);
    }

    [Fact]
    public async Task Start_without_launcher_throws_NotInstalled()
    {
        var ex = await Assert.ThrowsAsync<TinderboxException>(() => new LauncherService(_platform).StartAsync(_ct));

        Assert.Equal(TinderboxErrorKind.LauncherNotInstalled, ex.Kind);
        Assert.Empty(_platform.Started);
    }
}
