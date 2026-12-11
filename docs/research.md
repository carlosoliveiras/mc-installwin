# Research

> Tinderbox was called "MC InstallWin" during the first research phase.

Phase 1 research for Tinderbox. Date of research: 2026-12-11.

**Evidence labels used in this document**

| Label | Meaning |
|---|---|
| **[V]** | Verified fact. A source URL or file path is given. |
| **[D]** | Documentation claim. Stated by official or project docs, not tested by us. |
| **[C]** | Community report. Forum, issue tracker or blog. Not tested by us. |
| **[H]** | Hypothesis. Our technical judgment. Must be tested. |

No claim in this document comes from a test on Windows hardware. All tests are planned for the proof of concept (see `docs/feasibility.md`).

**Project goal (decided by the project owner on 2026-12-11):** follow the reference project. Tinderbox is the Windows counterpart of `kz6fittycent/mc-installer`. It installs and starts the official Minecraft Launcher (Java Edition) and provides a mod manager (Fabric, Modrinth mods and resource packs, `.mrpack` modpacks, profile upgrade). The Android/Bedrock route (section 2) and the Android-specific parts of sections 4 and 5 are kept as a record of the evaluation only.

## Contents

1. [Reference project: kz6fittycent/mc-installer](#1-reference-project-kz6fittycentmc-installer) — full inventory in [`reference/mc-installer-inventory.md`](reference/mc-installer-inventory.md)
2. [Android execution options on Windows (evaluated, not selected)](#2-android-execution-options-on-windows-evaluated-not-selected)
3. [Desktop stack comparison](#3-desktop-stack-comparison)
4. [Windows environment detection (Android route)](#4-windows-environment-detection)
5. [Android SDK licence and redistribution (Android route)](#5-android-sdk-licence-and-redistribution)
6. [Minecraft Launcher (Java Edition) on Windows](#6-minecraft-launcher-java-edition-on-windows)
7. [Fabric and Modrinth](#7-fabric-and-modrinth)
8. [Legal and brand constraints](#8-legal-and-brand-constraints)
9. [Windows-specific risks](#9-windows-specific-risks)

---

## 1. Reference project: kz6fittycent/mc-installer

### 1.1 Key finding: the reference targets a different product

- **[V]** It installs **Minecraft: Java Edition**, not Bedrock. `snap/snapcraft.yaml` says "A simple installer for Minecraft - Java Edition". The only download URL is `https://launcher.mojang.com/download/Minecraft.tar.gz` (`scripts/download-launcher.py:18`).
- **[V]** A search of all text files for `google|android|apk|bedrock|mcpelauncher|play store` found no match. The project has no Google Play integration, no Android runtime and no APK handling.
- **[D]** The user signs in with a Microsoft account inside the official Mojang launcher (wiki *Installing*, *Home*).
- **[V]** It is a fork of `nsg/snap-minecraft` (MIT). It does not derive from minecraft-linux / mcpelauncher.

**Consequence:** the reference gives general launcher patterns only. The core problem of Tinderbox (run the Android edition, bought on Google Play, on Windows) has no implementation in the reference.

### 1.2 Repository facts

| Item | Finding |
|---|---|
| Languages | **[V]** Python (about 99 KB), Shell (about 3.5 KB) |
| Packaging | **[V]** Snap only. `base: core24`, strict confinement, amd64 only (`snap/snapcraft.yaml:31-38`) |
| UI | **[V]** PyGObject GTK 3 (download window), GTK 4 + libadwaita (mods tool) |
| Bundled runtime | **[V]** OpenJDK 25 JRE, SWT, libwayland 1.24 built from source |
| Licence | **[V]** MIT. Upstream `nsg/snap-minecraft` is MIT too. |
| Activity | **[V]** About 310 commits since 2016-09-12. Last commit 2026-11-21. Tag v17.2. 0 open issues. One active maintainer. |
| CI | **[V]** Build on every push to the `candidate` channel. Manual `/promote <rev> stable` comment. Weekly security rebuild. Daily Grype vulnerability scan. |

### 1.3 How it works

- **[V]** Install: `sudo snap install mc-installer`. The snap ships no game files.
- **[V]** Start sequence (`scripts/launch`):
  1. Fix GPU offload variables (`gpu-env.sh`).
  2. Put libwayland 1.24 first on `LD_LIBRARY_PATH`.
  3. Run `download-launcher.py`.
  4. Execute the Mojang launcher from `$SNAP_USER_DATA`.
- **[V]** Launcher update check (`download-launcher.py:147-171`): HTTP `HEAD`, compare `Last-Modified` with a stored value, download if different, keep the old launcher if offline.
- **[V]** Atomic install (`download-launcher.py:25-43`): extract to `minecraft-launcher.new` with `tarfile` `filter="data"`, check that the binary exists, then `os.replace`.
- **[V]** No checksum or signature check on the downloaded launcher. Only TLS and HTTP status.
- **[V]** Process detection scans `/proc/*/cmdline` (`mcmods.py:128-145`) so the mods tool does not edit `launcher_profiles.json` while the launcher runs.
- **[V]** Authentication: none in the repo. The Mojang launcher does it. Game updates: the Mojang launcher. Installer updates: snapd auto-refresh.

### 1.4 Limitations

- **[V]** Linux with snapd, x86-64 only. ARM request (#10) closed because the Mojang launcher is x86-64 only.
- **[V]** Known issues: strict confinement and non-system drives (#28), start failures on Ubuntu 26.04 (#49, #57), GPU selection (#33).

### 1.5 Classification for Tinderbox

**Reusable (patterns only, MIT, attribute if code is copied):**
- Update check with stored `Last-Modified`/ETag and offline fallback.
- Atomic extract, validate, swap.
- Progress window with "Retry download".
- Release channels (candidate → stable) with a manual promotion gate. Scheduled vulnerability scan.
- Guard: do not edit configuration while the target process runs.

**Must be built from zero:** the Android environment on Windows, the in-environment Google Play sign-in flow, Minecraft install and update through Play, app launch and stop, host ↔ Android data handling.

**Not Windows-compatible:** snapd and `$SNAP*` paths, Bash scripts, `/proc` and `/sys` scans, GNOME GPU logic, `LD_LIBRARY_PATH` workarounds, the Linux launcher tarball, GTK/libadwaita UI (**[H]** impractical to package on Windows).

**Cross-platform alternatives:**

| Reference dependency | Alternative |
|---|---|
| `requests` | .NET `HttpClient` / Rust `reqwest` |
| GTK / libadwaita | Avalonia, WPF, Qt, Tauri |
| snapd auto-refresh | Velopack, MSIX App Installer, WinGet |
| `/proc` scan | Win32 `CreateToolhelp32Snapshot`, Job Objects |
| GPU environment variables | Windows per-app GPU preference |

**Different approach required:**
- **Get the game.** The reference downloads a vendor binary from a public URL. Tinderbox must not download the APK. The user installs it from Google Play inside the official Android environment, with the user's own account.
- **Game updates** come from Google Play inside the Android environment. Launcher updates use a Windows mechanism.
- **Data and backups.** Bedrock data is inside the Android app sandbox. **[H]** A supported route (in-game export, shared storage) must be confirmed.
- **Mods.** Fabric/Modrinth does not apply. Bedrock uses add-ons (`.mcpack`, `.mcaddon`).

### 1.6 Compliance

- **[V]** The reference has no conflict with our rules: no DRM bypass, no token handling, no game redistribution.
- **Watch point:** do not copy its "download the binary directly" model. For the Android edition, a direct APK download outside Play (Play API clients, APK mirrors) would break the no-redistribution and no-token rules.
- **Not studied:** minecraft-linux/mcpelauncher (the real Bedrock-on-Linux project). **[H]** It uses its own Google Play download path. It needs a separate compliance review before we take any idea from it.

Sources: https://github.com/kz6fittycent/mc-installer (files at `master`, issues #10, #28, #33, #36, #49, #57, tags, commits), its wiki (Home, Installing, Updates, Files-and-Backups, Troubleshooting), https://github.com/nsg/snap-minecraft.

---

## 2. Android execution options on Windows (evaluated, not selected)

> **Status:** the first project brief asked for Minecraft Bedrock for Android (bought on Google Play) on Windows. The project owner then selected the reference project's model (Java Edition through the official Mojang launcher) as the project goal. This section records the Android evaluation so that the decision is traceable. It is not the current scope.

### 2.1 Key findings

- **[D]** Minecraft for Android ships x86_64 code ("64-bit (x86_64, arm64-v8a)", https://help.minecraft.net/hc/en-us/articles/13803752803725). Minimum device: Android 9, OpenGL ES 3.1 (https://help.minecraft.net/hc/en-us/articles/4408896232461). It needs a Google account and a Microsoft account (https://help.minecraft.net/hc/en-us/articles/19615552270221).
- **Licence check mechanism is unknown.** No public source says if Minecraft uses Play Licensing (LVL) or Play Integrity.
  - **[D]** LVL works on emulators with Google APIs images (https://developer.android.com/google/play/licensing/setting-up).
  - **[V]** Play Integrity returns an empty device verdict for an emulator that does not pass integrity checks. `appLicensingVerdict` can be `UNEVALUATED`. Only Google Play Games on PC gets `MEETS_VIRTUAL_INTEGRITY` (https://developer.android.com/google/play/integrity/verdicts).
- **[V]** Minecraft does not appear on Google Play Games on PC. The PC-store URL for `com.mojang.minecraftpe` redirects to the mobile listing (test on 2026-12-11).
- **[V]** The Android SDK licence grants use "solely to develop applications" (§3.1) and forbids redistribution (§3.4). Google Play system images and the emulator are under `android-sdk-license` (https://dl.google.com/android/repository/repository2-3.xml). **[H]** A consumer game runtime is probably outside the grant. Legal review needed.
- **[V]** AEHD ends on 2026-12-31. HAXM support was removed in emulator 36.2.11. From 2027 only WHPX remains (https://developer.android.com/studio/releases/emulator).
- **[V]** Windows Subsystem for Android is discontinued since 2025-03-05 and never had Google Play (https://learn.microsoft.com/en-us/windows/android/wsa/).

### 2.2 Comparison

| Criterion | Android Emulator + Play image | Play Games on PC | WSA | BlueStacks and similar | mcpelauncher |
|---|---|---|---|---|---|
| Windows x64 | ✓ | ✓ | — (ended) | ✓ | — |
| Minecraft available | **[H]** expected | — | — | **[C]** reported | ✓ (version lag) |
| Official Play Store sign-in | ✓ | ✓ | — | ✓ (vendor environment) | — (in-launcher sign-in, tokens) |
| Purchase recognition proven | — | ✓ | — | — | ✓ |
| Full automation | ✓ | — | — | — (terms limit it) | — |
| Licence-scope risk low | — (dev-only grant) | ✓ | — | — (personal, non-commercial) | — |

### 2.3 Conclusion of the evaluation

- The best technical candidate was the official Android Emulator with a Google Play x86_64 image on WHPX.
- Two blockers stayed open: Minecraft purchase recognition on an emulator, and the SDK §3.1 licence scope.
- mcpelauncher handles Google credentials and tokens in a non-official Play client. It breaks the project constraints.
- Google Play Games on PC is the only route with an official integrity label, but Minecraft is not available there.

Sources: developer.android.com (emulator-acceleration, releases/emulator, managing-avds, terms, integrity/verdicts, licensing/setting-up), help.minecraft.net (articles above), support.google.com/googleplay/answer/11358071, learn.microsoft.com/windows/android/wsa, bluestacks.com/terms-and-privacy.html, minecraft-linux.github.io.

---

## 3. Desktop stack comparison

### 3.1 Facts that change the design

- **[V]** **AEHD ends on 2026-12-31.** Google's Android Emulator hypervisor driver "will be sunset on December 31, 2026". Windows users must use the Windows Hypervisor Platform (WHPX) and reboot. WHPX needs Windows 10 or later and VT-x with EPT and Unrestricted Guest, or AMD-V/SVM. HAXM is not used from emulator 36.2.x. Source: https://developer.android.com/studio/run/emulator-acceleration
- **[V]** **`sdkmanager` is deprecated.** "Instead, use the Android CLI `android sdk` command" (https://developer.android.com/tools/sdkmanager). Android CLI collects usage data by default. `--no-metrics` disables it (https://developer.android.com/tools/agents/android-cli).
- **[V]** **.NET 8 and .NET 9 support ended on 2026-11-10.** .NET 10 LTS is supported until 2028-11-14 (https://dotnet.microsoft.com/platform/support/policy/dotnet-core).
- **[V]** **EV certificates do not bypass SmartScreen.** EV and OV certificates both start without reputation. Smart App Control on Windows 11 blocks unsigned files (https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation, updated 2026-08-17).

### 3.2 Comparison

| | .NET 10 + WPF | .NET 10 + WinUI 3 | .NET 10 + Avalonia | Tauri 2 | Electron | Qt 6 | Flutter | Go + Wails |
|---|---|---|---|---|---|---|---|---|
| Current version | ships with .NET 10 | WinAppSDK 2.3.1 (2026-07) **[D]** | 12.2.1 (2026-12-01) **[D]** | 2.13.0 (2026-11-28) **[V]** | 45.7.0 (2026-12-09) **[V]** | 6.11; 6.12 LTS reported **[D]** | 3.50 (2026-11-11) **[D]** | v3.1.0 (2026-11-01) **[V]** |
| Native WMI / registry access | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ |
| Job Objects (kill children on exit) | ✓ | ✓ | ✓ | ✓ | — | ✓ | — | ✓ |
| External CLI process control | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | — | ✓ |
| No WebView / browser engine | ✓ | ✓ | ✓ | — | — | ✓ | ✓ | — |
| Signed auto-update available | ✓ (Velopack) | ✓ (MSIX) | ✓ (Velopack) | ✓ (built-in) | ✓ | — | — | — |
| Linux port possible later | — | — | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| One language for core and UI | ✓ | ✓ | ✓ | — | ✓ | ✓ | ✓ | — |

Licences (not re-checked in this session): .NET, WPF, WinUI, Avalonia, Tauri, Electron, Wails — MIT or MIT/Apache-2.0. Qt — LGPLv3 or commercial. Flutter — BSD-3.

**[C]** Published RAM and startup benchmarks disagree and have weak methods (example: https://betterstack.com/community/guides/scaling-nodejs/tauri-vs-electron-vs-deno-vs-electrobun/). **[H]** The launcher footprint is small compared with the Android emulator, which needs several GB of RAM. We will measure our own prototype.

### 3.3 Recommendation

**Primary: .NET 10 LTS + Avalonia 12 + CommunityToolkit.Mvvm.**

- Windows integration in one language: WMI/CIM (`System.Management`), registry, `IsProcessorFeaturePresent`, Job Objects through CsWin32. **[H]** standard .NET practice.
- **[V]** .NET 11 adds `KillOnParentExit` (Job Object based on Windows) and better output capture (https://devblogs.microsoft.com/dotnet/process-api-improvements-in-dotnet-11/). On .NET 10 we write the same Job Object wrapper. We move at the next LTS.
- **[D]** Avalonia 12 targets .NET 8+ and recommends .NET 10 (https://avaloniaui.net/blog/avalonia-12). This keeps a Linux port possible. WPF and WinUI make a Linux port a rewrite.
- **[V]** AdvancedSharpAdbClient 3.7.17, Apache-2.0, updated 2026-11-12 (https://www.nuget.org/packages/AdvancedSharpAdbClient).
- **[V]** Velopack 1.2.161, MIT, 2026-09-29 (https://www.nuget.org/packages/Velopack).

**Runner-up: Tauri 2.** **[V]** Per-user NSIS installer without admin (https://v2.tauri.app/distribute/windows-installer/). **[V]** Updater signature check "cannot be disabled" (https://v2.tauri.app/plugin/updater/). **[V]** `adb_client` 4.0.1, MIT (https://crates.io/crates/adb_client). Costs: two languages, WebView2 dependency, fewer Windows libraries.

**Rejected:** Electron (largest footprint, poor Windows API reach). Flutter (Windows integration through plugins and FFI). Wails (v3 is new, Velopack does not support Go yet **[V]** https://docs.velopack.io/). Qt C++ (high cost for contributors). PySide (**[H]** hard to package and sign).

**If Linux is dropped permanently:** WPF on .NET 10 is the most stable alternative. WinUI 3 adds Windows App SDK deployment work with no benefit for this app **[D]**.

### 3.4 Packaging, updates and signing

- **Installer and updater: Velopack.**
  - **[D]** `Setup.exe` installs per user to `%LocalAppData%\{packId}` without elevation (https://docs.velopack.io/packaging/installer).
  - **[D]** Delta updates. Each package has a SHA256 in `releases.{channel}.json`. A mismatch raises `ChecksumFailedException`.
  - **Gap:** we found no documented signature on the feed itself. Feed integrity depends on HTTPS (GitHub Releases) and Authenticode on the binaries. **[H]** We add our own Authenticode check on downloaded binaries before we apply an update.
- **MSIX + App Installer** **[V]** auto-update on Windows 10 2004+ (https://learn.microsoft.com/windows/msix/app-installer/auto-update-and-repair--overview). Secondary option. **[H]** The MSIX container (virtualized AppData) can complicate where the Android SDK lives.
- **Code signing:**
  - **[D]** SignPath Foundation: free for OSI-licensed projects with automated builds from a public repo. Publisher name shown is "SignPath Foundation" (https://signpath.org/).
  - **[V]** Azure Artifact Signing: from USD 9.99/month. **[D]** Individual developers must be in the US or Canada.
  - **[V]** Expect SmartScreen warnings in the first weeks with any certificate.
- **CI [H]:** `windows-latest` runner → `dotnet publish` (self-contained, win-x64) → `vpk pack` → sign → GitHub Releases.

### 3.5 ADB and emulator control

- Primary path: call `adb.exe` and `emulator.exe` from the installed SDK. Their versions always match the SDK.
  - Clean stop: `adb -s emulator-5554 emu kill`, then a timeout, then terminate the Job Object.
  - **[H]** Boot ready: poll `getprop sys.boot_completed`.
- **[V]** AdvancedSharpAdbClient is optional (device tracking, structured output). It still needs the `adb.exe` server (https://github.com/SharpAdb/AdvancedSharpAdbClient).
- **[D]** Minecraft package name: `com.mojang.minecraftpe`.
  - **[H]** Detect with `pm list packages com.mojang.minecraftpe`.
  - **[H]** Start with `monkey -p com.mojang.minecraftpe -c android.intent.category.LAUNCHER 1`, or `am start` with the resolved launcher activity.

---

## 4. Windows environment detection

The main application runs without administrator rights. Only the step that enables WHPX needs elevation.

| Check | Method | Status |
|---|---|---|
| CPU supports virtualization and SLAT | `Win32_Processor.VMMonitorModeExtensions`, `SecondLevelAddressTranslationExtensions`; `IsProcessorFeaturePresent(PF_SECOND_LEVEL_ADDRESS_TRANSLATION=20)` | **[V]** https://learn.microsoft.com/windows/win32/cimwin32prov/win32-processor |
| Virtualization enabled in firmware | `VirtualizationFirmwareEnabled` / `PF_VIRT_FIRMWARE_ENABLED=21` | **[V]** It reads **false** when Hyper-V, VBS or Core Isolation runs (https://devblogs.microsoft.com/oldnewthing/20201216-00/?p=104550). Rule: if `Win32_ComputerSystem.HypervisorPresent` is true, treat firmware virtualization as enabled. |
| Hypervisor running | `Win32_ComputerSystem.HypervisorPresent` | **[H]** readable without admin. Test. |
| WHPX feature state | `Win32_OptionalFeature WHERE Name='HypervisorPlatform'` (1 = enabled, 2 = disabled, 3 = absent) | **[D]** https://learn.microsoft.com/windows/win32/wmisdk/querying-the-status-of-optional-features. Non-admin read is not documented. Test. |
| Final acceleration check | `emulator -accel-check` | **[V]** Android acceleration page |
| GPU and driver | `Win32_VideoController` (Name, DriverVersion, DriverDate) or DXGI | **[H]** |
| RAM, free disk | `GlobalMemoryStatusEx`, `GetDiskFreeSpaceEx` | **[H]** |
| Running inside a VM | Accelerated emulator does not run in nested VMs | **[V]** Android acceleration page |

**[H]** To enable WHPX, run a separate elevated helper (`dism /online /enable-feature /featurename:HypervisorPlatform`) only after the user agrees. A reboot follows **[V]**.

---

## 5. Android SDK licence and redistribution

Android SDK License Agreement, dated 2021-07-27 (https://developer.android.com/studio/terms) **[V]**:

- **§2.1–2.2:** the user must agree before use. "By clicking to accept and/or using this SDK, you hereby agree."
- **§3.4:** "you may not copy (except for backup purposes), modify, adapt, redistribute … the SDK or any part of the SDK."
  - **Consequence:** Tinderbox must not bundle or mirror cmdline-tools, the emulator or system images. It downloads them from Google's repository on the user's computer.
- **§3.5:** open-source components follow their own licences.
- **§6.1:** usage statistics need consent.
- **§3.1:** the licence is granted "solely to develop applications for compatible implementations of Android."
  - **[H] Legal risk:** a consumer launcher that runs a game can be outside this grant. This needs a legal review before a public release. Google Play system images can have more terms (not checked).

**Licence acceptance flow:**
- Run `sdkmanager --licenses` (or `android sdk`) interactively. Show the real licence text to the user.
- Pass only the user's explicit answer to the tool. Never pipe `yes`. Never write the hash files in `licenses/` in advance.
- **[V]** `--licenses` prompts "to accept any licenses that haven't already been accepted" (https://developer.android.com/tools/sdkmanager).
- **[V]** Pin one cmdline-tools version. The docs tell scripts to "choose a specific version".

---

## 6. Minecraft Launcher (Java Edition) on Windows

Checked on 2026-12-11.

### 6.1 Official downloads

| URL | Size | Last-Modified | Status |
|---|---|---|---|
| `https://launcher.mojang.com/download/MinecraftInstaller.exe` | 33,908,768 B | 2025-04-10 | **[V]** HTTP 200. Linked by minecraft.net as "Windows 10/11" (`https://aka.ms/minecraftClientGameCoreWindows`) |
| `https://launcher.mojang.com/download/MinecraftInstaller.msi` | 2,248,704 B | 2024-10-09 | **[V]** HTTP 200. Linked as "Windows legacy" (`https://aka.ms/minecraftClientWindows`) |
| `https://launcher.mojang.com/download/Minecraft.exe` | 3,314,184 B | 2022-04-12 | **[V]** HTTP 200. No longer linked |

- **[V]** Mojang: "You can download the Minecraft Launcher from the Microsoft Store or Minecraft.net." Store product ID `9PGW18NPBZV5` (https://help.minecraft.net/hc/en-us/articles/23907917790093).
- **[V]** The installer from minecraft.net "still requires a Microsoft Store login to install properly" (https://help.minecraft.net/hc/en-us/articles/23430683774221).
- **[V]** Windows 10 or later is required to receive updates (https://help.minecraft.net/hc/en-us/articles/42090028703245).
- **[H]** No documented silent-install switch for `MinecraftInstaller.exe`. Treat it as an interactive hand-off. `winget install 9PGW18NPBZV5 -s msstore` is untested.

### 6.2 Install locations and game data

| Item | Store / GDK launcher (current) | Legacy MSI launcher |
|---|---|---|
| Executable | `C:\Program Files\WindowsApps\Microsoft.4297127D64EC6_<ver>_x64__8wekyb3d8bbwe\Minecraft.exe` **[V]** (Mojang bug-tracker logs, 2026) | `%ProgramFiles(x86)%\Minecraft Launcher\MinecraftLauncher.exe` **[D]** minecraft.wiki |
| Package family | `Microsoft.4297127D64EC6_8wekyb3d8bbwe` **[V]** | — |
| Self-update | Disabled. The Store updates it **[V]** | Bootstrap updates |
| Bundled Java | `%LOCALAPPDATA%\Packages\Microsoft.4297127D64EC6_8wekyb3d8bbwe\LocalCache\Local\runtime\java-runtime-<name>\windows-x64\` **[V]** | **[H]** unconfirmed |
| Game data | `%APPDATA%\.minecraft` (real, not virtualized) **[V]** | `%APPDATA%\.minecraft` **[D]** |
| Process name | `Minecraft.exe` (plus Chromium helpers with the same name) **[V]** | `MinecraftLauncher.exe` **[D]** |
| Start | `explorer.exe shell:AppsFolder\Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft` **[C]** — confirm the app ID with `Get-StartApps` at runtime **[H]** | Run the exe **[D]** |

- **[V]** 2026 GDK builds read `%APPDATA%\.minecraft\launcher_profiles.json` and delete the old `launcher_profiles_microsoft_store.json` at startup. **[H]** Use `launcher_profiles.json`. Fall back to the `_microsoft_store` file only for old installs.
- **[H]** The game process is `javaw.exe` from the launcher runtime folder. Check the image path, not only the name.
- **[H]** No URI protocol for the Java launcher. `minecraft://` belongs to Bedrock.
- **[C]** The launcher can rewrite or discard edits to `launcher_profiles.json` while it runs. No official statement. Same rule as the reference: close the launcher before profile edits.

---

## 7. Fabric and Modrinth

### 7.1 Fabric

- **[V]** The official Fabric installer only does this (https://github.com/FabricMC/fabric-installer, `ClientInstaller.java`, `ProfileInstaller.java`):
  1. `GET https://meta.fabricmc.net/v2/versions/loader/{game}/{loader}/profile/json`.
  2. Write it to `.minecraft\versions\fabric-loader-{loader}-{game}\fabric-loader-{loader}-{game}.json`.
  3. Delete a stale `.jar` with the same name.
  4. Optional library pre-download ("isn't strictly necessary as the launcher will do it for us").
  5. Insert or update a profile in `launcher_profiles.json`. Create `mods\`.
- **[H]** A native C# port of these steps needs no Java. The reference does the same in Python (inventory section 5).
- **[V]** Latest stable loader `0.20.1`, installer `1.1.2`. Game versions now use a new numbering (`26.4`, `26.4.1-rc-1`). Do not assume `1.x` version parsing.
- **[V]** fabric-loader, fabric-installer and fabric-meta are Apache-2.0.

### 7.2 Modrinth API v2

- **[V]** Endpoints tested (HTTP 200): `GET /v2/search`, `GET /v2/project/{id}/version?loaders=…&game_versions=…`, `GET /v2/version_file/{hash}?algorithm=sha1`, `POST /v2/version_files/update`, `GET /v2/project/{id}/dependencies`.
- **[V]** Version files have `hashes.sha1`, `hashes.sha512`, `primary`, `url` (cdn.modrinth.com). Dependencies often carry only `project_id`. We must resolve a compatible version.
- **[V]** Rate limit: 300 requests/min per IP (`X-Ratelimit-*` headers).
- **[D]** A unique User-Agent is required, for example `owner/project/version (contact)`. Generic User-Agents can be blocked. Read endpoints need no token (https://docs.modrinth.com/api/).
- **[D]** API licence is limited and revocable. Do not imply endorsement (https://modrinth.com/legal/terms, 2026-08-13).

### 7.3 `.mrpack` format (https://support.modrinth.com/en/articles/8802351, 2026-10-07) [D]

- ZIP with `modrinth.index.json` at the root: `formatVersion: 1`, `game: "minecraft"`, `versionId`, `name`, `files[]`, `dependencies`.
- `files[]`: `path`, `hashes` (sha1 and sha512 required), `env.client`/`env.server` (`required|optional|unsupported`), `downloads[]` (HTTPS), `fileSize`.
- `dependencies` keys: `minecraft`, `forge`, `neoforge`, `fabric-loader`, `quilt-loader`.
- `overrides/` first, then `client-overrides/`.
- Path safety: reject `..` and paths that start with a drive letter, `/` or `\`.
- Allowed download hosts: `cdn.modrinth.com`, `github.com`, `raw.githubusercontent.com`, `gitlab.com`. Follow at least 3 redirects.
- **Difference from the reference:** the reference accepts only `cdn.modrinth.com`. The spec allows 3 more hosts.

---

## 8. Legal and brand constraints

- **[V]** Minecraft EULA (https://www.minecraft.net/en-us/eula):
  - "we need all game downloads and updates to come from a source that we authorize". "you must not distribute anything we've made".
  - "You may develop tools, plug-ins and services as long as they do not seem official or approved by us, such as by using our logos."
  - Mods may be distributed. Modded versions of the game may not.
- **[H]** Consequence: Tinderbox downloads the installer from Mojang's own URL at runtime or opens the Microsoft Store. It never bundles or mirrors the installer, the game or Java.
- **[V]** Usage Guidelines (https://www.minecraft.net/en-us/usage-guidelines):
  - "Minecraft" can appear only in a secondary title or description, not as the primary name.
  - "Our name" includes "names which are confusingly similar".
  - No Minecraft logos or brand assets.
  - Required disclaimer: "NOT AN OFFICIAL MINECRAFT [PRODUCT]. NOT APPROVED BY OR ASSOCIATED WITH MOJANG OR MICROSOFT", plus who is responsible and how to contact them.
- **[H] Naming risk:** "Tinderbox" does not contain "Minecraft", but "MC" can be read as confusingly similar. A safer pattern: a distinctive name plus the subtitle "a launcher helper for Minecraft: Java Edition". Decision for the project owner (see `docs/feasibility.md`).
- **[V]** Reference project (MIT), Fabric (Apache-2.0): compatible with any licence we choose. Keep notices if code is copied.

---

## 9. Windows-specific risks

- **SmartScreen / Smart App Control** — see section 3.4. Sign every binary.
- **[C]** Antivirus false positives on launchers and mod managers (example: https://github.com/PrismLauncher/PrismLauncher/issues/4196).
- **[D]** Long paths: MAX_PATH is 260. Longer paths need `LongPathsEnabled=1` (HKLM, admin) and `longPathAware` in the manifest, or `\\?\` paths (https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation). **[H]** Validate `.mrpack` path length.
- **[D]** OneDrive Known Folder Move does not cover AppData. **[H]** Folder redirection can move `AppData\Roaming`. Resolve with `Environment.SpecialFolder.ApplicationData`. Never hard-code.
- **[H]** All writes are per user (`.minecraft`). Tinderbox installs per user without admin.
