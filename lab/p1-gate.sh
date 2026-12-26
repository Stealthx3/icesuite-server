#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# P1 gate: a plug-in made from the template installs on a Jellyfin 12 test server from the test channel, saves its
# settings, and refuses its admin endpoint to an ordinary user. Then everything the gate added is taken away again.
#
# The server is icesuite-lab's shared Jellyfin 12 (jf12) in the shared server guest, used only through labkit's
# commands: `server up`, `server url`, `server creds --pipe` (the generated admin sign-in goes straight into the gate's
# stdin, never shown or stored). Run it under labkit's matrix, which holds jf12 for the whole run:
#   ICESUITE_DEVKIT=<icesuite-devkit> node <icesuite-lab>/bin/labkit.mjs matrix lab-matrix.json
#
# Needs: docker (the SDK container), python3, zip; icesuite-release and icesuite-lab checkouts beside this repository
# (or ICESUITE_RELEASE, ICESUITE_LAB). The test channel is a throwaway icesuite-release site that
# `publish-jellyfin --dry-run` writes, served from this host on the address the guest reaches it by.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"; cd "$root"
REL="${ICESUITE_RELEASE:-$root/../icesuite-release}"; LABKIT="${ICESUITE_LAB:-$root/../icesuite-lab}"
DEVKIT="${ICESUITE_DEVKIT:-$root/../icesuite-devkit}"
NAME="${GATE_NAME:-IceProbe}"; VERSION="${GATE_VERSION:-0.1.0-alpha.1}"
labkit() { (cd "$LABKIT" && SSH_AUTH_SOCK= ICESUITE_ROOT="$LABKIT" ICESUITE_DEVKIT="$DEVKIT" node "$LABKIT/bin/labkit.mjs" "$@"); }

echo "== Make $NAME $VERSION from the template"
template/test-template.sh "$NAME" "$VERSION" | grep -E '^(  ok|template test)'
guid="$(sed -n 's/.*PluginId = Guid.Parse("\([0-9a-f-]*\)").*/\1/p' "dist/$NAME-src/src/$NAME.Plugin/Plugin.cs")"

echo "== Pack it as icesuite-release's jellyfin-plugin.yml does (zip + meta.json)"
python3 lab/pack.py "dist/$NAME" "$NAME" "$(echo "$NAME" | tr 'A-Z' 'a-z')" "$guid" "$VERSION" dist

echo "== Jellyfin 12 in the shared server guest"
labkit server up jellyfin@12 >/dev/null   # its output names the guest address: kept out of logs
url="$(labkit server url jellyfin@12 | tail -1 | tr -d '\r')"
echo "   server: (from labkit server url)"
labkit server creds --pipe jf12 | python3 lab/p1-gate.py --server "$url" --zip "dist/$(echo "$NAME" | tr 'A-Z' 'a-z')_"*.zip \
  --version "$VERSION" --guid "$guid" --name "$NAME" --release "$REL"
