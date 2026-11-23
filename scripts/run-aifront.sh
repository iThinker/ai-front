#!/bin/sh
set -eu
repo_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
dotnet_bin=${AIFRONT_DOTNET:-dotnet}
if ! command -v "$dotnet_bin" >/dev/null 2>&1; then
    echo "A .NET 8 SDK is required. Install dotnet on PATH or set AIFRONT_DOTNET to its executable (not found: $dotnet_bin)." >&2
    exit 1
fi
export TMPDIR=${AIFRONT_TMPDIR:-${TMPDIR:-/tmp}}
exec "$dotnet_bin" run --project "$repo_dir/apps/AIFront.TestApp" -- --urls http://127.0.0.1:5187 "$@"
