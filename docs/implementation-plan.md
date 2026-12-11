# Implementation plan

Status: **proposed**, waiting for approval. Each task is one branch from `dev` and one Pull Request to `dev`.

Owners: **BE** = Backend agent (Core), **FE** = Frontend agent (App), **PM** = coordinator.

## Phase 2 — Architecture (this PR)

- [x] `docs/research.md`, `docs/feasibility.md`, `docs/architecture.md`, this plan, ADRs 0001–0004.
- [x] Owner decisions: name (Tinderbox), licence (MIT), Windows tests by the owner.
- [ ] Open: signing route, MVP scope (`feasibility.md` §7).

## Phase 3 — Proof of concept

| # | Branch | Owner | Content | Acceptance |
|---|---|---|---|---|
| 3.1 | `chore/solution-skeleton` | BE | .NET 10 solution, Core, App, test projects, `Directory.Build.props`, `.editorconfig`, `.gitignore` for .NET | `dotnet build` and `dotnet test` pass on `windows-latest` |
| 3.2 | `chore/ci-windows` | BE | GitHub Actions: build, test, format check on PR to `dev`/`main` | Required check on both branches |
| 3.3 | `docs/core-api-contract` | BE | `docs/contracts/core-api.md`: interfaces and records for MVP | Reviewed by PM and FE |
| 3.4 | `feat/launcher-detection` | BE | Locate Store/legacy launcher, running state, start | Unit tests with fakes. PoC P1, P3, P4 on Windows |
| 3.5 | `feat/fabric-profile-install` | BE | Fabric Meta, version JSON, profile store with guard and backups | Unit tests with JSON fixtures. PoC P5, P9 |
| 3.6 | `feat/poc-shell` | FE | Minimal Avalonia window: launcher state, Start, Install Fabric | Runs on Windows. PoC P1–P5 manual |

**Gate:** PoC report (`docs/poc-report.md`) with P1–P9 results on Windows 10 and 11. Owner approval before Phase 4.

## Phase 4 — MVP

| # | Branch | Owner | Content |
|---|---|---|---|
| 4.1 | `feat/io-guards` | BE | `PathGuard`, `AtomicFile`, `Downloader` (host allowlist, sha512) with tests for path attacks |
| 4.2 | `feat/modrinth-client` | BE | Search, versions, hashes, projects, rate-limit handling |
| 4.3 | `feat/content-install` | BE | Install with dependencies, list, remove, pack from file, `options.txt` rename |
| 4.4 | `feat/modpack-import` | BE | Staged `.mrpack` import and update |
| 4.5 | `feat/profile-upgrade` | BE | Plan and apply upgrade with backups |
| 4.6 | `feat/launcher-install` | BE | Store hand-off and official installer download with Authenticode check |
| 4.7 | `feat/ui-home-fabric` | FE | Home and Fabric screens (after 3.3 and 4.5 contracts) |
| 4.8 | `feat/ui-mods-packs` | FE | Mods and Resource packs screens |
| 4.9 | `feat/ui-settings-diagnostics` | FE + BE | Settings, logs, diagnostics export |

FE can start 4.7 on mocks of the contract from 3.3. Integration happens when the BE branch is merged in `dev`.

## Phase 5 — Quality

- Performance targets from `feasibility.md` P10. Startup < 2 s on a mid-range PC (target, to measure).
- Error paths: offline, rate limit, hash mismatch, launcher running, disk full.
- `ponytail-audit` of the whole repo. Fix Must-fix findings.

## Phase 6 — Distribution

- Velopack packaging, signing, `dev` channel pre-releases.
- Clean install, update, uninstall tests on Windows 10 and 11.
- `docs/installation/windows.md`, `docs/installation/update.md`, `docs/troubleshooting.md`.
- Release PR `dev` → `main`. **Merge only with explicit owner approval.** Tag `v1.0.0`.

## Later (not planned now)

- Failed-join helper (reference inventory §4.4).
- Linux support (Phase 7).

## Working rules for agents

- Read `CONTRIBUTING.md`. One branch per task. Conventional Commits. PR to `dev` only.
- Use the installed skills: `lean-build` / `ponytail` for features, `surgical-patch` for fixes, `ponytail-review` on own diff before the PR, `caveman-commit` for messages.
- Run tests before the PR. Report the results in the PR body.
- Never commit secrets, build output or personal data.
