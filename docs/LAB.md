# Lab — icesuite-server
_Standard: VM-LAB-STANDARD v1.4 (vendored in `docs/standards/`) · Created 2026-12-26_

## Host
- Pool: `VMDisks` (`LAB_POOL=VMDisks` in `lab.env`). Real values, if ever needed, go in git-ignored `docs/LAB.local.md`.

## Guests
| Guest | Kind | Purpose |
|---|---|---|
| `lab-icesuite-lab-server` | vm (icesuite-lab's, shared) | Jellyfin 12 for the P1 install gate, through labkit's commands only |

Every IceSuite guest counts toward the host's limit of three. Shut down anything of this project's after each unit.

## Commands
- Unit and template tests (host, no services): `template/test-template.sh` (uses `scripts/dotnet.sh`).
- P1 gate: `ICESUITE_DEVKIT=<icesuite-devkit> node <icesuite-lab>/bin/labkit.mjs matrix lab-matrix.json` (holds jf12;
  runs `lab/p1-gate.sh`).

## Log
- 2026-12-26: repository created. P1 gate on the shared server guest: 15/15 (`docs/lab/EVIDENCE-2026-12-26.md`).
  The server guest was off before the run and was shut down after it. Quirks: labkit's server commands need
  `ICESUITE_ROOT` set to the icesuite-lab checkout; the matrix runs host entries from the matrix file's folder.
