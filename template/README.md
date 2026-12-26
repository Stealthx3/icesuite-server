# The `icesuite-jellyfin-plugin` template

```bash
dotnet new install ./template            # from this repository (or the IceSuite.Jellyfin.Templates package)
dotnet new icesuite-jellyfin-plugin -n IceSomething [--version 0.1.0-alpha.1]
```

`-n` names everything: the folder, `IceSomething.slnx`, `src/IceSomething.Plugin`, the namespace, the REST route
(`/IceSomething/...`), the settings page and the CI slug (`icesomething`). Each plug-in made gets a new permanent GUID.

`content/` is the template's source and is a plug-in in its own right (named `IceSample`), so it builds and tests as
it stands: `cd template/content && dotnet test`. What a made plug-in contains: [`content/README.md`](content/README.md).

## Tests

`template/test-template.sh [NAME] [VERSION]` packs the template, installs it into a throwaway template home, makes a
plug-in, builds it, runs its tests, checks the version mapping (alpha N → X.Y.Z.N, beta N → X.Y.Z.(100+N), anything
else fails) and publishes it to `dist/NAME`. Without a .NET SDK on the machine it runs the official SDK container.

## Conventions every IceSuite plug-in keeps

- Jellyfin 12.x only: packages 12.0.0 with runtime assets excluded, `targetAbi` 12.0.0.0, .NET 10.
- The version as icesuite-release writes it, in `Directory.Build.props`.
- Endpoints behind Jellyfin's policies (`[Authorize]`, `Policies.RequiresElevation`); clients send the current
  `Authorization: MediaBrowser Token="…"` header.
- Companion problems shown with the same states and wording (`CompanionState`).
