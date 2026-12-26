#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-or-later
# Run the .NET 10 SDK from the official container image, so the host needs no SDK. Runs in the current folder, which
# must be inside this repository (or DOTNET_WORK, a folder to mount instead).
# Usage: scripts/dotnet.sh <dotnet arguments>   e.g. (cd template/content && ../../scripts/dotnet.sh test)
set -euo pipefail
root="${DOTNET_WORK:-$(cd "$(dirname "$0")/.." && pwd)}"
case "$PWD/" in "$root"/*) rel="${PWD#"$root"}" ;; *) echo "dotnet.sh: run inside $root" >&2; exit 2 ;; esac
image="${DOTNET_SDK_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0}"
cache="${DOTNET_CACHE:-$(cd "$(dirname "$0")/.." && pwd)/.cache}"
mkdir -p "$cache/nuget" "$cache/home"
exec docker run --rm \
  --user "$(id -u):$(id -g)" \
  -e HOME=/cache/home -e DOTNET_CLI_HOME=/cache/home \
  -e NUGET_PACKAGES=/cache/nuget \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=1 -e DOTNET_NOLOGO=1 -e DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
  -v "$cache":/cache -v "$root":/src -w "/src$rel" \
  "$image" dotnet "$@"
