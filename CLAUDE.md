# CLAUDE.md: icesuite-server

Read this file and `docs/DECISIONS.md` at the start of every session.

This repository is the public part of icesuite-server: the Jellyfin 12.x plug-in template (`template/`). The SSO fork
is `icesuite-jellyfin-sso`; the reference home deployment is a private repository that never goes to GitHub and is
never mentioned by path, host or domain here.

## IceSuite rules
- One session per repository; branch, commit, and send the coordinating session the branch and commit range until
  `Stealthx3/icesuite-server` exists on GitHub.
- Owner-only steps (repositories, tags, releases, gates) go to the suite's sitting queue.
- Reversible choices go ahead and are logged in `docs/DECISIONS.md` with the owner's veto open.
- Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; never push from a session.
- Jellyfin 12.x only, .NET 10.

## Standards (vendored in `docs/standards/`)
- `REPO-STRUCTURE-STANDARD.md` (v1.1)
- `PII-REDACTION-STANDARD.md` (v1.1): placeholders only; `scripts/pii.sh` before anything is published
- `TOKEN-USAGE-OPTIMIZATION-STANDARD.md` (v1.3): `docs/USAGE-PLAN.md`
- `VM-LAB-STANDARD.md` (v1.4): `docs/LAB.md`, `lab.env` (`LAB_POOL=VMDisks`)

devkit 1.2.0 is pinned in `.icesuite.json`.

## Building and testing
- No .NET SDK on the host: `scripts/dotnet.sh` runs the official SDK 10 container.
- `template/test-template.sh` installs the template, makes a fresh plug-in, builds it and runs its tests.
- Anything with a Jellyfin server runs in the lab (`docs/LAB.md`).
