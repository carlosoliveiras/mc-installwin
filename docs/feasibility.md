# Feasibility

Date: 2026-12-11. Inputs: [`research.md`](research.md), [`reference/mc-installer-inventory.md`](reference/mc-installer-inventory.md).

**Status of evidence:** this assessment comes from documentation, source code and HTTP checks. No test ran on Windows hardware yet. The proof of concept (Phase 3) must confirm every item marked "PoC".

## 1. Goal

MC InstallWin is the Windows counterpart of `kz6fittycent/mc-installer`:

1. Install, update and start the **official** Minecraft Launcher (Java Edition). The player signs in with a Microsoft account inside Mojang's launcher.
2. Provide a mod manager: Fabric profiles, Modrinth mods and resource packs, `.mrpack` modpack import, profile upgrade to a new Minecraft version.

The Android/Bedrock route from the first brief was evaluated and not selected (`research.md` section 2).

## 2. Verdict

**Feasible, with low technical risk.** Every core function of the reference has a documented Windows path. The reference logic is portable (HTTP APIs, JSON files, hashes). The Linux-only parts (snap, `/proc`, GTK, tar.gz launcher, GPU variables) have direct Windows replacements.

| Area | Feasible | Main risk | Evidence |
|---|---|---|---|
| Get the official launcher | ✓ | Installer is interactive. Store login may be required | **[V]** public Mojang URLs and Store ID |
| Detect launcher install and process | ✓ | Store AUMID only community-sourced | **[V]** package family, process name from Mojang logs |
| Start the launcher | ✓ | Same as above | **[C]** `shell:AppsFolder` — PoC |
| Install Fabric without Java | ✓ | Meta API changes | **[V]** Fabric installer source |
| Edit `launcher_profiles.json` safely | ✓ | Launcher overwrites edits while it runs | **[C]** — guard required, PoC |
| Modrinth search, install, dependencies | ✓ | Rate limit 300/min, User-Agent policy | **[V]** API tested |
| `.mrpack` import | ✓ | Path attacks, long paths | **[D]** format spec |
| Profile upgrade | ✓ | Mods without a build for the target | **[V]** reference logic |
| Per-user install, no admin | ✓ | SmartScreen without signing | **[D]** Velopack, Microsoft docs |
| Auto-update of MC InstallWin | ✓ | Feed has no signature of its own | **[D]** Velopack SHA256 — add Authenticode check |

## 3. What changes compared with the reference

| Reference (Linux) | MC InstallWin (Windows) |
|---|---|
| Downloads `Minecraft.tar.gz` and runs it from the snap folder | Detects the Store launcher. If missing: opens the Microsoft Store page or downloads `MinecraftInstaller.exe` from Mojang and starts it. The Store updates the launcher afterwards |
| `Last-Modified` check on each start | Not needed for the Store launcher. Kept only for the installer download cache |
| `/proc` scan for `minecraft-launcher` | Process scan for `Minecraft.exe` / `MinecraftLauncher.exe` with image path check |
| `$SNAP_USER_DATA/.minecraft` | `%APPDATA%\.minecraft` from `Environment.SpecialFolder.ApplicationData` |
| Bundled OpenJDK | None. The launcher brings its own Java |
| GPU and Wayland workarounds | None. Windows has a per-app GPU preference |
| Path checks for `/` | Also drive letters, `C:` prefixes, reserved names (`CON`, `NUL`…), `:` streams, path length |
| Only `cdn.modrinth.com` for packs | The 4 hosts allowed by the `.mrpack` spec |
| No tests | Unit tests for Core logic from the start |
| snapd channels | Velopack channels (`dev`, `stable`) on GitHub Releases |

## 4. Improvements over the reference (proposed)

- Rotating backups of `launcher_profiles.json` (keep 5) instead of one overwritten file.
- Staged, atomic modpack import (the reference updates in place).
- Size limits for `.mrpack` archives (the reference has none).
- Respect Modrinth `X-Ratelimit-*` headers.
- Structured logs and a diagnostics export.

## 5. Risks

| # | Risk | Impact | Mitigation |
|---|---|---|---|
| R1 | **Product name.** Usage Guidelines forbid names "confusingly similar" to Minecraft. "MC" can be read that way | Takedown request, rename after release | Decide the name before the first public build. Use the required disclaimer |
| R2 | Launcher overwrites `launcher_profiles.json` while it runs | Lost profiles | Block profile edits while the launcher runs. Backups. Read-modify-write that keeps unknown keys |
| R3 | Store/GDK launcher layout changes | Detection or start fails | Resolve the package by family name at runtime. Fallback to legacy paths. Clear error and manual path setting |
| R4 | SmartScreen and antivirus false positives | Users cannot install | Authenticode signing (SignPath Foundation or Azure Artifact Signing). Submit false positives to vendors |
| R5 | Modrinth API terms or rate limit | Blocked requests | Unique User-Agent, cache, back off on `X-Ratelimit-Remaining` |
| R6 | **No Windows test machine is available to the agents.** This computer runs Linux | PoC and UI cannot be validated by the agents | Owner tests on Windows, or a Windows VM. CI on `windows-latest` covers Core logic only |
| R7 | Long paths in modpacks | Install failure | Check path length before any change. Clear error |

## 6. Proof of concept (Phase 3)

Run on Windows 10 and Windows 11, x64, as a normal user.

| # | Test | Pass condition |
|---|---|---|
| P1 | Detect Store launcher installed / not installed | Correct state on both machines |
| P2 | Install path when missing | Store page or official installer opens. Launcher installs |
| P3 | Start the launcher from MC InstallWin | Launcher window opens |
| P4 | Detect launcher running / closed | State changes within 2 s |
| P5 | Install Fabric for one game version (no Java on the system) | Profile appears in the launcher. Game starts with Fabric |
| P6 | Install Fabric API + one Modrinth mod | Mod is loaded in game (mod list) |
| P7 | Import one `.mrpack` | Game starts with the pack |
| P8 | Upgrade a profile to a newer version | Mods updated, backup folder present, game starts |
| P9 | Launcher open during profile edit | Edit is refused with a clear message |
| P10 | Resource usage | Idle MC InstallWin < 150 MB RAM, near 0 % CPU (target, to measure) |

The PoC is approved only when P1–P9 pass on both Windows versions.

## 7. Decisions needed from the project owner

1. **Product name** (R1). Keep "MC InstallWin" or choose a distinctive name.
2. **Licence** of MC InstallWin. Recommendation: MIT (same as the reference).
3. **Windows test machine** for the PoC (R6).
4. **Code signing** route: SignPath Foundation (free for OSS, shows "SignPath Foundation") or Azure Artifact Signing (USD 9.99/month, US/Canada individuals only).
5. **MVP scope:** the failed-join helper (reference inventory section 4.4) is proposed for after the MVP.
