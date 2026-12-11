using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tinderbox.Core.IO;
using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Profiles;

/// <summary>
/// Read-modify-write of launcher_profiles.json as a <see cref="JsonObject"/>, so keys Tinderbox does not know survive.
/// Every save checks that the launcher is closed, keeps a rotating backup and replaces the file atomically.
/// </summary>
internal sealed class LauncherProfilesStore(string minecraftDirectory, ILauncherService launcher, TimeProvider time)
{
    public const int BackupsToKeep = 5;
    private const string BackupPrefix = "launcher_profiles-";

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        // Keep names like "Fábrica" readable; the file is never embedded in HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string FilePath => Path.Combine(minecraftDirectory, "launcher_profiles.json");

    public string BackupDirectory => Path.Combine(minecraftDirectory, "tinderbox-backups");

    public bool Exists => File.Exists(FilePath);

    /// <summary>Null when the file does not exist.</summary>
    public async Task<JsonObject?> TryLoadAsync(CancellationToken ct)
    {
        string text;
        try
        {
            text = await File.ReadAllTextAsync(FilePath, ct).ConfigureAwait(false);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }

        try
        {
            if (JsonNode.Parse(text) is JsonObject root)
            {
                // Touch every property once so duplicate keys fail here and not halfway through an edit.
                _ = root.Count;
                return root;
            }
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            throw Damaged(ex);
        }

        throw Damaged(null);
    }

    /// <summary>Throws <see cref="TinderboxErrorKind.ProfilesMissing"/> when the file does not exist.</summary>
    public async Task<JsonObject> LoadAsync(CancellationToken ct) =>
        await TryLoadAsync(ct).ConfigureAwait(false)
        ?? throw new TinderboxException(
            TinderboxErrorKind.ProfilesMissing,
            "Open the Minecraft Launcher once and sign in first, then close it and try again.");

    public async Task EnsureLauncherClosedAsync(CancellationToken ct)
    {
        var state = await launcher.GetStateAsync(ct).ConfigureAwait(false);
        if (state.Status == LauncherStatus.Running)
        {
            throw new TinderboxException(
                TinderboxErrorKind.LauncherRunning,
                "Close the Minecraft Launcher first. It overwrites profile changes made while it runs.");
        }
    }

    /// <summary>Launcher guard → backup of the current file → atomic replace.</summary>
    public async Task SaveAsync(JsonObject root, CancellationToken ct)
    {
        await EnsureLauncherClosedAsync(ct).ConfigureAwait(false);
        if (Exists)
        {
            Backup();
        }

        await AtomicFile.WriteAllTextAsync(FilePath, root.ToJsonString(WriteOptions), ct).ConfigureAwait(false);
    }

    private void Backup()
    {
        Directory.CreateDirectory(BackupDirectory);
        var now = time.GetUtcNow();
        string target;
        while (File.Exists(target = Path.Combine(BackupDirectory, $"{BackupPrefix}{now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)}.json")))
        {
            now = now.AddMilliseconds(1);
        }

        File.Copy(FilePath, target);

        // Names sort by time because the stamp is fixed-width.
        var old = Directory.GetFiles(BackupDirectory, BackupPrefix + "*.json")
            .OrderByDescending(Path.GetFileName, StringComparer.Ordinal)
            .Skip(BackupsToKeep);
        foreach (var file in old)
        {
            File.Delete(file);
        }
    }

    private TinderboxException Damaged(Exception? inner) => new(
        TinderboxErrorKind.InvalidData,
        $"{FilePath} is damaged. Open the Minecraft Launcher once so it can repair the file, then try again.",
        inner);
}
