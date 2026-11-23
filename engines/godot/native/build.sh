#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
repo="$(cd "$root/../.." && pwd)"
godot="${GODOT:-godot}"
if ! command -v "$godot" >/dev/null 2>&1; then
  echo "Set GODOT to a Godot 4.7+ editor executable." >&2
  exit 1
fi
godot="$(command -v "$godot")"
godot="$(cd "$(dirname "$godot")" && pwd)/$(basename "$godot")"
work="$(mktemp -d "${TMPDIR:-/tmp}/aifront-godot-native.XXXXXX")"
trap 'rm -rf "$work"' EXIT
(cd "$work" && "$repo/scripts/run-godot-quiet.sh" "$godot" --headless --dump-gdextension-interface)
output="$root/addons/game_chat/native/libaifront_credentials.dylib"
xcrun clang -std=c11 -Wall -Wextra -Werror -Wno-deprecated-declarations -O2 -dynamiclib \
  -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 -fvisibility=hidden \
  -framework Security -framework CoreFoundation -I "$work" \
  -install_name @rpath/libaifront_credentials.dylib "$root/native/credentials.c" -o "$output"
codesign --force --sign - "$output"
file "$output"
