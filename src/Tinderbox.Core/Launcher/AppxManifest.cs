using System.Xml;
using System.Xml.Linq;

namespace Tinderbox.Core.Launcher;

internal static class AppxManifest
{
    internal sealed record Application(string Id, string Executable);

    private static readonly string[] LauncherExecutables = ["Minecraft.exe", "MinecraftLauncher.exe"];

    /// <summary>
    /// The launcher entry of an AppxManifest.xml: the Application whose exe is a known launcher name,
    /// else the first Application with an Id and an Executable. Null when there is none or the XML is bad.
    /// </summary>
    public static Application? FindLauncherApplication(string manifestXml)
    {
        XDocument doc;
        try
        {
            // DTDs are prohibited by default in XDocument.Parse (no external entities).
            doc = XDocument.Parse(manifestXml);
        }
        catch (XmlException)
        {
            return null;
        }

        var apps = doc.Descendants()
            .Where(e => e.Name.LocalName == "Application")
            .Select(e => new Application((string?)e.Attribute("Id") ?? "", (string?)e.Attribute("Executable") ?? ""))
            .Where(a => a.Id.Length > 0 && IsSafeRelativeExe(a.Executable))
            .ToList();

        return apps.FirstOrDefault(a => LauncherExecutables.Contains(FileName(a.Executable), StringComparer.OrdinalIgnoreCase))
            ?? apps.FirstOrDefault();
    }

    /// <summary>"Name_Version_Arch_ResourceId_PublisherId" → "Version".</summary>
    public static string? VersionFromFullName(string packageFullName)
    {
        var parts = packageFullName.Split('_');
        return parts.Length >= 5 && parts[1].Length > 0 ? parts[1] : null;
    }

    private static bool IsSafeRelativeExe(string exe) =>
        exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
        && !exe.Contains("..", StringComparison.Ordinal)
        && !exe.Contains(':', StringComparison.Ordinal)
        && !exe.StartsWith('\\')
        && !exe.StartsWith('/');

    private static string FileName(string path)
    {
        var index = path.LastIndexOfAny(['\\', '/']);
        return index < 0 ? path : path[(index + 1)..];
    }
}
