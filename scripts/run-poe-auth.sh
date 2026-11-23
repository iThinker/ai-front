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
dotnet_bin=${AIFRONT_DOTNET:-dotnet}
if ! command -v "$dotnet_bin" >/dev/null 2>&1; then
    echo "A .NET 8 SDK is required. Install dotnet on PATH or set AIFRONT_DOTNET to its executable (not found: $dotnet_bin)." >&2
    exit 1
fi
export TMPDIR=${AIFRONT_TMPDIR:-${TMPDIR:-/tmp}}
exec "$dotnet_bin" run --project "$repo_dir/apps/AIFront.PoeAuthProbe"
