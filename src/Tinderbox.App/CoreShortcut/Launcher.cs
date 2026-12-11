namespace Tinderbox.Core.Launcher;

// shortcut: temporary copy of core-api.md §4.1, remove when Backend 3.4 merges.
public enum LauncherKind
{
    Store,
    Legacy,
}

public enum LauncherStatus
{
    NotInstalled,
    Installed,
    Running,
}

public sealed record LauncherInstallation(LauncherKind Kind, string ExecutablePath, string? Version);

public sealed record LauncherState(LauncherStatus Status, LauncherInstallation? Installation);

public interface ILauncherService
{
    Task<LauncherState> GetStateAsync(CancellationToken ct);

    Task StartAsync(CancellationToken ct);
}
