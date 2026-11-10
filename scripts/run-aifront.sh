#!/bin/sh
set -eu
repo_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
if [ -n "${AIFRONT_DOTNET:-}" ]; then
    dotnet_bin=$AIFRONT_DOTNET
elif command -v dotnet >/dev/null 2>&1; then
    dotnet_bin=$(command -v dotnet)
else
    dotnet_bin=
    for candidate in /Applications/Unity/Hub/Editor/*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet; do
        if [ -x "$candidate" ]; then dotnet_bin=$candidate; break; fi
    done
    if [ -z "$dotnet_bin" ]; then
        echo 'A .NET 8 SDK is required. Install it or set AIFRONT_DOTNET.' >&2
        exit 1
    fi
fi
export TMPDIR=${AIFRONT_TMPDIR:-/tmp}
exec "$dotnet_bin" run --project "$repo_dir/apps/AIFront.TestApp" -- --urls http://127.0.0.1:5187 "$@"
