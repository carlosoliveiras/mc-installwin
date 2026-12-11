# ADR 0003: Velopack, per-user install, signed binaries

- Status: Proposed
- Date: 2026-12-11

## Decision

Package and update with Velopack. Install per user in `%LOCALAPPDATA%` without admin. Channels `dev` (pre-release) and `stable` (tags on `main` only, after owner approval). Sign every binary with Authenticode. Before an update is applied, check the Authenticode signature of the new binaries in addition to Velopack's SHA256.

## Consequences

- No admin prompt. Delta updates.
- The update feed has no signature of its own. The extra Authenticode check covers this.
- Signing route still open: SignPath Foundation or Azure Artifact Signing.
- SmartScreen warnings are expected in the first weeks.
