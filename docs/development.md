# Development

## Prerequisites

- .NET SDK 10.0.100 or later in the 10.0 band (`global.json` rolls forward to the latest feature band).
- Windows 10/11 x64 to run the app against a real Minecraft Launcher. Core builds and tests also run on Linux and macOS.

Install the SDK per user without admin rights:

- Windows: `winget install Microsoft.DotNet.SDK.10`, or the official `dotnet-install.ps1 -Channel 10.0`.
- Linux: `./dotnet-install.sh --channel 10.0 --install-dir ~/.dotnet` (script from https://dot.net/v1/dotnet-install.sh).

## Layout

```
Tinderbox.slnx
Directory.Build.props      shared settings: net10.0, nullable, warnings as errors, analyzers
Directory.Packages.props   central NuGet versions
src/Tinderbox.Core/        UI-free logic
src/Tinderbox.App/         Avalonia UI
tests/Tinderbox.Core.Tests/
tests/Tinderbox.App.Tests/ Avalonia.Headless tests
```

## Commands

```sh
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet format --verify-no-changes   # must pass before a PR
dotnet run --project src/Tinderbox.App
```

`dotnet format` without `--verify-no-changes` fixes style problems in place.

## Rules

- Every warning is an error. Fix the cause; suppress only with a comment that says why.
- Package versions live only in `Directory.Packages.props`.
- Line endings are LF everywhere (`.gitattributes`, `.editorconfig`).

## CI

`.github/workflows/ci.yml` runs on `windows-latest` for every PR and push to `dev` and `main`: restore, Release build, test, `dotnet format --verify-no-changes`. Test results (`.trx`) are uploaded as the `test-results` artifact. Actions are pinned by commit SHA; update the SHA and the version comment together.

### PoC build (`tinderbox-win-x64`)

On every PR and every push to `dev`, CI also publishes the App as one self-contained `Tinderbox.exe` for Windows x64 (no .NET install needed) and uploads it as the artifact `tinderbox-win-x64`, kept for 14 days. It is **not signed** and not a release: Windows SmartScreen may warn ("More info" → "Run anyway").

Download:

- Web: GitHub → **Actions** → the `CI` run of the PR or `dev` commit → **Artifacts** → `tinderbox-win-x64` (a zip with `Tinderbox.exe`).
- CLI: `gh run download <run-id> --name tinderbox-win-x64` (find the id with `gh run list --branch dev --workflow CI`).

Same build locally (works from Linux too):

```sh
dotnet publish src/Tinderbox.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Avalonia's native DLLs (Skia, HarfBuzz, ANGLE) are inside the exe (`IncludeNativeLibrariesForSelfExtract`) and are extracted to `%TEMP%\.net\Tinderbox\` on first start. Symbols are embedded in the DLLs (`DebugType=embedded`); native `.pdb` files are left out.
