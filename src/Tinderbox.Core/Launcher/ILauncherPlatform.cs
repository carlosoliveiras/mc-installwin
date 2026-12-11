namespace Tinderbox.Core.Launcher;

/// <summary>The OS calls the launcher service needs. Windows implementation: <see cref="WindowsLauncherPlatform"/>.</summary>
internal interface ILauncherPlatform
{
    /// <summary>Installed package of this family for the current user, or null.</summary>
    StorePackage? FindStorePackage(string packageFamilyName);

    /// <summary>%ProgramFiles(x86)%\Minecraft Launcher\MinecraftLauncher.exe, or null when the folder variable is missing.</summary>
    string? LegacyLauncherPath { get; }

    bool FileExists(string path);

    /// <summary>Processes with one of these names (no ".exe").</summary>
    IReadOnlyList<RunningProcess> FindProcesses(IReadOnlyList<string> names);

    void Start(LaunchCommand command);
}

/// <param name="ExecutablePath">Absolute path of the launcher exe inside the package.</param>
/// <param name="ApplicationId">Application Id from AppxManifest.xml, used for shell:AppsFolder.</param>
internal sealed record StorePackage(string FullName, string InstallPath, string ExecutablePath, string ApplicationId, string? Version);

/// <param name="ImagePath">Full exe path, or null when the OS did not give it.</param>
internal sealed record RunningProcess(string Name, string? ImagePath);

internal sealed record LaunchCommand(string FileName, string Arguments, string? WorkingDirectory);
