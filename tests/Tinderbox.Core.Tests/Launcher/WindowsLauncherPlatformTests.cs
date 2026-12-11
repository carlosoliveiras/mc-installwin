using System.Diagnostics;
using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests.Launcher;

/// <summary>Smoke tests for the Win32 calls. They run on the Windows CI runner and are skipped elsewhere.</summary>
public class WindowsLauncherPlatformTests
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact(SkipUnless = nameof(IsWindows), Skip = "Windows only")]
    public void Unknown_package_family_returns_null()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Null(new WindowsLauncherPlatform().FindStorePackage("Tinderbox.NoSuchPackage_0000000000000"));
        }
    }

    [Fact(SkipUnless = nameof(IsWindows), Skip = "Windows only")]
    public void Own_process_has_an_image_path()
    {
        if (OperatingSystem.IsWindows())
        {
            using var self = Process.GetCurrentProcess();

            var found = new WindowsLauncherPlatform().FindProcesses([self.ProcessName]);

            Assert.Contains(found, p => p.ImagePath is not null && p.ImagePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact(SkipUnless = nameof(IsWindows), Skip = "Windows only")]
    public void Legacy_path_points_to_program_files_x86()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.EndsWith(@"\Minecraft Launcher\MinecraftLauncher.exe", new WindowsLauncherPlatform().LegacyLauncherPath);
        }
    }
}
