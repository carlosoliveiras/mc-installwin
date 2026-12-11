# Contributing to MC InstallWin

Thank you for your interest in contributing. This document describes the Git workflow, commit conventions and review rules that every change must follow.

## Branch model

| Branch | Purpose | Direct commits | Receives changes from |
|---|---|---|---|
| `main` | Stable releases only. Every stable release is tagged (`vMAJOR.MINOR.PATCH`). | Never | Pull Requests from `dev`, merged only after explicit maintainer approval |
| `dev` | Integration branch. Must stay buildable and testable. Default branch on GitHub. | Never | Pull Requests from work branches |
| work branches | One task per branch, created from an up-to-date `dev`. | Yes | — |

### Work branch names

- `feat/<short-name>` — new functionality
- `fix/<short-name>` — bug fix
- `refactor/<short-name>` — refactoring without behaviour change
- `docs/<short-name>` — documentation
- `chore/<short-name>` — tooling, build, maintenance
- `test/<short-name>` — tests only

Do not reuse an old branch for unrelated work.

## Workflow

1. `git switch dev && git pull`
2. `git switch -c feat/<short-name>`
3. Implement the change on that branch only.
4. Run the tests and checks (see `docs/development.md` once the stack is set up).
5. Review your own diff.
6. Commit in small, focused commits (see below).
7. `git push -u origin feat/<short-name>`
8. Open a Pull Request targeting `dev`.
9. Wait for review and approval before merging.

## Commit messages

Use [Conventional Commits](https://www.conventionalcommits.org/):

```
feat: add android emulator detection
fix: resolve emulator startup failure
refactor: improve process management
docs: add windows installation guide
test: add emulator compatibility tests
chore: configure build pipeline
```

Never commit credentials, tokens, private keys, temporary files, unnecessary build output, machine-specific settings or private user data.

## Pull Requests

### Work branch → `dev`

Every PR description must include:

- Goal of the change
- Technical description
- Problem solved
- Files or modules changed
- Tests performed and their results
- Known limitations
- Evidence (logs, screenshots) when applicable

### `dev` → `main` (release)

Only opened when a version is ready to ship:

- Planned features complete
- Tests passing
- Application validated on Windows
- Main user flows working
- Compatibility verified
- Documentation updated
- No known critical issues

**Opening a PR to `main` is not permission to merge it. Merges into `main` require explicit approval from the project owner.** After the merge, the release is tagged following [Semantic Versioning](https://semver.org/).

## Branch protection (GitHub)

The following rules are configured on GitHub (Settings → Branches):

| Rule | `main` | `dev` |
|---|---|---|
| Require a pull request before merging | ✓ (1 approval, stale approvals dismissed) | ✓ (no approval required) |
| Require conversation resolution | ✓ | — |
| Block force pushes | ✓ | ✓ |
| Block branch deletion | ✓ | ✓ |
| Required status checks | — (to be added when CI exists) | — (to be added when CI exists) |
| Apply rules to administrators | — | — |

Notes:

- "Apply rules to administrators" is off because the repository has a single maintainer and GitHub does not allow approving your own PR. The owner merges to `main` using administrator bypass, which is the explicit approval step.
- When CI is added (GitHub Actions), mark its jobs as required status checks on both branches.

To reconfigure manually: **Settings → Branches → Branch protection rules → Add rule**, set the branch name pattern (`main` or `dev`) and tick the options above.
