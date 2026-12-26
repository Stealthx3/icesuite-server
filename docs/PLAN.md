# icesuite-server: plan

From the suite plan's component page (icesuite-server, Phases). Readiness gates decide when each phase starts;
weeks are forecasts. This repository holds the public part: the Jellyfin plug-in template. The SSO fork is
`icesuite-jellyfin-sso`; the reference home deployment is a private repository that never goes to GitHub.

## P0 Repositories
- [x] Local repository, GPL-3.0, public identity repo-locally, standards vendored, devkit 1.2.0 pinned
- [x] CI through icesuite-release's reusable `jellyfin-plugin.yml` (runs once the remote exists)
- [x] Private deployment repository beside the Keycloak theme, with the theme repository's pre-push guard
- [ ] `Stealthx3/icesuite-server` on GitHub (owner; sitting queue) and CI green there

Gate: CI runs in the public repository, and the private repository refuses a push to any GitHub remote.

## P1 Plug-in template
- [x] `dotnet new icesuite-jellyfin-plugin -n IceSomething`: a plug-in for Jellyfin 12.x on .NET 10
- [x] Plug-in skeleton and manifest: plug-in class, configuration, target ABI 12.0.0.0, icesuite-release's version scheme
- [x] Admin configuration page in the IceSuite look, with validation (HTTPS-only addresses)
- [x] REST controller behind Jellyfin's authorization policies: one user endpoint, one administrator endpoint
- [x] Companion-container link: address, token, expected version; health and version calls; mismatch warning
- [x] Scheduled task example (cache expiry)
- [x] Unit tests in the template, and a template test that makes, builds and tests a fresh plug-in
- [x] Gate in the lab (26 Dec, 15/15, `docs/lab/EVIDENCE-2026-12-26.md`): a plug-in made from the template installs on a Jellyfin 12 test server from the test channel,
      saves its settings, and refuses its admin endpoint to an ordinary user

## P2 SSO fork (done in `icesuite-jellyfin-sso`)
- [x] Moved to .NET 10 and Jellyfin 12.x, K0lin's two fixes ported, gate passed (owner approved 24 Dec)

## P3 Home deployment (private repository)
- [ ] Nginx with certbot; Keycloak on PostgreSQL with the theme; the realm and its clients; the service files; `check.sh`
- [ ] Gate: the whole stack starts in the lab with a local test certificate; IceFin, IceRom, IceTome and IceCloud
      sign in through Keycloak; `check.sh` passes; IceSignal is reachable through the proxy

## P4 1.0 (owner releases)
- [ ] Documentation; the template's 1.0 through the Jellyfin channel; the deployment tagged 1.0
- [ ] Gate: IceTube's plug-in builds on the template in a trial branch
