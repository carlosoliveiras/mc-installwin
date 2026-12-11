using System.Runtime.Versioning;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Http;
using Tinderbox.Core.Launcher;
using Tinderbox.Core.Profiles;

namespace Tinderbox.Core;

public sealed record CoreOptions
{
    /// <summary>App version for the HTTP User-Agent.</summary>
    public required string AppVersion { get; init; }

    /// <summary>Default: %APPDATA%\.minecraft.</summary>
    public string? MinecraftDirectory { get; init; }

    /// <summary>Launcher exe chosen in Settings. Ignored when the file does not exist.</summary>
    public string? LauncherPathOverride { get; init; }
}

/// <summary>Entry point for the App (contract §2). Create one at start-up. More services join in Phase 4.</summary>
public sealed class CoreServices : IDisposable
{
    private readonly HttpClient _http;

    private CoreServices(HttpClient http, ILauncherService launcher, IFabricService fabric)
    {
        _http = http;
        Launcher = launcher;
        Fabric = fabric;
    }

    public ILauncherService Launcher { get; }

    public IFabricService Fabric { get; }

    /// <summary>Synchronous, no I/O. Windows only for now (launcher detection).</summary>
    [SupportedOSPlatform("windows")]
    public static CoreServices Create(CoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var launcher = LauncherService.CreateForWindows(options.LauncherPathOverride);
        var minecraft = options.MinecraftDirectory
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
        var http = TinderboxHttp.CreateClient(options.AppVersion);
        var store = new LauncherProfilesStore(minecraft, launcher, TimeProvider.System);
        var fabric = new FabricService(new FabricMetaClient(http), store, minecraft, TimeProvider.System);
        return new CoreServices(http, launcher, fabric);
    }

    public void Dispose() => _http.Dispose();
}
