# Decision & action log

Owner decisions are marked **owner**. Everything else is a reversible choice made on a recommendation (owner's rule
of 16 Dec 2026: no approval questions), with the owner's veto open.

## Decisions

| # | Date | Decision | By | Why |
| --- | --- | --- | --- | --- |
| D1 | 2026-11-29 | Nginx with a certbot container; the deployment private, beside the Keycloak theme, never on GitHub, guarded by the same pre-push hook | **owner** | Component plan, Decisions |
| D2 | 2026-11-29 | The template is public under GPL-3.0; the private deployment carries GPL-3.0 on file | **owner** | Component plan, Decisions |
| D3 | 2026-11-29 | All Jellyfin add-ons target 12.x only | **owner** | Master plan |
| D4 | 2026-12-26 | Repository layout: the `dotnet new` package in `template/`, its content in `template/content/`, buildable as it stands (sourceName `IceSample`) | session | CI can build and pack the content itself with icesuite-release's reusable workflow, and the template test makes a fresh plug-in from the same files |
| D5 | 2026-12-26 | SpecialFeatures' source isn't in the workspace (the plan described it from its project notes, and no copy was found in the IceFin folders). The skeleton, settings page and controller are written fresh for Jellyfin 12 in SpecialFeatures' shape (plug-in class with an embedded dashboard page, REST controller, manifest), checked against the SSO fork's Jellyfin 12 code | session | Nothing to harvest on disk; the plan's parts list is the spec. If the owner has the source, a later pass can compare |
| D6 | 2026-12-26 | Companion addresses must be `https://`; `http://` is accepted only for loopback hosts and single-label hosts (a Compose service name on a private network, such as `http://icetube-sidecar:8080`) | session | The plan asks for HTTPS-only addresses; a companion beside Jellyfin on a private Compose network has no certificate |
| D7 | 2026-12-26 | Plug-in and companion versions match when major and minor are equal; a patch or pre-release difference is not a mismatch | session | Patch releases of either side stay compatible; the settings page warns on a real mismatch |
| D8 | 2026-12-26 | The companion contract: `GET /health` answers 2xx when ready; `GET /version` answers `{"version": "X.Y.Z"}`; the token goes as `Authorization: Bearer` | session | Smallest contract both IceTube's sidecar and IceTune can serve |
| D9 | 2026-12-26 | Plug-in versions are written as icesuite-release's SemVer (`X.Y.Z-alpha.N` / `-beta.N`) and mapped to four parts by the template's build (alpha N → X.Y.Z.N, beta N → X.Y.Z.(100+N)), the same mapping as `publish-jellyfin` | session | One version string from the project file to the channel manifest |
| D10 | 2026-12-26 | Unit tests run on the host in the official .NET 10 SDK container (`scripts/dotnet.sh`); anything with a server runs in the lab | session | No SDK on the host; same arrangement as the SSO fork (its D9) |
| D11 | 2026-12-26 | Tests use xUnit v3 and NSubstitute | session | Same as the SSO fork, so IceSuite's Jellyfin code shares one test stack |
| D13 | 2026-12-26 | The P1 gate uses the shared Jellyfin 12 and leaves it as it found it: the channel, plug-in and test user it adds are removed and the server restarted; labkit's matrix holds `jf12` for the run | session | The brief names the shared server guest; others' tests must not see the gate's plug-in |
| D14 | 2026-12-26 | The companion HttpClient never follows redirects (`AllowAutoRedirect = false`); a redirect shows as an unhealthy companion | session (coordinator's review) | The bearer token must never be carried to another address |
| D12 | 2026-12-26 | devkit 1.2.0 shims (`scripts/lab.sh`, `scripts/pii.sh`) instead of copied scripts | session | Suite rule: pin devkit 1.2.0 |
| D15 | 2026-12-27 | 1.0 accepted (P4) and tagging approved: `v1.0.0` on this repository and a local `v1.0.0` on the private deployment; the deployment decisions logged there stand as written. Publishing through the Jellyfin plug-in channel is a later, separate step | **owner** (relayed by the coordinating session) | "Accept, tag both", 27 Dec 2026 |
| D16 | 2026-12-27 | 1.0.0 is the template package's version (`IceSuite.Jellyfin.Templates.csproj`). The content's `IceSuiteVersion` (`0.1.0-alpha.1`) stays: it is the version a newly made plug-in starts at, and the version CI builds the template's own content at for the test channel | session (owner may veto) | icesuite-release's Jellyfin builds accept only `X.Y.Z-alpha.N` and `X.Y.Z-beta.N`, so a stable plug-in version has no channel yet; a new plug-in should not start at 1.0 |
| D17 | 2026-12-27 | Hold the template's `v1.0.0` tag until the P4 gate passes: IceTube's plug-in builds on the template in a trial branch. The 1.0.0 package version (merged as 66ff55d) stays; the private deployment's local `v1.0.0` is not affected | **owner** (relayed by the coordinating session) | "Hold for the trial", 27 Dec 2026; the trial had not run |
| D18 | 2026-12-27 | P4 gate passed: IceTube's plug-in built on the template from 66ff55d with nothing hand-patched (Release, 0 warnings, 102/102 tests). The hold in D17 is lifted, and the coordinator pushed `v1.0.0` on 66ff55d. The trial's five template findings go to a 1.1 backlog in `docs/PLAN.md`. Publishing through the Jellyfin plug-in channel stays a later step for the owner | coordinating session, carrying out the owner's "Hold for the trial" | `Stealthx3/icetube` `trial/server-template-1.0` (32587f9), `docs/trials/server-template-1.0.md` |

## Action log

### P0 (26 Dec 2026)
- Repository created locally on `p0/repository`; standards vendored (PII v1.1, Repo Structure v1.1, Token Usage v1.3,
  VM Lab v1.4); devkit 1.2.0 pinned. Creating `Stealthx3/icesuite-server` is the owner's: parked in the sitting queue.

### P1 (26 Dec 2026)
- Template written on `p1/template`. `template/test-template.sh` passes in the official SDK 10 container: pack,
  install, make `IceProbe`, 47/47 tests, version mapping (alpha, beta, and three refused forms), publish.
- P1 gate passed in the lab, 15/15 (`docs/lab/EVIDENCE-2026-12-26.md`).
- Companion client hardened: no automatic redirects, two tests (49 in all); stray `.pyc` files untracked, `__pycache__/` ignored.

### P4 (27 Dec 2026)
- Owner accepted 1.0 (D15). `release/1.0.0`: template package 1.0.0, changelog, plan. The coordinator merges it and
  pushes `v1.0.0`.
- `release/1.0.0` merged as 66ff55d (icesuite-server#1, CI green). The private deployment is tagged `v1.0.0` locally.
- Owner held this repository's `v1.0.0` for the P4 trial (D17); the coordinator asked the IceTube session to run it.
- P4 trial passed in the IceTube session (D18); the coordinator pushed `v1.0.0` on 66ff55d. The trial's five findings
  are the 1.1 backlog in `docs/PLAN.md`.
