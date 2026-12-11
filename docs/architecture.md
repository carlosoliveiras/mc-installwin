# Architecture

Status: **proposed**, waiting for approval. Decisions: [`decisions/`](decisions/).

## 1. Principles

- Proportional to the problem: one desktop process, no background service, no local server.
- All Minecraft-specific logic lives in a UI-free Core library with unit tests.
- Runs as a normal user. Writes only per-user data.
- Never bundles or mirrors Mojang files, Java or the game. Downloads come from the official source at runtime.
- Never handles Microsoft account credentials or tokens. Sign-in happens only in Mojang's launcher.

## 2. Stack

| Concern | Choice | ADR |
|---|---|---|
| Runtime | .NET 10 LTS (supported until 2028-11-14) | 0002 |
| UI | Avalonia 12 + CommunityToolkit.Mvvm | 0002 |
| Install / update | Velopack, per user, channels `dev` and `stable` | 0003 |
| HTTP | `HttpClient` with one shared handler, unique User-Agent | — |
| JSON | `System.Text.Json` (`JsonNode` for `launcher_profiles.json` so unknown keys survive) | — |
| Logs | `Microsoft.Extensions.Logging` + rolling file sink | — |
| Tests | xUnit, Avalonia.Headless for view models | — |
| CI | GitHub Actions `windows-latest` | — |

## 3. Solution layout

```
src/
  McInstallWin.Core/          UI-free logic (Backend agent)
    Launcher/                 locate, install, start, running-state
    Profiles/                 launcher_profiles.json store, backups
    Fabric/                   Fabric Meta client, version JSON install
    Modrinth/                 API client, rate-limit handling
    Content/                  mod / resource pack install, remove, list
    Modpacks/                 .mrpack read, validate, staged import
    Upgrade/                  plan and apply profile upgrade
    IO/                       PathGuard, AtomicFile, Downloader (hash + host allowlist)
    Diagnostics/              environment report, log export
  McInstallWin.App/           Avalonia UI (Frontend agent)
    Views/ ViewModels/
tests/
  McInstallWin.Core.Tests/
  McInstallWin.App.Tests/
docs/
```

## 4. Core modules

| Module | Responsibility | Reference source |
|---|---|---|
| `Launcher` | Find the Store launcher by package family `Microsoft.4297127D64EC6_8wekyb3d8bbwe`. Fallback: legacy `MinecraftLauncher.exe`. Start it. Report "running" by process name + image path. Install: open the Store page, or download `MinecraftInstaller.exe` from Mojang, verify its Authenticode signature, start it | `download-launcher.py`, `launch` |
| `Profiles` | Read-modify-write `%APPDATA%\.minecraft\launcher_profiles.json`. Keep unknown keys. Refuse writes while the launcher runs. Rotating backups (5). Atomic replace | `mcmods.py:236-308` |
| `Fabric` | Game versions, stable loader, profile JSON from `meta.fabricmc.net`. Validate `id` and `inheritsFrom`. Write `versions/<id>/<id>.json` | `mcmods.py:115-125,246-256` |
| `Modrinth` | Search, versions, `version_files`, projects, dependencies. Honour `X-Ratelimit-*`. Cache per session | `mcmods.py:325-461` |
| `Content` | Resolve newest build + required dependencies. Download, verify sha512, replace older file of the same project. `options.txt` rename for packs. Remove. Install pack from a local `.zip` | `mcmods.py:372-519,677-718` |
| `Modpacks` | Validate `modrinth.index.json`, paths, hosts, size. Stage downloads and overrides, then swap. Track files in `.mc-installer-pack.json` | `mcmods.py:727-838` |
| `Upgrade` | Plan (no changes) and apply (stage → backup → move → update profile) | `mcmods.py:524-664` |
| `IO` | `PathGuard` (inside-root check, drive letters, reserved names, `:` streams, length). `AtomicFile`. `Downloader` (HTTPS only, host allowlist, sha512, temp file) | `mcmods.py:397-423,727-734` |
| `Diagnostics` | OS, launcher state, paths, free disk, recent log lines. Export as a text file. No personal data | new |

## 5. Contract between Core and App

The App uses Core only through public interfaces and immutable records. Example:

```csharp
public interface ILauncherService
{
    Task<LauncherState> GetStateAsync(CancellationToken ct);   // NotInstalled | Installed | Running
    Task StartAsync(CancellationToken ct);
    Task InstallAsync(IProgress<DownloadProgress> progress, CancellationToken ct);
}

public interface IFabricService
{
    Task<IReadOnlyList<GameVersion>> GetGameVersionsAsync(CancellationToken ct);
    Task<FabricProfile> InstallOrUpdateAsync(string gameVersion, bool withFabricApi, CancellationToken ct);
    IReadOnlyList<FabricProfile> ListProfiles();
}
```

- Errors that the user must see are `McInstallWinException` with a plain message. Other exceptions are logged and shown as a generic error with a log reference.
- Long operations take `CancellationToken` and report `IProgress<T>`.
- The Backend agent publishes the full interface set in `docs/contracts/core-api.md` before the Frontend agent binds to it.

## 6. UI (MVP)

| Screen | Content |
|---|---|
| Home | Launcher state, Install / Open launcher button, disclaimer |
| Fabric | Version list, "Also install Fabric API", Install/Update, profile list with Upgrade… and Open folder, Import modpack… |
| Mods | Target profile, search, results, installed list with remove |
| Resource packs | Same as Mods + Install from a file… |
| Settings | Launcher path override, update channel |
| Diagnostics | Environment report, open log folder, export |

A banner and disabled buttons show when the launcher runs (same rule as the reference).

## 7. Data and files

| Path | Owner | Notes |
|---|---|---|
| `%APPDATA%\.minecraft\` | Mojang launcher | We write only `launcher_profiles.json`, `versions\fabric-loader-*`, `profiles\fabric-*`, `profiles\pack-*`, `mods\`, `resourcepacks\`, `options.txt` (pack entry) |
| `%APPDATA%\.minecraft\mc-installwin-backups\` | MC InstallWin | Rotating profile backups |
| `%LOCALAPPDATA%\McInstallWin\` | Velopack | App binaries |
| `%LOCALAPPDATA%\McInstallWin\data\` | MC InstallWin | Settings, logs, download cache |

## 8. Update channels

- `dev`: builds from the `dev` branch, published as GitHub pre-releases. Opt-in in Settings.
- `stable`: only from tags on `main`, after owner approval. Never published automatically.
- Velopack checks SHA256 per package. MC InstallWin also checks the Authenticode signature of the new binaries before it applies an update.

## 9. Future Linux support (not in scope)

Core has no Windows-only types in its public API. Windows-specific code (`Launcher` locate/start, process scan) is behind interfaces. Avalonia runs on Linux. No Linux code is written now.
