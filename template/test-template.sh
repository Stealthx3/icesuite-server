#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# The template test: pack the template, install it into a throwaway dotnet home, make a fresh plug-in with
# `dotnet new icesuite-jellyfin-plugin`, build it, run its tests, check the version mapping, and publish it to dist/.
#
#   template/test-template.sh [NAME] [VERSION]      (defaults: IceProbe 0.1.0-alpha.1)
#
# Uses `dotnet` when it is installed (CI), otherwise scripts/dotnet.sh (the official SDK container).
# Output: dist/<name>/ (the plug-in's publish folder) and dist/<name>-src/ (the made source tree).
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/.." && pwd)"
NAME="${1:-IceProbe}"; VERSION="${2:-0.1.0-alpha.1}"
work="$root/.cache/template-test"; out="$root/dist"
rm -rf "$work" "$out/$NAME" "$out/$NAME-src"; mkdir -p "$work" "$out"
if command -v dotnet >/dev/null 2>&1; then
  dn() { DOTNET_CLI_HOME="$work/home" DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet "$@"; }
  W="$work"; O="$out"; T="$here"
else
  # In the container the repository is /src; the throwaway home is inside .cache, mounted as /src/.cache.
  dn() { DOTNET_WORK="$root" "$root/scripts/dotnet.sh" "$@"; }
  W="/src/.cache/template-test"; O="/src/dist"; T="/src/template"
fi
ok() { printf '  ok  %s\n' "$*"; }
cd "$root"

echo "Pack the template"
dn pack "$T/IceSuite.Jellyfin.Templates.csproj" -c Release -o "$W/pkg" -nologo -v q >/dev/null
pkg="$(cd "$work/pkg" && ls IceSuite.Jellyfin.Templates.*.nupkg)"; ok "$pkg"

echo "Make $NAME $VERSION"
# A separate template home, so the machine's own templates are untouched.
dn new install "$W/pkg/$pkg" --debug:custom-hive "$W/hive" >/dev/null
dn new icesuite-jellyfin-plugin -n "$NAME" --version "$VERSION" -o "$W/$NAME" --debug:custom-hive "$W/hive" >/dev/null
src="$work/$NAME"
test -f "$src/src/$NAME.Plugin/$NAME.Plugin.csproj" && ok "project src/$NAME.Plugin"
! grep -rIl "IceSample\|icesample\|89b5dbbc-44f1-4d51-ad64-fc7716807ade" "$src" && ok "no template names or GUID left"
guid="$(sed -n 's/.*PluginId = Guid.Parse("\([0-9a-f-]*\)").*/\1/p' "$src/src/$NAME.Plugin/Plugin.cs")"
grep -q "$guid" "$src/src/$NAME.Plugin/Configuration/configPage.html" && ok "new GUID $guid, same in the settings page"

echo "Build and test"
(cd "$src" && dn test 2>&1 | tail -6)
dn publish "$W/$NAME/src/$NAME.Plugin" -c Release -o "$O/$NAME" -nologo -v q >/dev/null
rm -f "$out/$NAME"/*.deps.json

echo "Version mapping"
expect() { # version -> four-part, or "error"
  local got
  if got="$(dn msbuild "$W/$NAME/src/$NAME.Plugin" -nologo -getProperty:IcePluginVersion -p:IceSuiteVersion="$1" 2>/dev/null)"; then :; else got=""; fi
  got="${got//[$'\r\n ']}"; [ -z "$got" ] && got=error
  [ "$got" = "$2" ] || { echo "FAIL  $1 -> $got, expected $2" >&2; exit 1; }
  ok "$1 -> $2"
}
expect 0.1.0-alpha.1 0.1.0.1
expect 1.2.3-beta.4 1.2.3.104
expect 1.2.3-alpha.99 1.2.3.99
expect 1.2.3 error
expect 1.2.3-rc.1 error
expect 1.2.3-alpha.100 error
want="$(dn msbuild "$W/$NAME/src/$NAME.Plugin" -nologo -getProperty:IcePluginVersion -p:IceSuiteVersion="$VERSION" | tr -d '\r\n ')"
test -f "$out/$NAME/$NAME.Plugin.dll" && ok "published $NAME.Plugin.dll ($want) to dist/$NAME"
cp -r "$src" "$out/$NAME-src"
rm -rf "$out/$NAME-src"/{src,tests}/*/{bin,obj} "$out/$NAME-src"/tests/*/TestResults
echo "template test: pass"
