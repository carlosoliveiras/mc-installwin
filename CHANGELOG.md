# Changelog

All notable changes are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added
- Research, feasibility, architecture and implementation plan documents.
- Architecture decision records 0001–0004.
- Contribution guide and branch rules.
- MIT licence. Product name Tinderbox (ADR 0005).
- .NET 10 solution skeleton: `Tinderbox.Core`, `Tinderbox.App` (Avalonia 12), test projects, shared build settings and `docs/development.md`.
- CI on `windows-latest`: restore, build, test, format check.
- Core API contract draft v1 (`docs/contracts/core-api.md`).
- Core: Minecraft Launcher detection (Store package, legacy exe, settings override), running state, start.
- Core: native Fabric install (Fabric Meta, version JSON) and `launcher_profiles.json` store with launcher guard, atomic writes and 5 rotating backups. `CoreServices` entry point.
- CI artifact `tinderbox-win-x64`: self-contained single-file `Tinderbox.exe` for PoC tests (unsigned).
