# ADR 0001: Follow the reference project (Java Edition)

- Status: Accepted (project owner, 2026-12-11)
- Date: 2026-12-11

## Context

The first brief asked for Minecraft Bedrock for Android (Google Play) on Windows and named `kz6fittycent/mc-installer` as the main reference. The study showed that the reference installs Minecraft: Java Edition on Linux through the official Mojang launcher, with no Android or Google Play code. The Android route has two open blockers: purchase recognition on an emulator, and the Android SDK licence scope (§3.1 "solely to develop applications").

## Decision

MC InstallWin follows the reference: it installs, updates and starts the official Minecraft Launcher (Java Edition) on Windows and provides a Fabric / Modrinth mod manager.

## Consequences

- Low technical and legal risk. No Android SDK, no emulator, no Google account handling.
- The Android research stays in `docs/research.md` §2 as a record.
- Bedrock is out of scope until a new decision.
