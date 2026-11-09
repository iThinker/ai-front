#!/usr/bin/env bash
set -euo pipefail

repo_dir="$(cd "$(dirname "$0")/../.." && pwd)"
save_dir="$repo_dir/.local/terraria-smoke"
artifact="$repo_dir/.local/showcase-artifacts/GameChatTerraria.tmod"

[[ -f "$artifact" ]] || {
    echo "Build the Terraria artifact first: $artifact" >&2
    exit 1
}
if [[ -e "$save_dir" && ! -f "$save_dir/.gamechat-isolated-profile" ]]; then
    echo "Refusing to use an unmarked directory: $save_dir" >&2
    exit 1
fi
mkdir -p "$save_dir/Mods"
touch "$save_dir/.gamechat-isolated-profile"
cp "$artifact" "$save_dir/Mods/GameChatTerraria.tmod"
printf '["GameChatTerraria"]\n' > "$save_dir/Mods/enabled.json"
printf 'Set tModLoader Steam launch options to: -tmlsavedirectory "%s"\n' "$save_dir"
