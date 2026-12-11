using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Tinderbox.App.ViewModels;
using Tinderbox.Core;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App.Tests;

public class MainWindowTests
{
    private readonly FakeLauncher _launcher = new();
    private readonly FakeFabric _fabric = new();

    [AvaloniaFact]
    public void Main_window_opens_with_product_title()
    {
        var window = new MainWindow();
        window.Show();

        Assert.Equal("Tinderbox", window.Title);
        Assert.True(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task Footer_shows_the_required_disclaimer()
    {
        var (window, _) = await ShowAsync();

        Assert.Equal(
            "NOT AN OFFICIAL MINECRAFT PRODUCT. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT.",
            Find<TextBlock>(window, "Disclaimer").Text);
    }

    [AvaloniaFact]
    public async Task Not_installed_shows_status_and_disables_open()
    {
        var (window, _) = await ShowAsync();

        Assert.Equal("Not installed", Find<TextBlock>(window, "LauncherStatus").Text);
        Assert.False(Find<Button>(window, "OpenLauncherButton").IsEffectivelyEnabled);
        Assert.False(Find<Border>(window, "LauncherRunningBanner").IsVisible);
    }

    [AvaloniaFact]
    public async Task Running_launcher_shows_banner_and_disables_install()
    {
        _launcher.State = new(LauncherStatus.Running, new(LauncherKind.Store, "C:\\mc.exe", "2.31.1"));
        var (window, _) = await ShowAsync();

        Assert.True(Find<Border>(window, "LauncherRunningBanner").IsVisible);
        Assert.Equal("Running", Find<TextBlock>(window, "LauncherStatus").Text);
        Assert.False(Find<Button>(window, "InstallFabricButton").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task Installed_launcher_enables_open_and_install_and_lists_versions()
    {
        _launcher.State = new(LauncherStatus.Installed, new(LauncherKind.Legacy, "C:\\l.exe", null));
        var (window, _) = await ShowAsync();

        Assert.True(Find<Button>(window, "OpenLauncherButton").IsEffectivelyEnabled);
        Assert.True(Find<Button>(window, "InstallFabricButton").IsEffectivelyEnabled);
        Assert.Equal(2, Find<ComboBox>(window, "VersionList").ItemCount);
        Assert.False(Find<Border>(window, "LauncherRunningBanner").IsVisible);
    }

    [AvaloniaFact]
    public async Task Error_message_is_shown_in_the_window()
    {
        _launcher.State = new(LauncherStatus.Installed, new(LauncherKind.Store, "C:\\mc.exe", "1"));
        _fabric.InstallFailure = new TinderboxException("Could not reach Fabric Meta.");
        var (window, vm) = await ShowAsync();

        await vm.InstallFabricCommand.ExecuteAsync(null);

        var error = Find<TextBlock>(window, "ErrorText");
        Assert.True(error.IsVisible);
        Assert.Equal("Could not reach Fabric Meta.", error.Text);
    }

    [AvaloniaFact]
    public async Task Status_line_appears_after_install()
    {
        _launcher.State = new(LauncherStatus.Installed, new(LauncherKind.Store, "C:\\mc.exe", "1"));
        var (window, vm) = await ShowAsync();
        Assert.False(Find<TextBlock>(window, "StatusLine").IsVisible);

        await vm.InstallFabricCommand.ExecuteAsync(null);

        var status = Find<TextBlock>(window, "StatusLine");
        Assert.True(status.IsVisible);
        Assert.Equal("Fabric for 1.21.10 installed.", status.Text);
    }

    private static T Find<T>(Window window, string name)
        where T : Control =>
        window.FindControl<T>(name) ?? throw new InvalidOperationException($"No control named {name}.");

    private async Task<(MainWindow Window, MainViewModel ViewModel)> ShowAsync()
    {
        var vm = new MainViewModel(_launcher, _fabric, TimeSpan.FromHours(1));
        var window = new MainWindow(vm);
        window.Show();
        await vm.RefreshStateAsync(CancellationToken.None);
        await vm.RefreshFabricCommand.ExecuteAsync(null);
        return (window, vm);
    }
}
