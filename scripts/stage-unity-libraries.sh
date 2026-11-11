#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
dotnet_path="${AIFRONT_DOTNET:-dotnet}"
if ! command -v "$dotnet_path" >/dev/null 2>&1 && [[ -x /Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet ]]; then
  dotnet_path=/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet
fi
TMPDIR="${TMPDIR:-/tmp}" "$dotnet_path" build "$root/src/AIFront.Providers.Cli/AIFront.Providers.Cli.csproj" -c Release -f netstandard2.1 --nologo -v:q
python3 "$root/scripts/stage-unity-libraries.py" "$root" "${1:-$root/.local/unity-aifront-libraries}"
