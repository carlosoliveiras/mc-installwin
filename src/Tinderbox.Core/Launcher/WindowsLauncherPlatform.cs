using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Tinderbox.Core.Launcher;

[SupportedOSPlatform("windows")]
internal sealed partial class WindowsLauncherPlatform : ILauncherPlatform
{
    private const int ErrorSuccess = 0;
    private const int ErrorInsufficientBuffer = 122;
    private const uint ProcessQueryLimitedInformation = 0x1000;

    public string? LegacyLauncherPath
    {
        get
        {
            var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            return string.IsNullOrEmpty(programFilesX86)
                ? null
                : Path.Combine(programFilesX86, "Minecraft Launcher", "MinecraftLauncher.exe");
        }
    }

    public bool FileExists(string path) => File.Exists(path);

    public StorePackage? FindStorePackage(string packageFamilyName)
    {
        foreach (var fullName in GetPackageFullNames(packageFamilyName))
        {
            var installPath = GetPackagePath(fullName);
            if (installPath is null)
            {
                continue;
            }

            var manifestPath = Path.Combine(installPath, "AppxManifest.xml");
            var app = File.Exists(manifestPath)
                ? AppxManifest.FindLauncherApplication(File.ReadAllText(manifestPath))
                : null;
            if (app is null)
            {
                continue;
            }

            var exePath = Path.Combine(installPath, app.Executable);
            if (File.Exists(exePath))
            {
                return new StorePackage(fullName, installPath, exePath, app.Id, AppxManifest.VersionFromFullName(fullName));
            }
        }

        return null;
    }

    public IReadOnlyList<RunningProcess> FindProcesses(IReadOnlyList<string> names)
    {
        var result = new List<RunningProcess>();
        foreach (var name in names)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    result.Add(new RunningProcess(name, GetImagePath(process.Id)));
                }
            }
        }

        return result;
    }

    public void Start(LaunchCommand command)
    {
        var info = new ProcessStartInfo(command.FileName, command.Arguments) { UseShellExecute = false };
        if (command.WorkingDirectory is not null)
        {
            info.WorkingDirectory = command.WorkingDirectory;
        }

        try
        {
            using var _ = Process.Start(info);
        }
        catch (Win32Exception ex)
        {
            throw new TinderboxException(
                TinderboxErrorKind.General, "Windows could not start the Minecraft Launcher.", ex);
        }
    }

    private static unsafe List<string> GetPackageFullNames(string familyName)
    {
        uint count = 0;
        uint bufferLength = 0;
        var rc = GetPackagesByPackageFamily(familyName, ref count, null, ref bufferLength, null);
        if (rc != ErrorInsufficientBuffer || count == 0)
        {
            return [];
        }

        var pointers = new char*[count];
        var buffer = new char[bufferLength];
        fixed (char** pPointers = pointers)
        fixed (char* pBuffer = buffer)
        {
            rc = GetPackagesByPackageFamily(familyName, ref count, pPointers, ref bufferLength, pBuffer);
            if (rc != ErrorSuccess)
            {
                return [];
            }

            var names = new List<string>((int)count);
            for (var i = 0; i < count; i++)
            {
                names.Add(new string(pPointers[i]));
            }

            return names;
        }
    }

    private static unsafe string? GetPackagePath(string fullName)
    {
        uint length = 0;
        if (GetPackagePathByFullName(fullName, ref length, null) != ErrorInsufficientBuffer)
        {
            return null;
        }

        var buffer = new char[length];
        fixed (char* p = buffer)
        {
            return GetPackagePathByFullName(fullName, ref length, p) == ErrorSuccess
                ? new string(p)
                : null;
        }
    }

    /// <summary>Needs only PROCESS_QUERY_LIMITED_INFORMATION, so it also works for elevated processes.</summary>
    private static unsafe string? GetImagePath(int processId)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, (uint)processId);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var buffer = new char[32768];
            var size = (uint)buffer.Length;
            fixed (char* p = buffer)
            {
                return QueryFullProcessImageName(handle, 0, p, ref size) ? new string(p, 0, (int)size) : null;
            }
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int GetPackagesByPackageFamily(
        string packageFamilyName, ref uint count, char** packageFullNames, ref uint bufferLength, char* buffer);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int GetPackagePathByFullName(string packageFullName, ref uint pathLength, char* path);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryFullProcessImageName(IntPtr process, uint flags, char* exeName, ref uint size);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(IntPtr handle);
}
