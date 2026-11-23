#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
dotnet_path="${AIFRONT_DOTNET:-dotnet}"
if ! command -v "$dotnet_path" >/dev/null 2>&1; then
  echo "A .NET 8 SDK is required. Install dotnet on PATH or set AIFRONT_DOTNET to its executable (not found: $dotnet_path)." >&2
  exit 1
fi
TMPDIR="${TMPDIR:-/tmp}" "$dotnet_path" build "$root/src/AIFront.Providers.Cli/AIFront.Providers.Cli.csproj" -c Release -f netstandard2.1 --nologo -v:q
TMPDIR="${TMPDIR:-/tmp}" "$dotnet_path" build "$root/src/AIFront.Providers.ChatGpt/AIFront.Providers.ChatGpt.csproj" -c Release -f netstandard2.1 --nologo -v:q
python3 "$root/scripts/stage-unity-libraries.py" "$root" "${1:-$root/.local/unity-aifront-libraries}"
