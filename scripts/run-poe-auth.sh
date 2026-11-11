#!/bin/sh
set -eu
repo_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
if [ -z "${AIFRONT_POE_CLIENT_ID:-}" ] && [ -f "$repo_dir/.local/poe-auth/client-id.txt" ]; then
    AIFRONT_POE_CLIENT_ID=$(tr -d '\r\n' < "$repo_dir/.local/poe-auth/client-id.txt")
    export AIFRONT_POE_CLIENT_ID
fi
if [ -z "${AIFRONT_POE_CLIENT_ID:-}" ]; then
    echo 'Set AIFRONT_POE_CLIENT_ID or .local/poe-auth/client-id.txt to the public client ID.' >&2
    exit 1
fi
dotnet_bin=${AIFRONT_DOTNET:-$(command -v dotnet || true)}
if [ -z "$dotnet_bin" ]; then
    for candidate in /Applications/Unity/Hub/Editor/*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet; do
        if [ -x "$candidate" ]; then dotnet_bin=$candidate; break; fi
    done
fi
if [ -z "$dotnet_bin" ]; then
    echo 'A .NET 8 SDK is required. Install it or set AIFRONT_DOTNET.' >&2
    exit 1
fi
export TMPDIR=${AIFRONT_TMPDIR:-/tmp}
exec "$dotnet_bin" run --project "$repo_dir/apps/AIFront.PoeAuthProbe"
