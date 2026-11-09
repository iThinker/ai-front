#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 2 ]]; then
    echo "Usage: $0 /absolute/path/to/dotnet /absolute/path/to/tModLoader-release" >&2
    exit 2
fi
repo_dir="$(cd "$(dirname "$0")/../.." && pwd)"
dotnet="$1"
loader="$2"
[[ "$dotnet" = /* && -x "$dotnet" && "$loader" = /* && -f "$loader/tModLoader.dll" ]] || {
    echo "Provide absolute paths to a .NET 8 SDK executable and tModLoader release." >&2
    exit 1
}
mkdir -p "$repo_dir/.local/showcase-artifacts" "$repo_dir/.local/test-results"
stage="$(mktemp -d "$repo_dir/.local/terraria-package.XXXXXX")"
trap 'rm -rf "$stage"' EXIT
export TMPDIR=/tmp

{
    "$dotnet" --version
    "$dotnet" build "$repo_dir/mods/terraria/Compile.csproj" -p:TmlReferenceDir="$loader" --nologo
    "$dotnet" build "$repo_dir/transports/dotnet/GameChat.Cli/GameChat.Cli.csproj" -c Release -f net8.0 --nologo
    mkdir -p "$stage/ModSources/GameChatTerraria/lib" "$stage/save"
    cp -R "$repo_dir/mods/terraria/GameChatTerraria/." "$stage/ModSources/GameChatTerraria/"
    cp "$repo_dir/transports/dotnet/GameChat.Cli/bin/Release/net8.0/GameChat.Cli.dll" "$stage/ModSources/GameChatTerraria/lib/"
    cd "$loader"
    "$dotnet" tModLoader.dll -server -build "$stage/ModSources/GameChatTerraria" -tmlsavedirectory "$stage/save"
    test -f "$stage/save/Mods/GameChatTerraria.tmod"
    cp "$stage/save/Mods/GameChatTerraria.tmod" "$repo_dir/.local/showcase-artifacts/GameChatTerraria.tmod"
    shasum -a 256 "$repo_dir/.local/showcase-artifacts/GameChatTerraria.tmod"
} 2>&1 | tee "$repo_dir/.local/test-results/terraria-package.log"
