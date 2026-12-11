# Test fixtures

- `fabric-*.json`: trimmed copies of public Fabric Meta responses (`meta.fabricmc.net/v2`, 2026-12-11, Apache-2.0). `fabric-game-versions.json` adds one unsafe id (`../evil`) on purpose; `fabric-loaders-1.21.10.json` adds an unstable loader before the stable one.
- `launcher_profiles.json`: synthetic file in the shape of the Minecraft Launcher's file. No account data. `futureLauncherKey` and the `javaArgs`/`resolution` profile fields stand for keys Tinderbox must keep.
