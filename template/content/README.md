# IceSample

An IceSuite plug-in for Jellyfin 12.x, made from icesuite-server's `icesuite-jellyfin-plugin` template.

## Layout

| Path | What it is |
| --- | --- |
| `src/IceSample.Plugin/Plugin.cs` | The plug-in: its permanent ID, name, settings and dashboard page. Never change the ID after the first release |
| `src/IceSample.Plugin/Configuration/` | Settings (`PluginConfiguration.cs`), their validation (`ConfigurationValidator.cs`) and the settings page (`configPage.html`) |
| `src/IceSample.Plugin/Api/IceSampleController.cs` | REST endpoints: `GET /IceSample/Status` for any signed-in user, `GET /IceSample/Companion` for administrators |
| `src/IceSample.Plugin/Companion/` | The companion-container link: address, token and expected version; `GET /health` and `GET /version` |
| `src/IceSample.Plugin/Tasks/CacheExpiryTask.cs` | A scheduled task (Dashboard → Scheduled Tasks) that expires old cache files |
| `tests/IceSample.Plugin.Tests/` | Unit tests (xUnit v3) |
| `Directory.Build.props` | The version (`IceSuiteVersion`) and its mapping to Jellyfin's four parts |
| `.github/workflows/ci.yml` | Tests, icesuite-release's `jellyfin-plugin.yml` build, and an install test on Jellyfin 12 |

## Version

Write the version the way icesuite-release does, in `Directory.Build.props`: `X.Y.Z-alpha.N` or `X.Y.Z-beta.N`
(N from 1 to 99). The build maps it to Jellyfin's four parts as `publish-jellyfin` does: alpha N → `X.Y.Z.N`, beta N →
`X.Y.Z.(100+N)`. Any other form fails the build.

## Companion container

A companion answers two calls, both with the token as `Authorization: Bearer <token>`:

- `GET /health`: 2xx when ready.
- `GET /version`: `{"version": "X.Y.Z"}`. The plug-in warns when its major and minor version differ from the expected
  version (by default the plug-in's own).

Addresses must be `https://`, except a loopback host or a single-label container name on a private network
(`http://icesample-companion:8080`).

## Calling the endpoints

Jellyfin 12 accepts only the current header:

```bash
curl -H 'Authorization: MediaBrowser Token="<access token>"' https://jellyfin.example.test/IceSample/Status
```

## Build and test

```bash
dotnet test
dotnet publish src/IceSample.Plugin -c Release -o dist
```

To try it by hand, copy `dist/IceSample.Plugin.dll` into a folder under the server's `plugins/` and restart Jellyfin.
Releases go through icesuite-release's Jellyfin channel (alpha and beta test channels).

## License

[GPL-3.0](LICENSE), as Jellyfin plug-ins link against Jellyfin's GPL libraries.
