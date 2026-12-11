# ADR 0004: Official sources only, native Fabric install

- Status: Proposed
- Date: 2026-12-11

## Context

The Minecraft EULA requires downloads from sources Mojang authorizes and forbids redistribution. The Fabric installer only writes a version JSON from Fabric Meta and a launcher profile.

## Decision

- Never bundle or mirror the launcher installer, the game, Java or Fabric libraries.
- Launcher: use the Microsoft Store package, or download `MinecraftInstaller.exe` from `launcher.mojang.com` at runtime and verify its Authenticode signature.
- Fabric: port the installer steps to C# (Fabric Meta → `versions/<id>/<id>.json` → profile). No Java needed. The Mojang launcher downloads the libraries.
- Mods and packs: Modrinth, sha512 verified, host allowlist from the `.mrpack` spec.
- Never read or store Microsoft account credentials or tokens.

## Consequences

- Fabric Meta format changes need a code update. Validate `id` and `inheritsFrom`.
- Required disclaimer in the app and README.
