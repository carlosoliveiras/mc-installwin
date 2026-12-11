using System.Text.Json.Nodes;
using Tinderbox.Core.Launcher;
using Tinderbox.Core.Profiles;

namespace Tinderbox.Core.Tests.Profiles;

public sealed class LauncherProfilesStoreTests : IDisposable
{
    private readonly TempMinecraft _mc = new();
    private readonly FakeLauncher _launcher = new();
    private readonly FixedTime _time = new(new DateTimeOffset(2026, 12, 11, 20, 0, 0, TimeSpan.Zero));
    private readonly LauncherProfilesStore _store;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public LauncherProfilesStoreTests() => _store = new LauncherProfilesStore(_mc.Directory, _launcher, _time);

    public void Dispose() => _mc.Dispose();

    [Fact]
    public async Task Save_keeps_unknown_keys_numbers_and_text()
    {
        var root = await _store.LoadAsync(_ct);
        root["profiles"]!["a1b2c3"]!["name"] = "Mundo da Fábrica";

        await _store.SaveAsync(root, _ct);

        var text = await File.ReadAllTextAsync(_mc.ProfilesPath, _ct);
        var saved = JsonNode.Parse(text)!;
        Assert.Equal("Mundo da Fábrica", (string?)saved["profiles"]!["a1b2c3"]!["name"]);
        Assert.Equal("-Xmx4G", (string?)saved["profiles"]!["fabric-loader-1.21.10"]!["javaArgs"]);
        Assert.Equal(720, (int)saved["profiles"]!["fabric-loader-1.21.10"]!["resolution"]!["height"]!);
        Assert.Equal(3, (int)saved["version"]!);
        Assert.True((bool)saved["settings"]!["crashAssistance"]!);
        Assert.Contains("\"Fábrica\"", text, StringComparison.Ordinal);
        Assert.Contains("2.5", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_refuses_while_launcher_runs_and_changes_nothing()
    {
        var before = await File.ReadAllTextAsync(_mc.ProfilesPath, _ct);
        var root = await _store.LoadAsync(_ct);
        root["profiles"] = new JsonObject();
        _launcher.Status = LauncherStatus.Running;

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _store.SaveAsync(root, _ct));

        Assert.Equal(TinderboxErrorKind.LauncherRunning, ex.Kind);
        Assert.Equal(before, await File.ReadAllTextAsync(_mc.ProfilesPath, _ct));
        Assert.False(Directory.Exists(_mc.BackupDirectory));
    }

    [Fact]
    public async Task Backup_holds_the_previous_file()
    {
        var before = await File.ReadAllTextAsync(_mc.ProfilesPath, _ct);

        await _store.SaveAsync(new JsonObject { ["profiles"] = new JsonObject() }, _ct);

        var backup = Assert.Single(Directory.GetFiles(_mc.BackupDirectory));
        Assert.Equal("launcher_profiles-20261211-200000-000.json", Path.GetFileName(backup));
        Assert.Equal(before, await File.ReadAllTextAsync(backup, _ct));
    }

    [Fact]
    public async Task Only_the_five_newest_backups_are_kept()
    {
        for (var i = 0; i < 8; i++)
        {
            await _store.SaveAsync(new JsonObject { ["save"] = i }, _ct);
            _time.Now = _time.Now.AddMinutes(1);
        }

        var names = Directory.GetFiles(_mc.BackupDirectory).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(LauncherProfilesStore.BackupsToKeep, names.Count);
        Assert.Equal("launcher_profiles-20261211-200300-000.json", names[0]);
        Assert.Equal("launcher_profiles-20261211-200700-000.json", names[^1]);
        Assert.Equal(6, (int)JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(_mc.BackupDirectory, names[^1]!), _ct))!["save"]!);
    }

    [Fact]
    public async Task Saves_in_the_same_millisecond_keep_separate_backups()
    {
        await _store.SaveAsync(new JsonObject { ["save"] = 1 }, _ct);
        await _store.SaveAsync(new JsonObject { ["save"] = 2 }, _ct);

        Assert.Equal(
            ["launcher_profiles-20261211-200000-000.json", "launcher_profiles-20261211-200000-001.json"],
            Directory.GetFiles(_mc.BackupDirectory).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Save_leaves_no_temp_files()
    {
        await _store.SaveAsync(new JsonObject(), _ct);

        Assert.Equal(["launcher_profiles.json"], Directory.GetFiles(_mc.Directory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Missing_file_is_ProfilesMissing()
    {
        File.Delete(_mc.ProfilesPath);

        Assert.Null(await _store.TryLoadAsync(_ct));
        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _store.LoadAsync(_ct));
        Assert.Equal(TinderboxErrorKind.ProfilesMissing, ex.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("""{"profiles":{},"profiles":{}}""")]
    public async Task Damaged_file_is_InvalidData(string text)
    {
        await File.WriteAllTextAsync(_mc.ProfilesPath, text, _ct);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _store.LoadAsync(_ct));

        Assert.Equal(TinderboxErrorKind.InvalidData, ex.Kind);
    }
}
