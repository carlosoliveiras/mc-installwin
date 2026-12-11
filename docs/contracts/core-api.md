# Core API contract (MVP)

- Status: **draft v1**, for review by PM and FE (task 3.3).
- Owner: Backend agent. Consumer: `Tinderbox.App`.
- Code: `src/Tinderbox.Core`. Each module lands in its own PR (3.4, 3.5, 4.1–4.6, 4.9). Until a module is merged, FE codes against this document with fakes.

This document is the only interface between Core and App. The App must not read or write Minecraft files, call web APIs or scan processes itself.

## 1. Rules for every API

| Topic | Rule |
|---|---|
| Shape | Public interfaces + immutable `record` types. No Avalonia, no `System.Windows`, no WinRT types in the public API. |
| Async | Every method that touches disk, network or processes returns `Task`/`Task<T>` and takes a `CancellationToken ct` as the last parameter. Only `CoreServices.Create` and the records are synchronous. |
| Threads | Services are thread-safe singletons. Call them from any thread. Core never captures the UI `SynchronizationContext`. |
| Progress | Long operations take `IProgress<OperationProgress>? progress` (may be `null`). Core calls `Report` from a thread-pool thread. Create `Progress<T>` on the UI thread so callbacks arrive there. |
| Cancellation | Cancellation before the commit point leaves no change on disk (staging is removed) and throws `OperationCanceledException`. After the commit point, Core finishes the short final step and ignores the token. The App shows nothing for `OperationCanceledException`. |
| Writes | Core serialises all writes inside `.minecraft` with one in-process lock. A second write call waits for the first. |
| Launcher guard | Operations that change `launcher_profiles.json` (Fabric install, modpack import, upgrade apply) check the launcher state first and throw `TinderboxException` with `Kind = LauncherRunning`. Mod and resource-pack install/remove are allowed while the launcher runs (same as the reference). |
| Paths | All paths in and out are absolute strings. The App never builds paths inside `.minecraft`. |
| Collections | `IReadOnlyList<T>`, never `null`. Empty list when nothing is found. |
| Nullability | Nullable reference types are on. `null` means "unknown / not available", as documented per member. |
| Time | `DateTimeOffset` in UTC. |

### 1.1 Errors

```csharp
namespace Tinderbox.Core;

public enum TinderboxErrorKind
{
    General,              // any other expected failure
    LauncherRunning,      // close the Minecraft Launcher first
    LauncherNotInstalled, // start/locate failed: no launcher found
    ProfilesMissing,      // launcher_profiles.json missing: open Minecraft once and sign in
    Network,              // host unreachable, timeout, HTTP 5xx
    RateLimited,          // Modrinth 429 after retries
    InvalidData,          // bad JSON from a server or a file (Fabric Meta, .mrpack, profiles)
    HashMismatch,         // download does not match sha512
    UnsafePath,           // path escapes its root, reserved name, too long
    NotSupported,         // e.g. Forge modpack
    DiskFull,
}

public class TinderboxException : Exception
{
    public TinderboxErrorKind Kind { get; }   // default General
    // Message: plain English, one or two sentences, safe to show as is.
}
```

- `TinderboxException`: show `Message` to the user. Use `Kind` only for special UI (for example: `LauncherRunning` → show the "close the launcher" banner, `ProfilesMissing` → show "Open launcher" button).
- `OperationCanceledException`: user cancelled. Show nothing.
- Any other exception is a bug or an unexpected system error. Core has already logged it. Show a generic error and the log folder (`IDiagnosticsService.LogDirectory`).

### 1.2 Progress

```csharp
namespace Tinderbox.Core;

/// Message: plain English for a status line ("Downloading sodium-fabric-0.6.13.jar").
/// Completed/Total: units of work (bytes or files). Total null = unknown → indeterminate bar.
public sealed record OperationProgress(string Message, long Completed = 0, long? Total = null);
```

## 2. Composition

```csharp
namespace Tinderbox.Core;

public sealed record CoreOptions
{
    /// Default: %APPDATA%\.minecraft (Environment.SpecialFolder.ApplicationData).
    public string? MinecraftDirectory { get; init; }
    /// Default: %LOCALAPPDATA%\Tinderbox\data. Settings, logs, cache.
    public string? DataDirectory { get; init; }
    /// App version for the HTTP User-Agent: "Tinderbox/<version> (github.com/carlosoliveiras/mc-installwin)".
    public required string AppVersion { get; init; }
    /// Optional. Core logs through it. Null = no logging.
    public Microsoft.Extensions.Logging.ILoggerFactory? LoggerFactory { get; init; }
}

public sealed class CoreServices : IDisposable
{
    public static CoreServices Create(CoreOptions options);   // synchronous, no I/O

    public ILauncherService Launcher { get; }
    public IFabricService Fabric { get; }
    public IModrinthService Modrinth { get; }
    public IContentService Content { get; }
    public IModpackService Modpacks { get; }
    public IUpgradeService Upgrade { get; }
    public IDiagnosticsService Diagnostics { get; }
    public ISettingsStore Settings { get; }

    public void Dispose();   // disposes the shared HttpClient
}
```

The App creates one `CoreServices` at start-up and passes the interfaces to the view models. No DI container is required; the App may register the interfaces in one if it wants.

## 3. Shared records

```csharp
namespace Tinderbox.Core;

/// A Minecraft version from Fabric Meta. Ids use the new numbering too ("26.4", "26.4.1-rc-1"); never parse them as numbers.
public sealed record GameVersion(string Id, bool Stable);

public enum ProfileKind { Fabric, Modpack }

/// A launcher profile that Tinderbox can manage.
public sealed record GameProfile(
    string Key,            // key in launcher_profiles.json "profiles"
    string Name,           // display name
    ProfileKind Kind,
    string GameVersion,    // e.g. "1.21.10"
    string? LoaderVersion, // Fabric loader, null for a vanilla modpack
    string VersionId,      // lastVersionId, e.g. "fabric-loader-0.20.1-1.21.10"
    string GameDirectory,  // absolute
    int ModCount);         // *.jar in <GameDirectory>\mods

public enum ContentKind { Mod, ResourcePack }

/// A folder that can receive mods or resource packs ("Install into" list).
public sealed record GameFolder(
    string Path,           // absolute game directory
    string DisplayName,    // "Fabric 1.21.10" or "Minecraft (no mods)"
    string? GameVersion,   // null when unknown (offline, shared folder)
    bool SupportsMods,     // true for Fabric profiles only
    string? ProfileKey);   // null for the shared "no mods" folder
```

## 4. Services

### 4.1 Launcher — `Tinderbox.Core.Launcher` (3.4, install in 4.6)

```csharp
public enum LauncherKind { Store, Legacy }
public enum LauncherStatus { NotInstalled, Installed, Running }

public sealed record LauncherInstallation(
    LauncherKind Kind,
    string ExecutablePath,
    string? Version);          // Store package version; null for legacy

public sealed record LauncherState(LauncherStatus Status, LauncherInstallation? Installation);

public enum LauncherInstallRoute { StorePage, OfficialInstaller }

public interface ILauncherService
{
    /// Cheap enough to poll every 2 s. Never throws for "not installed".
    Task<LauncherState> GetStateAsync(CancellationToken ct);

    /// Starts the launcher and returns without waiting for its window.
    /// Throws TinderboxException(LauncherNotInstalled). If already running, does nothing.
    Task StartAsync(CancellationToken ct);

    /// 4.6. StorePage: opens the Microsoft Store page (product 9PGW18NPBZV5).
    /// OfficialInstaller: downloads MinecraftInstaller.exe from launcher.mojang.com,
    /// checks its Authenticode signature, starts it. Returns when the installer has started.
    Task InstallAsync(LauncherInstallRoute route, IProgress<OperationProgress>? progress, CancellationToken ct);
}
```

- Lookup order: settings override path → Store package family `Microsoft.4297127D64EC6_8wekyb3d8bbwe` → legacy `%ProgramFiles(x86)%\Minecraft Launcher\MinecraftLauncher.exe`.
- `Running`: a process named `Minecraft` or `MinecraftLauncher` whose image path is inside a known launcher folder. When Core cannot read a process path, it counts the process as running (safe side).
- There is no change event. The App polls `GetStateAsync` (reference: every 2 s) and compares the result.

### 4.2 Fabric and profiles — `Tinderbox.Core.Fabric`, `Tinderbox.Core.Profiles` (3.5)

```csharp
public sealed record FabricInstallResult(
    GameProfile Profile,
    bool Created,                         // false = existing profile updated
    ContentInstallResult? FabricApi);     // null when withFabricApi was false

public interface IFabricService
{
    /// Stable game versions from Fabric Meta, newest first.
    Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct);

    /// All Fabric and modpack profiles in launcher_profiles.json, also those made by Fabric's own installer.
    /// Returns an empty list when the file does not exist.
    Task<IReadOnlyList<GameProfile>> ListProfilesAsync(CancellationToken ct);

    /// Installs the newest stable loader for gameVersion and creates or updates the profile.
    /// Guarded (launcher must be closed). Throws ProfilesMissing, LauncherRunning, Network, InvalidData.
    /// withFabricApi: also installs the Fabric API mod (available after 4.3).
    Task<FabricInstallResult> InstallOrUpdateAsync(
        string gameVersion, bool withFabricApi,
        IProgress<OperationProgress>? progress, CancellationToken ct);
}
```

Behaviour (reference inventory §5, with Tinderbox changes):

1. `launcher_profiles.json` must exist, the launcher must be closed.
2. Loader = first `stable` entry of `GET /v2/versions/loader/{mc}`.
3. Profile JSON from `GET /v2/versions/loader/{mc}/{loader}/profile/json`. Rejected unless `id == "fabric-loader-{loader}-{mc}"` and `inheritsFrom == mc`. Written atomically to `versions\<id>\<id>.json`.
4. Backup of `launcher_profiles.json` into `%APPDATA%\.minecraft\tinderbox-backups\` (keep 5 newest).
5. Existing profile for this `mc` (own first, else any non-modpack): only `lastVersionId` changes. Else new profile `tinderbox-fabric-{mc}` (`-2`, `-3`… if taken), name `Fabric {mc}`, icon `Furnace`, `gameDir` `.minecraft\profiles\fabric-{mc}[-n]`.
6. Unknown keys in `launcher_profiles.json` and in each profile are kept.
7. Atomic replace of `launcher_profiles.json`. Create `<gameDir>\mods`.

### 4.3 Modrinth search — `Tinderbox.Core.Modrinth` (4.2)

```csharp
public enum SearchSort { Relevance, Downloads }

public sealed record SearchQuery(
    string Text,              // empty → sorted by downloads
    ContentKind Kind,
    string? GameVersion,      // null = no version filter
    int Limit = 25);

public sealed record ProjectSummary(
    string ProjectId, string Slug, string Title, string Description,
    string Author, long Downloads, string? IconUrl);

public interface IModrinthService
{
    /// Mods: Fabric, client-side required or optional. The App debounces input (400 ms)
    /// and drops results of older queries.
    Task<IReadOnlyList<ProjectSummary>> SearchAsync(SearchQuery query, CancellationToken ct);
}
```

- Core sends the unique User-Agent, honours `X-Ratelimit-*` and retries once after the reset time. Persistent 429 → `RateLimited`.

### 4.4 Content (mods, resource packs) — `Tinderbox.Core.Content` (4.3)

```csharp
public sealed record InstalledItem(
    string FileName,
    string? ProjectId,     // null when unknown (offline or not on Modrinth)
    string? Title,         // null → show FileName
    string? VersionNumber);

public sealed record ContentInstallResult(
    InstalledItem Installed,
    IReadOnlyList<InstalledItem> Dependencies,   // required dependencies installed with it
    IReadOnlyList<string> ReplacedFiles);        // older files of the same projects that were removed

public interface IContentService
{
    /// "Install into" list. Mod: Fabric folders only. ResourcePack: Fabric folders plus "Minecraft (no mods)"
    /// when no Fabric profile uses the shared folder.
    Task<IReadOnlyList<GameFolder>> GetTargetsAsync(ContentKind kind, CancellationToken ct);

    /// Offline: file names only (ProjectId/Title null).
    Task<IReadOnlyList<InstalledItem>> ListInstalledAsync(GameFolder target, ContentKind kind, CancellationToken ct);

    /// Newest build for the folder's game version (+ fabric for mods) and its required dependencies.
    /// Verifies sha512, replaces the older file of the same project. Resource packs: renames the options.txt entry.
    Task<ContentInstallResult> InstallAsync(
        GameFolder target, ContentKind kind, string projectId,
        IProgress<OperationProgress>? progress, CancellationToken ct);

    /// Deletes one file. The App asks for confirmation before it calls this.
    Task RemoveAsync(GameFolder target, ContentKind kind, string fileName, CancellationToken ct);

    /// Local .zip with pack.mcmeta at the top level. Same file name replaces. Throws InvalidData with a
    /// hint when the pack is wrapped in one extra folder.
    Task<InstalledItem> InstallResourcePackFileAsync(GameFolder target, string zipPath, CancellationToken ct);
}
```

### 4.5 Modpacks (`.mrpack`) — `Tinderbox.Core.Modpacks` (4.4)

```csharp
public sealed record ModpackInfo(
    string Name, string VersionId, string? Summary,
    string GameVersion, string? LoaderVersion,   // LoaderVersion null = vanilla
    int FileCount, long DownloadBytes,
    GameProfile? ExistingProfile);               // set when the import updates an existing pack profile

public sealed record ModpackImportResult(
    GameProfile Profile, bool Updated,
    int FilesDownloaded, int FilesUnchanged, int FilesRemoved);

public interface IModpackService
{
    /// Opens and validates the file. Changes nothing. Throws InvalidData, NotSupported (non-Fabric loader), UnsafePath.
    Task<ModpackInfo> ReadAsync(string mrpackPath, CancellationToken ct);

    /// Guarded. Stages downloads and overrides, then swaps them in.
    Task<ModpackImportResult> ImportAsync(
        string mrpackPath, IProgress<OperationProgress>? progress, CancellationToken ct);
}
```

- Download hosts: `cdn.modrinth.com`, `github.com`, `raw.githubusercontent.com`, `gitlab.com` (HTTPS only). sha512 required. Size limits apply.

### 4.6 Upgrade — `Tinderbox.Core.Upgrade` (4.5)

```csharp
public sealed record PlannedUpdate(string Title, string? ProjectId, string? FromFile, string ToFile);
public sealed record StuckItem(string FileName, string? Title, string Reason);

public sealed record UpgradePlan(
    string ProfileKey,
    string FromGameVersion, string ToGameVersion,
    string? FromLoaderVersion, string ToLoaderVersion,
    IReadOnlyList<PlannedUpdate> Mods,
    IReadOnlyList<PlannedUpdate> NewDependencies,
    IReadOnlyList<PlannedUpdate> ResourcePacks,
    IReadOnlyList<StuckItem> Stuck);           // mods that stay unchanged, with the reason

public sealed record UpgradeResult(GameProfile Profile, string BackupDirectory);

public interface IUpgradeService
{
    /// Fabric game versions from newest down to the profile's current version. Fabric profiles only.
    Task<IReadOnlyList<GameVersion>> GetTargetVersionsAsync(string profileKey, CancellationToken ct);

    /// Network only, no change on disk.
    Task<UpgradePlan> PlanAsync(string profileKey, string targetGameVersion, CancellationToken ct);

    /// Guarded. Stage → backup old files to <gameDir>\backup-<oldmc>-<yyyyMMdd-HHmmss> → move → update profile.
    /// Throws InvalidData if the profile changed since PlanAsync.
    Task<UpgradeResult> ApplyAsync(UpgradePlan plan, IProgress<OperationProgress>? progress, CancellationToken ct);
}
```

### 4.7 Diagnostics — `Tinderbox.Core.Diagnostics` (4.9)

```csharp
public sealed record DiagnosticsReport(DateTimeOffset CreatedAt, string Text);

public interface IDiagnosticsService
{
    string LogDirectory { get; }   // absolute; the App opens it in Explorer

    /// OS version, launcher state, paths (user name replaced by %USERNAME%), free disk,
    /// last 200 log lines. No account data, no tokens.
    Task<DiagnosticsReport> CollectAsync(CancellationToken ct);

    /// Writes the report as UTF-8 text. Returns the written path.
    Task<string> ExportAsync(string destinationPath, CancellationToken ct);
}
```

### 4.8 Settings — `Tinderbox.Core.Settings` (4.9)

```csharp
public enum UpdateChannel { Stable, Dev }

public sealed record TinderboxSettings(
    string? LauncherPathOverride = null,
    UpdateChannel UpdateChannel = UpdateChannel.Stable);

public interface ISettingsStore
{
    /// Missing or unreadable file → defaults.
    Task<TinderboxSettings> LoadAsync(CancellationToken ct);

    /// Validates LauncherPathOverride (must be an existing .exe) → InvalidData.
    Task SaveAsync(TinderboxSettings settings, CancellationToken ct);
}
```

The App owns Velopack and reads `UpdateChannel` from here.

## 5. Sync / async summary

| Member | Kind |
|---|---|
| `CoreServices.Create`, `Dispose`, records, enums | sync |
| `IDiagnosticsService.LogDirectory` | sync property |
| Every other member | async, `CancellationToken` |
| Takes `IProgress<OperationProgress>` | `ILauncherService.InstallAsync`, `IFabricService.InstallOrUpdateAsync`, `IContentService.InstallAsync`, `IModpackService.ImportAsync`, `IUpgradeService.ApplyAsync` |
| Guarded (launcher must be closed) | `IFabricService.InstallOrUpdateAsync`, `IModpackService.ImportAsync`, `IUpgradeService.ApplyAsync` |

## 6. Not in the Core API

- Microsoft account sign-in, tokens, skins, game launch arguments. Mojang's launcher owns them.
- Velopack update flow (App).
- The failed-join helper (later, reference inventory §4.4).

## 7. Changing this contract

- Additive changes (new member, new optional parameter at the end, new enum value at the end): Backend PR updates this file and notes it in the PR.
- Breaking changes: a separate `docs/` PR first, reviewed by FE and PM, then the code.
- Mark each change in the PR body with **Contract change: additive | breaking**.
