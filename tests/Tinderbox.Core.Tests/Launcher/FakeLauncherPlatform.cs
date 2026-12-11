using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests.Launcher;

internal sealed class FakeLauncherPlatform : ILauncherPlatform
{
    public StorePackage? Package { get; set; }

    public string? LegacyLauncherPath { get; set; } = @"C:\Program Files (x86)\Minecraft Launcher\MinecraftLauncher.exe";

    public HashSet<string> ExistingFiles { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<RunningProcess> Processes { get; } = [];

    public List<LaunchCommand> Started { get; } = [];

    public string? RequestedFamily { get; private set; }

    public StorePackage? FindStorePackage(string packageFamilyName)
    {
        RequestedFamily = packageFamilyName;
        return Package;
    }

    public bool FileExists(string path) => ExistingFiles.Contains(path);

    public IReadOnlyList<RunningProcess> FindProcesses(IReadOnlyList<string> names) =>
        Processes.Where(p => names.Contains(p.Name)).ToList();

    public void Start(LaunchCommand command) => Started.Add(command);

    public static StorePackage StorePackage(string version = "1.2.3.0")
    {
        var full = $"Microsoft.4297127D64EC6_{version}_x64__8wekyb3d8bbwe";
        var dir = $@"C:\Program Files\WindowsApps\{full}";
        return new StorePackage(full, dir, dir + @"\Minecraft.exe", "Minecraft", version);
    }
}
