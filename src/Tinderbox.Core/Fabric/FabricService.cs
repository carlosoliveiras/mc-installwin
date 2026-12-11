using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tinderbox.Core.IO;
using Tinderbox.Core.Profiles;

namespace Tinderbox.Core.Fabric;

/// <summary>Native port of the Fabric installer steps (reference inventory §5). No Java needed.</summary>
internal sealed class FabricService(
    FabricMetaClient meta,
    LauncherProfilesStore store,
    string minecraftDirectory,
    TimeProvider time) : IFabricService
{
    internal const string OwnProfilePrefix = "tinderbox-fabric-";

    /// <summary>Modpack profile keys: Tinderbox (4.4) and the reference project.</summary>
    private static readonly string[] PackProfilePrefixes = ["tinderbox-pack-", "mc-installer-pack-"];

    private static readonly JsonSerializerOptions VersionJsonOptions = new() { WriteIndented = true };

    public Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct) =>
        meta.GetStableGameVersionsAsync(ct);

    public async Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct)
    {
        var root = await store.TryLoadAsync(ct).ConfigureAwait(false);
        if (root?["profiles"] is not JsonObject profiles)
        {
            return [];
        }

        var result = new List<GameProfile>();
        foreach (var (key, node) in profiles)
        {
            if (node is JsonObject profile && ToGameProfile(key, profile) is { } gameProfile)
            {
                result.Add(gameProfile);
            }
        }

        return result;
    }

    public async Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion,
        bool withFabricApi,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        if (withFabricApi)
        {
            throw new TinderboxException(TinderboxErrorKind.NotSupported, "Installing Fabric API is not available yet. Install Fabric without it.");
        }

        MinecraftVersionId.EnsureSafe(gameVersion, "Minecraft version");
        using var writeLock = await MinecraftWriteLock.AcquireAsync(ct).ConfigureAwait(false);

        progress?.Report(new OperationProgress("Checking the Minecraft Launcher"));
        _ = await store.LoadAsync(ct).ConfigureAwait(false); // fail early: ProfilesMissing or damaged file
        await store.EnsureLauncherClosedAsync(ct).ConfigureAwait(false);

        progress?.Report(new OperationProgress($"Getting Fabric Loader for Minecraft {gameVersion}"));
        var loader = await meta.GetStableLoaderAsync(gameVersion, ct).ConfigureAwait(false);
        var versionJson = await meta.GetProfileJsonAsync(gameVersion, loader, ct).ConfigureAwait(false);

        // Commit point: from here the steps are short local writes, finished even if the user cancels.
        ct.ThrowIfCancellationRequested();
        var versionId = FabricVersionId.For(loader, gameVersion);
        progress?.Report(new OperationProgress($"Writing {versionId}"));
        await WriteVersionJsonAsync(versionId, versionJson).ConfigureAwait(false);

        progress?.Report(new OperationProgress("Updating the launcher profile"));
        var root = await store.LoadAsync(CancellationToken.None).ConfigureAwait(false);
        var profiles = root["profiles"] switch
        {
            JsonObject existing => existing,
            null => (JsonObject)(root["profiles"] = new JsonObject()),
            _ => throw new TinderboxException(
                TinderboxErrorKind.InvalidData,
                "launcher_profiles.json has an unexpected \"profiles\" entry. Open the Minecraft Launcher once so it can repair the file."),
        };

        var existingKey = FindProfileFor(profiles, gameVersion);
        var key = existingKey ?? NewProfile(profiles, gameVersion, versionId);
        var profile = (JsonObject)profiles[key]!;
        profile["lastVersionId"] = versionId;

        await store.SaveAsync(root, CancellationToken.None).ConfigureAwait(false);

        var gameProfile = ToGameProfile(key, profile)!;
        Directory.CreateDirectory(Path.Combine(gameProfile.GameDirectory, "mods"));
        return new FabricInstallResult(gameProfile, Created: existingKey is null);
    }

    private async Task WriteVersionJsonAsync(string versionId, JsonObject versionJson)
    {
        var folder = Path.Combine(minecraftDirectory, "versions", versionId);
        await AtomicFile.WriteAllTextAsync(
            Path.Combine(folder, versionId + ".json"),
            versionJson.ToJsonString(VersionJsonOptions),
            CancellationToken.None).ConfigureAwait(false);

        // Same as Fabric's installer: a stale jar with this name would hide the inherited game jar.
        File.Delete(Path.Combine(folder, versionId + ".jar"));
    }

    /// <summary>Profile for this game version to update: Tinderbox's own first, else any non-modpack Fabric profile.</summary>
    private static string? FindProfileFor(JsonObject profiles, string gameVersion)
    {
        string? other = null;
        foreach (var (key, node) in profiles)
        {
            if (node is not JsonObject profile
                || IsPackKey(key)
                || !FabricVersionId.TryParse(GetString(profile, "lastVersionId"), out _, out var game)
                || game != gameVersion)
            {
                continue;
            }

            if (key.StartsWith(OwnProfilePrefix, StringComparison.Ordinal))
            {
                return key;
            }

            other ??= key;
        }

        return other;
    }

    private string NewProfile(JsonObject profiles, string gameVersion, string versionId)
    {
        var suffix = "";
        for (var n = 2; profiles.ContainsKey(OwnProfilePrefix + gameVersion + suffix); n++)
        {
            suffix = "-" + n.ToString(CultureInfo.InvariantCulture);
        }

        var key = OwnProfilePrefix + gameVersion + suffix;
        var now = time.GetUtcNow().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        profiles[key] = new JsonObject
        {
            ["created"] = now,
            ["icon"] = "Furnace",
            ["name"] = $"Fabric {gameVersion}",
            ["type"] = "custom",
            ["lastVersionId"] = versionId,
            ["gameDir"] = Path.Combine(minecraftDirectory, "profiles", $"fabric-{gameVersion}{suffix}"),
            ["lastUsed"] = now,
        };
        return key;
    }

    private GameProfile? ToGameProfile(string key, JsonObject profile)
    {
        var versionId = GetString(profile, "lastVersionId");
        if (versionId is null)
        {
            return null;
        }

        var isPack = IsPackKey(key);
        string? loader = null;
        string game;
        if (FabricVersionId.TryParse(versionId, out var parsedLoader, out var parsedGame))
        {
            loader = parsedLoader;
            game = parsedGame;
        }
        else if (isPack && MinecraftVersionId.IsSafe(versionId))
        {
            game = versionId; // vanilla modpack
        }
        else
        {
            return null;
        }

        var gameDirectory = ResolveGameDirectory(GetString(profile, "gameDir"));
        return new GameProfile(
            key,
            GetString(profile, "name") is { Length: > 0 } name ? name : key,
            isPack ? ProfileKind.Modpack : ProfileKind.Fabric,
            game,
            loader,
            versionId,
            gameDirectory,
            CountMods(gameDirectory));
    }

    /// <summary>Missing gameDir = shared .minecraft; relative gameDir = under .minecraft (launcher behaviour).</summary>
    private string ResolveGameDirectory(string? gameDir) =>
        string.IsNullOrWhiteSpace(gameDir)
            ? minecraftDirectory
            : Path.GetFullPath(Path.Combine(minecraftDirectory, gameDir));

    private static int CountMods(string gameDirectory)
    {
        var mods = Path.Combine(gameDirectory, "mods");
        return Directory.Exists(mods) ? Directory.EnumerateFiles(mods, "*.jar").Count() : 0;
    }

    private static bool IsPackKey(string key) =>
        Array.Exists(PackProfilePrefixes, p => key.StartsWith(p, StringComparison.Ordinal));

    private static string? GetString(JsonObject obj, string name) =>
        obj[name] is JsonValue value && value.TryGetValue<string>(out var s) ? s : null;
}
