#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
output="$root/com.ithinker.gamechat/Runtime/Plugins/macOS/libaifront_process.dylib"
mkdir -p "$(dirname "$output")"
xcrun clang -std=c11 -Wall -Wextra -Werror -O2 -dynamiclib -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 -fvisibility=hidden -install_name @rpath/libaifront_process.dylib "$root/native/aifront_process.c" -o "$output"
codesign --force --sign - "$output"
file "$output"
