namespace Tinderbox.Core.Launcher;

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

/// <param name="Version">Store package version; null for the legacy launcher or a path override.</param>
public sealed record LauncherInstallation(LauncherKind Kind, string ExecutablePath, string? Version);

/// <param name="Installation">Null when no launcher was found. Status can still be Running then.</param>
public sealed record LauncherState(LauncherStatus Status, LauncherInstallation? Installation);

public interface ILauncherService
{
    /// <summary>Cheap enough to poll every 2 s. Never throws for "not installed".</summary>
    Task<LauncherState> GetStateAsync(CancellationToken ct);

    /// <summary>
    /// Starts the launcher and returns without waiting for its window. Does nothing if it already runs.
    /// Throws <see cref="TinderboxException"/> with <see cref="TinderboxErrorKind.LauncherNotInstalled"/>.
    /// </summary>
    Task StartAsync(CancellationToken ct);
}
