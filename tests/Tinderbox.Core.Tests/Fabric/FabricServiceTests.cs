using System.Text.Json.Nodes;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Http;
using Tinderbox.Core.Launcher;
using Tinderbox.Core.Profiles;

namespace Tinderbox.Core.Tests.Fabric;

public sealed class FabricServiceTests : IDisposable
{
    private const string VersionId = "fabric-loader-0.20.1-1.21.10";
    private readonly TempMinecraft _mc = new();
    private readonly FakeLauncher _launcher = new();
    private readonly FakeHttp _http = FakeHttp.FabricMeta();
    private readonly HttpClient _client;
    private readonly FabricService _fabric;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public FabricServiceTests()
    {
        _client = TinderboxHttp.CreateClient("0.0.0-test", _http);
        var time = new FixedTime(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero));
        _fabric = new FabricService(
            new FabricMetaClient(_client),
            new LauncherProfilesStore(_mc.Directory, _launcher, time),
            _mc.Directory,
            time);
    }

    private string VersionJsonPath => Path.Combine(_mc.Directory, "versions", VersionId, VersionId + ".json");

    public void Dispose()
    {
        _client.Dispose();
        _mc.Dispose();
    }

    [Fact]
    public async Task Existing_fabric_profile_for_the_version_is_updated_in_place()
    {
        var result = await _fabric.InstallOrUpdateAsync("1.21.10", withFabricApi: false, progress: null, _ct);

        Assert.False(result.Created);
        Assert.Equal("fabric-loader-1.21.10", result.Profile.Key);
        Assert.Equal(VersionId, result.Profile.VersionId);
        Assert.Equal(_mc.Directory, result.Profile.GameDirectory);

        var profile = (await ReadProfilesAsync())["profiles"]!["fabric-loader-1.21.10"]!;
        Assert.Equal(VersionId, (string?)profile["lastVersionId"]);
        Assert.Equal("-Xmx4G", (string?)profile["javaArgs"]);
        Assert.Equal("2026-10-02T10:00:00.000Z", (string?)profile["lastUsed"]);
    }

    [Fact]
    public async Task Version_json_is_written_and_a_stale_jar_removed()
    {
        var folder = Path.GetDirectoryName(VersionJsonPath)!;
        Directory.CreateDirectory(folder);
        var staleJar = Path.Combine(folder, VersionId + ".jar");
        await File.WriteAllTextAsync(staleJar, "old", _ct);

        await _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct);

        var json = JsonNode.Parse(await File.ReadAllTextAsync(VersionJsonPath, _ct))!;
        Assert.Equal(VersionId, (string?)json["id"]);
        Assert.Equal("1.21.10", (string?)json["inheritsFrom"]);
        Assert.False(File.Exists(staleJar));
    }

    [Fact]
    public async Task New_profile_is_created_when_none_matches()
    {
        await RemoveProfileAsync("fabric-loader-1.21.10");

        var result = await _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct);

        Assert.True(result.Created);
        var gameDir = Path.Combine(_mc.Directory, "profiles", "fabric-1.21.10");
        Assert.Equal(
            new GameProfile("tinderbox-fabric-1.21.10", "Fabric 1.21.10", ProfileKind.Fabric, "1.21.10", "0.20.1", VersionId, gameDir, 0),
            result.Profile);
        Assert.True(Directory.Exists(Path.Combine(gameDir, "mods")));

        var profile = (await ReadProfilesAsync())["profiles"]!["tinderbox-fabric-1.21.10"]!;
        Assert.Equal("Furnace", (string?)profile["icon"]);
        Assert.Equal("custom", (string?)profile["type"]);
        Assert.Equal("2026-12-11T20:00:00.000Z", (string?)profile["created"]);
        Assert.Equal(gameDir, (string?)profile["gameDir"]);
    }

    [Fact]
    public async Task Taken_profile_key_gets_a_number()
    {
        await RemoveProfileAsync("fabric-loader-1.21.10");
        await EditProfilesAsync(p => p["tinderbox-fabric-1.21.10"] = new JsonObject { ["lastVersionId"] = "1.21.10", ["name"] = "mine" });

        var result = await _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct);

        Assert.Equal("tinderbox-fabric-1.21.10-2", result.Profile.Key);
        Assert.EndsWith("fabric-1.21.10-2", result.Profile.GameDirectory, StringComparison.Ordinal);
        Assert.Equal("mine", (string?)(await ReadProfilesAsync())["profiles"]!["tinderbox-fabric-1.21.10"]!["name"]);
    }

    [Fact]
    public async Task Own_profile_wins_over_a_foreign_one()
    {
        await EditProfilesAsync(p => p["tinderbox-fabric-1.21.10"] = new JsonObject { ["lastVersionId"] = "fabric-loader-0.18.0-1.21.10", ["name"] = "own" });

        var result = await _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct);

        Assert.Equal("tinderbox-fabric-1.21.10", result.Profile.Key);
        var profiles = (await ReadProfilesAsync())["profiles"]!;
        Assert.Equal("fabric-loader-0.19.0-1.21.10", (string?)profiles["fabric-loader-1.21.10"]!["lastVersionId"]);
    }

    [Fact]
    public async Task Modpack_profile_is_never_reused()
    {
        await RemoveProfileAsync("fabric-loader-1.21.10");
        await EditProfilesAsync(p => p["tinderbox-pack-x"] = new JsonObject { ["lastVersionId"] = "fabric-loader-0.18.0-1.21.10" });

        var result = await _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct);

        Assert.True(result.Created);
    }

    [Fact]
    public async Task Launcher_running_stops_before_any_download_or_write()
    {
        _launcher.Status = LauncherStatus.Running;
        var before = await File.ReadAllTextAsync(_mc.ProfilesPath, _ct);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct));

        Assert.Equal(TinderboxErrorKind.LauncherRunning, ex.Kind);
        Assert.Empty(_http.Requests);
        Assert.Equal(before, await File.ReadAllTextAsync(_mc.ProfilesPath, _ct));
        Assert.False(Directory.Exists(Path.Combine(_mc.Directory, "versions")));
    }

    [Fact]
    public async Task Missing_launcher_profiles_is_ProfilesMissing()
    {
        File.Delete(_mc.ProfilesPath);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct));

        Assert.Equal(TinderboxErrorKind.ProfilesMissing, ex.Kind);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Bad_version_json_changes_nothing()
    {
        _http.Json("/v2/versions/loader/1.21.10/0.20.1/profile/json", """{"id":"x","inheritsFrom":"1.21.10"}""");
        var before = await File.ReadAllTextAsync(_mc.ProfilesPath, _ct);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct));

        Assert.Equal(TinderboxErrorKind.InvalidData, ex.Kind);
        Assert.Equal(before, await File.ReadAllTextAsync(_mc.ProfilesPath, _ct));
        Assert.False(Directory.Exists(Path.Combine(_mc.Directory, "versions")));
        Assert.False(Directory.Exists(_mc.BackupDirectory));
    }

    [Fact]
    public async Task Profiles_entry_of_the_wrong_type_is_not_overwritten()
    {
        await File.WriteAllTextAsync(_mc.ProfilesPath, """{"profiles":["keep me"]}""", _ct);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _fabric.InstallOrUpdateAsync("1.21.10", false, null, _ct));

        Assert.Equal(TinderboxErrorKind.InvalidData, ex.Kind);
        Assert.Equal("""{"profiles":["keep me"]}""", await File.ReadAllTextAsync(_mc.ProfilesPath, _ct));
    }

    [Fact]
    public async Task Fabric_API_is_not_available_yet()
    {
        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _fabric.InstallOrUpdateAsync("1.21.10", true, null, _ct));

        Assert.Equal(TinderboxErrorKind.NotSupported, ex.Kind);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Cancelled_before_start_changes_nothing()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _fabric.InstallOrUpdateAsync("1.21.10", false, null, cts.Token));

        Assert.False(Directory.Exists(Path.Combine(_mc.Directory, "versions")));
    }

    [Fact]
    public async Task Progress_is_reported()
    {
        var messages = new List<string>();

        await _fabric.InstallOrUpdateAsync("1.21.10", false, new SyncProgress(p => messages.Add(p.Message)), _ct);

        Assert.Equal(
            ["Checking the Minecraft Launcher", "Getting Fabric Loader for Minecraft 1.21.10", $"Writing {VersionId}", "Updating the launcher profile"],
            messages);
    }

    [Fact]
    public async Task Profiles_are_listed_with_kind_versions_and_folders()
    {
        var modsDir = Path.Combine(_mc.Directory, "profiles", "pack-cozy", "mods");
        Directory.CreateDirectory(modsDir);
        await File.WriteAllTextAsync(Path.Combine(modsDir, "a.jar"), "", _ct);
        await File.WriteAllTextAsync(Path.Combine(modsDir, "b.jar"), "", _ct);
        await File.WriteAllTextAsync(Path.Combine(modsDir, "notes.txt"), "", _ct);

        var profiles = await _fabric.ListProfilesAsync(_ct);

        Assert.Equal(
            [
                new GameProfile("fabric-loader-1.21.10", "fabric-loader-1.21.10", ProfileKind.Fabric, "1.21.10", "0.19.0", "fabric-loader-0.19.0-1.21.10", _mc.Directory, 0),
                new GameProfile("tinderbox-pack-cozy", "Cozy Pack", ProfileKind.Modpack, "1.21.9", "0.20.1", "fabric-loader-0.20.1-1.21.9", Path.Combine(_mc.Directory, "profiles", "pack-cozy"), 2),
                new GameProfile("tinderbox-pack-vanilla", "Vanilla Pack", ProfileKind.Modpack, "1.21.9", null, "1.21.9", Path.Combine(_mc.Directory, "profiles", "pack-vanilla"), 0),
            ],
            profiles);
    }

    [Fact]
    public async Task No_launcher_profiles_lists_nothing()
    {
        File.Delete(_mc.ProfilesPath);

        Assert.Empty(await _fabric.ListProfilesAsync(_ct));
    }

    [Fact]
    public async Task Game_versions_come_from_meta()
    {
        Assert.Equal("26.4", (await _fabric.GetGameVersionsAsync(_ct))[0].Id);
    }

    private async Task<JsonNode> ReadProfilesAsync() =>
        JsonNode.Parse(await File.ReadAllTextAsync(_mc.ProfilesPath, _ct))!;

    private async Task EditProfilesAsync(Action<JsonObject> edit)
    {
        var root = await ReadProfilesAsync();
        edit((JsonObject)root["profiles"]!);
        await File.WriteAllTextAsync(_mc.ProfilesPath, root.ToJsonString(), _ct);
    }

    private Task RemoveProfileAsync(string key) => EditProfilesAsync(p => p.Remove(key));

    /// <summary>Progress&lt;T&gt; posts to the thread pool; this one reports inline so the order is exact.</summary>
    private sealed class SyncProgress(Action<OperationProgress> report) : IProgress<OperationProgress>
    {
        public void Report(OperationProgress value) => report(value);
    }
}
