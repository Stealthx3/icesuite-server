# Changelog

## 1.0.0 (2026-12-27)
First release; the owner accepted it on 27 Dec 2026 (D15). Tagged `v1.0.0` after the P4 trial passed (D17, D18).
- `dotnet new icesuite-jellyfin-plugin` (package `IceSuite.Jellyfin.Templates` 1.0.0) for Jellyfin 12.x on .NET 10:
  settings page with validation, REST controller (one user and one administrator endpoint), companion-container
  link, cache-expiry task, 49 unit tests, the template test, and CI for the made plug-in through icesuite-release.
- The companion client never follows redirects.
- A made plug-in starts at version `0.1.0-alpha.1` on icesuite-release's alpha/beta scheme (D16).
- Lab gate: a made plug-in installs on Jellyfin 12 from a test channel, saves its settings and refuses its
  administrator endpoint to an ordinary user (15/15, `docs/lab/EVIDENCE-2026-12-26.md`).
- Repository: GPL-3.0, standards vendored, devkit 1.2.0 pinned, public on GitHub with CI green.
