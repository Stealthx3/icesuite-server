# icesuite-server

The server side of IceSuite's shared foundations, public part: a `dotnet new` template that makes a working IceSuite
plug-in for Jellyfin 12.x on .NET 10. IceTube's plug-in and IceTune's Jellyfin add-on are built on it. Each plug-in
it makes has a settings page in the IceSuite look, a REST controller behind Jellyfin's own authorization, a typed link
to a companion container beside Jellyfin, a scheduled-task example, tests, and CI through icesuite-release's Jellyfin
channel.

## Goals

- `dotnet new icesuite-jellyfin-plugin -n IceSomething` makes a plug-in that builds, passes its tests and installs
  from IceSuite's test channel without edits.
- Every IceSuite plug-in shows companion-container problems (unreachable, unhealthy, wrong version) the same way.
- Done for 1.0 when IceTube's plug-in builds on the template in a trial branch.

## Screenshots

![Mockup: a terminal making a plug-in with dotnet new icesuite-jellyfin-plugin, then building and testing it](docs/images/template-session.svg)

*Mockup*

## Features

- `dotnet new icesuite-jellyfin-plugin`: plug-in class, configuration, manifest, Jellyfin 12 target ABI
- Version scheme mapped the way icesuite-release's `publish-jellyfin` maps it (`X.Y.Z-alpha.N` → `X.Y.Z.N`)
- Dashboard settings page in the IceSuite look, with validation (HTTPS-only companion addresses)
- REST controller with one endpoint for signed-in users and one for administrators
- Companion-container link: address, token and expected version; health and version calls; a mismatch warning
- Scheduled task example: cache expiry
- Unit tests, a template test that makes, builds and tests a fresh plug-in, and CI for the made plug-in

## Getting started

```bash
dotnet new install IceSuite.Jellyfin.Templates   # or: dotnet new install ./template
dotnet new icesuite-jellyfin-plugin -n IceSomething
cd IceSomething && dotnet test
```

See [`template/README.md`](template/README.md) for what the made plug-in contains and how to release it.

## Documentation

- [Plan](docs/PLAN.md)
- [Decision & action log](docs/DECISIONS.md)
- [Changelog](docs/CHANGELOG.md)
- [Lab](docs/LAB.md) and [usage plan](docs/USAGE-PLAN.md)
- Standards in force: [`docs/standards/`](docs/standards/)

## License

[GPL-3.0](LICENSE)
