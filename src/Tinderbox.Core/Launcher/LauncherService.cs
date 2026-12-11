using System.Runtime.Versioning;

namespace Tinderbox.Core.Launcher;

public sealed class LauncherService : ILauncherService
{
    /// <summary>Microsoft Store package family of the Minecraft Launcher (Java Edition).</summary>
    public const string StorePackageFamily = "Microsoft.4297127D64EC6_8wekyb3d8bbwe";

    /// <summary>Launcher process names: Store launcher (also its Chromium helpers) and legacy launcher.</summary>
    internal static readonly IReadOnlyList<string> ProcessNames = ["Minecraft", "MinecraftLauncher"];

    private readonly ILauncherPlatform _platform;
    private readonly string? _pathOverride;

    internal LauncherService(ILauncherPlatform platform, string? launcherPathOverride = null)
    {
        _platform = platform;
        _pathOverride = string.IsNullOrWhiteSpace(launcherPathOverride) ? null : launcherPathOverride;
    }

    /// <param name="launcherPathOverride">Launcher exe chosen in Settings. Ignored when the file does not exist.</param>
    [SupportedOSPlatform("windows")]
    public static LauncherService CreateForWindows(string? launcherPathOverride = null) =>
        new(new WindowsLauncherPlatform(), launcherPathOverride);

    public Task<LauncherState> GetStateAsync(CancellationToken ct) =>
        Task.Run(() => GetState(ct), ct);

    public Task StartAsync(CancellationToken ct) =>
        Task.Run(() => Start(ct), ct);

    private LauncherState GetState(CancellationToken ct)
    {
        var found = FindAll();
        ct.ThrowIfCancellationRequested();
        var installation = found.Count > 0 ? found[0].Installation : null;

        if (IsRunning(found))
        {
            return new LauncherState(LauncherStatus.Running, installation);
        }

        return installation is null
            ? new LauncherState(LauncherStatus.NotInstalled, null)
            : new LauncherState(LauncherStatus.Installed, installation);
    }

    private void Start(CancellationToken ct)
    {
        var found = FindAll();
        if (found.Count == 0)
        {
            throw new TinderboxException(
                TinderboxErrorKind.LauncherNotInstalled,
                "The Minecraft Launcher is not installed. Install it first.");
        }

        ct.ThrowIfCancellationRequested();
        if (IsRunning(found))
        {
            return;
        }

        _platform.Start(found[0].StartCommand);
    }

    /// <summary>Every launcher on this PC, preferred first: settings override, Store, legacy.</summary>
    private List<Located> FindAll()
    {
        var found = new List<Located>();
        if (_pathOverride is not null && _platform.FileExists(_pathOverride))
        {
            found.Add(FromExe(_pathOverride));
        }

        var package = _platform.FindStorePackage(StorePackageFamily);
        if (package is not null)
        {
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            found.Add(new Located(
                new LauncherInstallation(LauncherKind.Store, package.ExecutablePath, package.Version),
                package.InstallPath,
                new LaunchCommand(explorer, $"shell:AppsFolder\\{StorePackageFamily}!{package.ApplicationId}", null)));
        }

        var legacy = _platform.LegacyLauncherPath;
        if (legacy is not null && _platform.FileExists(legacy))
        {
            found.Add(FromExe(legacy));
        }

        return found;
    }

    private static Located FromExe(string exePath)
    {
        var folder = WindowsPath.DirectoryOf(exePath);
        return new Located(
            new LauncherInstallation(LauncherKind.Legacy, exePath, null),
            folder,
            new LaunchCommand(exePath, string.Empty, folder));
    }

    /// <summary>
    /// A process counts when its exe is inside the folder of any launcher found, because every launcher
    /// writes the same launcher_profiles.json. When the OS hides the path, or no launcher was found, the
    /// name alone counts: a false "running" only blocks a write, a false "closed" can lose profile edits.
    /// </summary>
    private bool IsRunning(List<Located> found)
    {
        foreach (var process in _platform.FindProcesses(ProcessNames))
        {
            if (found.Count == 0
                || process.ImagePath is null
                || found.Exists(l => WindowsPath.IsInside(process.ImagePath, l.Folder)))
            {
                return true;
            }
        }

        return false;
    }

    private sealed record Located(LauncherInstallation Installation, string Folder, LaunchCommand StartCommand);
}
