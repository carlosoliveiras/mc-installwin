using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests.Launcher;

public class AppxManifestTests
{
    // Synthetic manifest in the documented AppxManifest schema, not a copy of Mojang's file.
    private const string Manifest = """
        <?xml version="1.0" encoding="utf-8"?>
        <Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10">
          <Applications>
            <Application Id="Helper" Executable="tools\helper.exe" />
            <Application Id="Minecraft" Executable="Minecraft.exe" />
          </Applications>
        </Package>
        """;

    [Fact]
    public void Picks_the_launcher_application()
    {
        Assert.Equal(new AppxManifest.Application("Minecraft", "Minecraft.exe"), AppxManifest.FindLauncherApplication(Manifest));
    }

    [Fact]
    public void Falls_back_to_the_first_application()
    {
        var xml = Manifest.Replace("""<Application Id="Minecraft" Executable="Minecraft.exe" />""", "", StringComparison.Ordinal);

        Assert.Equal("Helper", AppxManifest.FindLauncherApplication(xml)!.Id);
    }

    [Theory]
    [InlineData("""<Package><Application Id="A" Executable="..\evil.exe" /></Package>""")]
    [InlineData("""<Package><Application Id="A" Executable="C:\evil.exe" /></Package>""")]
    [InlineData("""<Package><Application Id="A" Executable="\evil.exe" /></Package>""")]
    [InlineData("""<Package><Application Id="" Executable="Minecraft.exe" /></Package>""")]
    [InlineData("""<Package><Application Id="A" /></Package>""")]
    [InlineData("not xml")]
    [InlineData("""<!DOCTYPE p [<!ENTITY x SYSTEM "file:///c:/windows/win.ini">]><Package>&x;</Package>""")]
    public void Rejects_unsafe_or_bad_manifests(string xml)
    {
        Assert.Null(AppxManifest.FindLauncherApplication(xml));
    }

    [Theory]
    [InlineData("Microsoft.4297127D64EC6_1.2.3.0_x64__8wekyb3d8bbwe", "1.2.3.0")]
    [InlineData("garbage", null)]
    public void Reads_version_from_full_name(string fullName, string? version)
    {
        Assert.Equal(version, AppxManifest.VersionFromFullName(fullName));
    }
}
