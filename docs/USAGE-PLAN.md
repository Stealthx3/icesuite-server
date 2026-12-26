# Usage Plan — icesuite-server
_Standard: TOKEN-USAGE-OPTIMIZATION-STANDARD v1.3 (vendored in `docs/standards/`) · Created 2026-12-26_

No Fable (it is allowed only for a refinement pass's read-only review), no usage credits, no API keys. Checkpoint
(a handoff note in `docs/handoff/`, then stop) if the weekly limit passes 75% or the 5-hour window passes 80%.

## Routing
| Task type | Tier | Effort | Why |
|---|---|---|---|
| The template's public shape, the deployment's conventions | opus | high | other projects build on both |
| Executing planned work (C#, Compose, scripts, docs) | opus | medium | the plan is written |
| Mechanical steps (scans, renames, config edits) | opus | low | no judgement |
| Lab gate runs | opus | medium | scripted; only failures need thought |

## Tools
| Tool | Path | Replaces |
|---|---|---|
| dotnet.sh | scripts/dotnet.sh | installing .NET on the host; runs the official SDK 10 container |
| template test | template/test-template.sh | making, building and testing a fresh plug-in by hand |

## Slides
- none
