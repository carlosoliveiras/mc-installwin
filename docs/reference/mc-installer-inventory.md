# Reference inventory: kz6fittycent/mc-installer

Feature inventory of the reference project, used to plan the Windows reimplementation.
Source: commit `cb53591` on `master` (2026-11-21), read through the GitHub API, and all 11 wiki pages. No code was executed. Line numbers refer to that commit.

The reference is MIT-licensed. If MC InstallWin copies code (not only ideas), keep the MIT notice.

**Labels:** [V] verified in code (file:line) · [D] README, wiki or commit message · [H] our inference

## 1. Launcher install and update (`scripts/download-launcher.py`)

- [V] GTK 3 window "Downloading Minecraft Launcher" with an "x/y" progress bar. On failure: "Download failed!…" and **Retry Download** (`:56-144`).
- [V] Endpoint `https://launcher.mojang.com/download/Minecraft.tar.gz` (`:18`). HEAD (10 s timeout) to check, streamed GET to download (`:107,162`).
- [V] `requires_update()` (`:147-171`) returns true when the launcher binary is missing or when HEAD `Last-Modified` differs from the stored `Minecraft-Launcher-Last-Modified` file. Offline (`ConnectionError`) keeps the current launcher.
- [V] `install_launcher()` (`:25-43`): extract to `minecraft-launcher.new` (`tarfile`, `filter="data"`), check the binary, remove the old folder, `os.replace`, always clean temp files. The Last-Modified file is written only after success (`:133-134`).
- [V] Exit code 0 if the binary exists, else 1 (`:184-187`).
- [V] Gaps: no hash or signature check; progress fails without content-length (`:139`); only `ConnectionError` is caught on HEAD.

## 2. Launch (`scripts/launch`, `gpu-env.sh`, desktop files)

- [V] `launch` (`:5-24`): GPU offload fix, libwayland 1.24 on `LD_LIBRARY_PATH`, `cd $SNAP_USER_DATA`, run the download check, exec the launcher. `set -e`: a failed download stops the launch.
- [V] `gpu-env.sh:57-77`: unset NVIDIA PRIME and Vulkan offload variables when only one GPU exists or the NVIDIA GPU drives the display. Unset `DRI_PRIME` when its target drives the display. Reads `/sys/class/drm`.
- [V] Desktop file: `PrefersNonDefaultGPU=true`, action "Set Up Mods" → `mc-installer.mods`.
- [V] Environment (`snapcraft.yaml:65-71`): bundled OpenJDK 25 as `JAVA_HOME`, `__GL_THREADED_OPTIMIZATIONS=0`.

## 3. Narrator, audio, microphone

- [V] `libflite1` staged plus plain-name links for the narrator (`snapcraft.yaml:113,115-123`).
- [V] Plugs: `audio-playback`, `audio-record` (manual connect), `joystick`, `removable-media` (`:51-64`).
- [D] Microphone for voice-chat mods: `snap connect mc-installer:audio-record`.
- No code-level logic.

## 4. MC Mods app (`scripts/mods.py` UI, `scripts/mcmods.py` logic)

### 4.1 General

- [V] Tabs: Fabric, Mods, Resource Packs (`mods.py:669-676`).
- [V] Every 2 s it checks if the launcher runs. While it runs: banner "Close the Minecraft launcher to install Fabric or a modpack." Install, Import and Upgrade are disabled (`mods.py:660,678,769-773,160-165`).
- [D][V] Mods and resource packs can install while the launcher runs (`install_project` has no guard).
- [V] Network work in a thread. `ModsError` shown as is. Other exceptions: "Something went wrong: …" (`mods.py:51-61`).
- [V] HTTP `User-Agent: mc-installer (github.com/kz6fittycent/mc-installer)`, timeout 30 s. Network errors: "Couldn't reach <host>…" (`mcmods.py:40-41,82-97`).
- [V] Version strings must match `^[0-9A-Za-z][0-9A-Za-z.+_-]*$` (`:53,100-103`).
- [V] Data root `$SNAP_USER_DATA/.minecraft` (`:60-79`).

### 4.2 Fabric tab

- [V] Game versions: `GET https://meta.fabricmc.net/v2/versions/game`, stable only (`:115-117`). Preselects the version of an existing Fabric profile (`mods.py:169-182`).
- [V] "Also install Fabric API" switch, on by default (`mods.py:119`).
- [V] Button "Install Fabric" / "Update Fabric". Hint to use Upgrade… when the chosen version is older than an existing profile (`mods.py:188-200`).
- [V] "Your Fabric profiles" list: name, "Minecraft X · Fabric L · N mods", Upgrade… (not for packs), "Open mods folder" (`mods.py:356-381`).
- [V] Profile detection (`mcmods.py:147,165-198`): any profile whose `lastVersionId` matches `^fabric-loader-(<loader>)-(<mc>)$`, also profiles from Fabric's own installer. Missing `gameDir` → shared `.minecraft`. Relative `gameDir` → under `.minecraft`.
- [V] "Import a Modpack…" with a `*.mrpack` filter (`mods.py:133-148,242-270`).

### 4.3 Mods and Resource Packs tabs (`BrowsePage`, `mods.py:384-648`)

- [V] "Install into" list from `game_folders()`: all Fabric profiles, plus "Minecraft (no mods)" when no Fabric profile uses the shared folder. Mods tab: Fabric folders only. The "no mods" version comes from `GET https://piston-meta.mojang.com/mc/game/version_manifest_v2.json` → `latest.release`. Offline: no version filter (`mcmods.py:210-226`).
- [V] Search (`mcmods.py:325-338`): `GET https://api.modrinth.com/v2/search?query=…&facets=…&index=relevance|downloads&limit=25`. Facets `[["project_type:<kind>"],["versions:<mc>"]]`, for mods also `["categories:fabric"],["client_side:required","client_side:optional"]`. Empty query sorts by downloads. 400 ms debounce and a generation counter drop old results (`mods.py:434,498-517`).
- [V] Installed list (`mcmods.py:372-394`): file names first, then sha1 of each `*.jar`/`*.zip`, `POST /v2/version_files {"hashes":[…],"algorithm":"sha1"}` and `GET /v2/projects?ids=[…]` for titles. Offline: file names. Remove asks for confirmation, then deletes (`mods.py:600-616`, `mcmods.py:667-674`).
- [V] Install (`install_project`, `mcmods.py:492-519`): newest build + required dependencies, download each, delete the older file of the same project, rename the `options.txt` entry for resource packs (`"file/<name>"`, tmp + replace, `:474-489`), `os.replace` into place. Toast "Installed X (with Y, Z)".
- [V] Download checks (`_download`, `:397-423`): URL must start with `https://cdn.modrinth.com/`. Filename: no `/`, no leading `.`, expected extension, sha512 required. Stream to `.download-*`, compare sha512, delete on mismatch.
- [V] "Install from a File…" (resource packs, `install_pack_file`, `:677-718`): `.zip`, no leading dot, `pack.mcmeta` at top level. Detects a pack wrapped in one extra folder and explains it. Copy to tmp + replace. Same name replaces. Dialog opens in Downloads (`mods.py:555-598`).

### 4.4 Failed-join helper (`mcmods.py:849-1085`, UI `mods.py:683-762`)

- [V] Runs when the window opens and when it returns to the front.
- [V] Reads `<gameDir>/logs/latest.log` per Fabric folder if modified in the last 3 days. The first 5 lines must contain `Loading Minecraft <mc> with Fabric Loader`. Uses the last `]: Connecting to host, port` attempt. Collects namespaces from `Registry entry (ns:…) is missing from local registry`. Failure key: sha1 of first line + failing line number + server. Handled keys are stored in `<gameDir>/.mc-installer-join-check.json` (`:857,878-931`).
- [V] `plan_join_fix` (`:1018-1053`): map namespaces to jars through `fabric.mod.json` `id`, `provides` and nested `jars` (depth 3, `:934-960`). Skip `minecraft`, `java`, `fabricloader`, `c`. Installed: offer the newest build if the filename differs. Missing: `_find_mod_by_id` (`:963-996`) tries slug `id`, `id` with `_`→`-`, and the top 4 search hits, downloads each candidate (verified) to temp and accepts it only if the jar has that mod id. Otherwise "unknown".
- [V] `apply_join_fix` (`:1056-1085`): `install_project` per mod, keeps the pack record in sync.

## 5. Fabric install: no Java, no installer jar [V]

1. `launcher_profiles.json` must exist ("Open Minecraft once and sign in first…") and the launcher must be closed (`:236-243`).
2. Loader: `GET /v2/versions/loader/{mc}`, first with `loader.stable` (`:120-125`).
3. Profile JSON: `GET /v2/versions/loader/{mc}/{loader}/profile/json`. Rejected unless `inheritsFrom == mc` and `id == "fabric-loader-{loader}-{mc}"`. Written atomically to `.minecraft/versions/<id>/<id>.json` (`:246-256,106-110`).
4. Copy `launcher_profiles.json` to `launcher_profiles.json.bak-mods` (one file, overwritten, `:275-277`).
5. Existing profile for this mc (own first, else any non-pack): change only `lastVersionId` (`:281-285`).
6. Else new profile `mc-installer-fabric-{mc}` (`-2`, `-3` if taken): `{created, icon:"Furnace", name:"Fabric {mc}", type:"custom", lastVersionId, gameDir:".../.minecraft/profiles/fabric-{mc}[-n]", lastUsed}`, timestamps `%Y-%m-%dT%H:%M:%S.000Z` (`:286-302`).
7. Create `mods/`, write atomically (`:303-304`).
8. If the switch is on: `install_project("fabric-api","mod",…)` (`:306-308`).

The launcher downloads the Fabric libraries itself.

## 6. Modpack import (.mrpack) [V] `mcmods.py:737-838`

- Index: `modrinth.index.json`, `game=="minecraft"`, `formatVersion==1`. Dependencies only `minecraft` (required) and `fabric-loader`, else "Only Fabric modpacks are supported". Versions match the version regex.
- Env: skip a file only if `env.client=="unsupported"`. Optional files are installed.
- URL: first `downloads[]` on `cdn.modrinth.com`, else fail. sha512 required.
- Path safety (`_inside`, `:727-734`): reject empty, leading `/` or `\`, any `\`. The resolved path must be strictly inside the game folder. All paths are checked before any change. Symlink overrides (mode `0o120000`) are skipped.
- Overrides: `overrides/` then `client-overrides/`. Copied on each import, not atomically. They overwrite user edits.
- Install: folder `.minecraft/profiles/pack-<slug>` (lowercase, non-alphanumerics → `-`, max 48). Fabric version JSON as in section 5, else `lastVersionId = mc`. Files with a matching sha512 are skipped.
- Update: `.mc-installer-pack.json` = `{name, version, files[]}`. Files not in the new import are deleted.
- Profile key `mc-installer-pack-<slug>`, icon `Crafting_Table`, after a `.bak-mods` copy.
- Not atomic as a whole. No zip-bomb or size limits.

## 7. Upgrade… [V] `mcmods.py:524-664`, UI `mods.py:274-352`

- Target list: Fabric game versions from newest down to the current one ("just update the mods"). Not for pack profiles (`:556-558`).
- `plan_upgrade` (no changes): latest stable loader for the target. Installed mods identified by sha1 lookup. Not on Modrinth → "stuck".
- `_resolve` (`:426-461`), breadth-first:
  - `_newest_build`: `GET /v2/project/{id}/version?game_versions=["mc"]&loaders=["fabric"]`, sort by `date_published` desc, first `release`, else newest (`:341-353`).
  - Only `required` dependencies are followed. Project id from `project_id` or `GET /v2/version/{version_id}`.
  - No build for a dependency: "X needs Y, which has no Fabric version for …". Any failure marks the mod stuck with the reason.
- Resource packs: newest build for the target, no loader filter.
- Confirm dialog: loader change, mod count, new required mods, pack updates, stuck mods and reasons, backup note, warning that worlds cannot go back.
- Re-checks that the launcher is closed before applying (`mods.py:335`).
- `apply_upgrade`: stage downloads in `<gameDir>/.upgrade-<stamp>` → install version JSON → move old jars to `<gameDir>/backup-<oldmc>-<YYYYmmdd-HHMMSS>/mods` (same version: stuck and unchanged mods stay) → move old packs → move staged files → remove staging in `finally` → update profile (`lastVersionId`, rename, re-key). If the profile is gone, it fails after files changed.

## 8. Safety summary

- Launcher-running guard: `/proc/*/cmdline` ends with `/minecraft-launcher` (`mcmods.py:128-144`). Reason: the launcher rewrites `launcher_profiles.json` when it closes.
- Atomic writes: JSON and `options.txt` via tmp + replace. Downloads via `.download-*` + replace. Launcher by folder swap.
- Backups: `launcher_profiles.json.bak-mods` (single, overwritten) and `backup-*` folders on upgrade. None for import, install or remove.
- No cross-process locks.

## 9. Portability

**Linux/snap only:** `SNAP_USER_DATA`, `/proc`, tar.gz launcher, `gpu-env.sh`, `PrefersNonDefaultGPU`, libwayland, libflite, snap plugs, bundled JAVA_HOME, GTK workarounds, `snap save/restore` in the wiki.

**Portable logic (port the behaviour):** Fabric meta, Modrinth and piston-meta calls; `launcher_profiles.json` editing; `versions/<id>/<id>.json`; `profiles/fabric-*` and `pack-*` layout; sha512 and CDN checks; mrpack parsing; upgrade and join-fix planning; `options.txt` rename; `pack.mcmeta` check.

**[H] Windows work:** path checks for drive letters, `C:` prefixes, reserved names (`CON`, `NUL`…), NTFS alternate data streams (`:`), long paths; launcher detection by process; a different launcher package; possibly another profile location for the Microsoft Store launcher.

## 10. Tests and CI

- [V] No unit tests. `mcmods.py:3` says the module is GUI-free "so it can be tested on its own".
- [V] `snap-builds.yml`: build on push/PR, snap review, upload to `candidate` on master, tag `snap-rev-N`, "Call for testing" issue, VM screenshots.
- [V] `promote-to-stable.yml`: `/promote <rev> stable` comment by owner/member, gated by the `promote-stable` environment.
- [V] `grype.yml`: source scan on push/PR, daily scan of published snaps, SARIF to the Security tab.
- [V] `security-rebuild.yml`: weekly notice check, rebuild and issue when needed.
- [V] No lint or test steps.
