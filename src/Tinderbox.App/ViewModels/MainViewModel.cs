using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tinderbox.Core;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    public const string GenericError = "Something went wrong. Please try again.";

    private static readonly TimeSpan _defaultPollInterval = TimeSpan.FromSeconds(2);

    private readonly ILauncherService _launcher;
    private readonly IFabricService _fabric;
    private readonly TimeSpan _pollInterval;

    public MainViewModel(ILauncherService launcher, IFabricService fabric, TimeSpan? pollInterval = null)
    {
        _launcher = launcher;
        _fabric = fabric;
        _pollInterval = pollInterval ?? _defaultPollInterval;
    }

    public ObservableCollection<GameVersion> GameVersions { get; } = [];

    public ObservableCollection<GameProfile> Profiles { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LauncherText), nameof(IsLauncherRunning))]
    [NotifyCanExecuteChangedFor(nameof(OpenLauncherCommand), nameof(InstallFabricCommand))]
    public partial LauncherState? State { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallFabricCommand))]
    public partial GameVersion? SelectedGameVersion { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string StatusMessage { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallFabricCommand), nameof(RefreshFabricCommand))]
    public partial bool IsInstalling { get; private set; }

    [ObservableProperty]
    public partial double ProgressValue { get; private set; }

    [ObservableProperty]
    public partial double ProgressMaximum { get; private set; } = 1;

    [ObservableProperty]
    public partial bool IsProgressIndeterminate { get; private set; } = true;

    public bool HasError => ErrorMessage.Length > 0;

    public bool IsLauncherRunning => State?.Status == LauncherStatus.Running;

    public string LauncherText => State switch
    {
        null => "Checking the Minecraft Launcher…",
        { Status: LauncherStatus.Running } => "Running",
        { Status: LauncherStatus.Installed, Installation: { } installation } => InstalledText(installation),
        { Status: LauncherStatus.Installed } => "Installed",
        _ => "Not installed",
    };

    /// <summary>Loads the Fabric data once, then polls the launcher state until <paramref name="ct"/> is cancelled.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        await RefreshStateAsync(ct);
        await LoadFabricAsync(ct);

        using var timer = new PeriodicTimer(_pollInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(ct))
            {
                await RefreshStateAsync(ct);
            }
        }
        catch (OperationCanceledException)
        {
            // The window closed: stop polling.
        }
    }

    public async Task RefreshStateAsync(CancellationToken ct)
    {
        try
        {
            State = await _launcher.GetStateAsync(ct);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private static string InstalledText(LauncherInstallation installation)
    {
        var kind = installation.Kind.ToString();
        return installation.Version is { } version ? $"Installed ({kind}, {version})" : $"Installed ({kind})";
    }

    private bool CanOpenLauncher() => State?.Status == LauncherStatus.Installed;

    private bool CanInstallFabric() => !IsInstalling && SelectedGameVersion is not null && !IsLauncherRunning;

    private bool CanRefreshFabric() => !IsInstalling;

    [RelayCommand(CanExecute = nameof(CanOpenLauncher))]
    private async Task OpenLauncherAsync()
    {
        ErrorMessage = string.Empty;
        try
        {
            await _launcher.StartAsync(CancellationToken.None);
            await RefreshStateAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    [RelayCommand(CanExecute = nameof(CanRefreshFabric))]
    private Task RefreshFabricAsync() => LoadFabricAsync(CancellationToken.None);

    [RelayCommand(CanExecute = nameof(CanInstallFabric))]
    private async Task InstallFabricAsync()
    {
        if (SelectedGameVersion is not { } version)
        {
            return;
        }

        ErrorMessage = string.Empty;
        StatusMessage = $"Installing Fabric for {version.Id}…";
        ProgressValue = 0;
        ProgressMaximum = 1;
        IsProgressIndeterminate = true;
        IsInstalling = true;
        try
        {
            // Created here, on the UI thread, so Core's reports arrive on the UI thread.
            var progress = new Progress<OperationProgress>(OnProgress);
            var result = await _fabric.InstallOrUpdateAsync(version.Id, withFabricApi: false, progress, CancellationToken.None);
            StatusMessage = result.Created
                ? $"Fabric for {version.Id} installed."
                : $"Fabric for {version.Id} updated.";
            await LoadProfilesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            StatusMessage = string.Empty;
            ShowError(ex);
        }
        finally
        {
            IsInstalling = false;
        }
    }

    private async Task LoadFabricAsync(CancellationToken ct)
    {
        try
        {
            var versions = await _fabric.GetGameVersionsAsync(ct);
            var previous = SelectedGameVersion?.Id;
            GameVersions.Clear();
            foreach (var version in versions)
            {
                GameVersions.Add(version);
            }

            SelectedGameVersion = GameVersions.FirstOrDefault(v => v.Id == previous) ?? GameVersions.FirstOrDefault();
            await LoadProfilesAsync(ct);
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private async Task LoadProfilesAsync(CancellationToken ct)
    {
        var profiles = await _fabric.ListProfilesAsync(ct);
        Profiles.Clear();
        foreach (var profile in profiles)
        {
            Profiles.Add(profile);
        }
    }

    private void OnProgress(OperationProgress progress)
    {
        StatusMessage = progress.Message;
        IsProgressIndeterminate = progress.Total is null or <= 0;
        ProgressMaximum = progress.Total is > 0 ? progress.Total.Value : 1;
        ProgressValue = progress.Completed;
    }

    // core-api.md §1.1: Message for TinderboxException, nothing for cancellation, generic text otherwise.
    private void ShowError(Exception ex)
    {
        ErrorMessage = ex switch
        {
            OperationCanceledException => ErrorMessage,
            TinderboxException => ex.Message,
            _ => GenericError,
        };
    }
}
