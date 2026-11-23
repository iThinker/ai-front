#!/usr/bin/env bash
# Test-only macOS launcher. Never changes the original engine or OS crash settings.
main() {
  set -euo pipefail
  if [[ $# -lt 1 ]]; then
    echo "Usage: $0 <Godot executable or exported QA executable> [arguments...]" >&2
    exit 64
  fi
  if [[ $(uname -s) != Darwin ]]; then
    echo "The quiet Godot crash guard requires macOS." >&2
    exit 69
  fi
  root="$(cd "$(dirname "$0")/.." && pwd)"
  engine="$1"
  shift
  if [[ ! -x "$engine" ]]; then
    echo "Godot executable is missing or not executable: $engine" >&2
    exit 66
  fi
  engine="$(cd "$(dirname "$engine")" && pwd)/$(basename "$engine")"
  state="$root/.local/godot-test-guard"
  mkdir -p "$state"
  guard="$state/crash_guard-universal.dylib"
  if [[ ! -f "$guard" || "$root/scripts/godot-test/crash_guard.c" -nt "$guard" ]]; then
    temporary="$state/crash_guard.$$.dylib"
    cc -std=c11 -Wall -Wextra -Werror -O2 -arch arm64 -arch x86_64 -dynamiclib "$root/scripts/godot-test/crash_guard.c" -o "$temporary"
    codesign --force --sign - "$temporary" >/dev/null 2>&1
    mv -f "$temporary" "$guard"
  fi
  probe_dir="$(mktemp -d "$state/probe.XXXXXX")"
  marker="$probe_dir/ready"
  trap 'rm -rf "$probe_dir"' EXIT
  injected="$guard${DYLD_INSERT_LIBRARIES:+:$DYLD_INSERT_LIBRARIES}"
  probe() {
    rm -f "$marker"
    if ! env DYLD_INSERT_LIBRARIES="$injected" AIFRONT_GODOT_GUARD_MARKER="$marker" "$engine" --disable-crash-handler --version >"$probe_dir/version.log" 2>&1; then
      return 1
    fi
    [[ -s "$marker" ]] || return 1
    local ready
    IFS= read -r ready < "$marker"
    [[ "$ready" == AIFRONT_GODOT_GUARD_READY\ pid=* ]]
  }
  copy_for_testing() {
    # Hardened executables may reject injection. Re-sign only an isolated test copy.
    copy_dir="$(mktemp -d "$state/copy.XXXXXX")"
    case "$engine" in
      *.app/Contents/MacOS/*)
        bundle="${engine%/Contents/MacOS/*}"
        copied="$copy_dir/$(basename "$bundle")"
        ditto "$bundle" "$copied"
        engine="$copied/${engine#"$bundle/"}"
        codesign --force --deep --options 0 --sign - "$copied" >"$copy_dir/codesign.log" 2>&1
        ;;
      *)
        copied="$copy_dir/$(basename "$engine")"
        cp -p "$engine" "$copied"
        engine="$copied"
        codesign --force --options 0 --sign - "$engine" >"$copy_dir/codesign.log" 2>&1
        ;;
    esac
    echo "Using isolated ad-hoc-signed Godot test copy: $engine" >&2
  }
  signature="$(codesign -dv --verbose=2 "$engine" 2>&1 || true)"
  if [[ "$signature" == *"flags="*"runtime"* ]]; then
    entitlements="$(codesign -d --entitlements :- "$engine" 2>/dev/null || true)"
    for key in com.apple.security.cs.allow-dyld-environment-variables com.apple.security.cs.disable-library-validation; do
      value="$(/usr/libexec/PlistBuddy -c "Print :$key" /dev/stdin <<< "$entitlements" 2>/dev/null || true)"
      if [[ "$value" != true ]]; then
        copy_for_testing
        break
      fi
    done
  fi
  if ! probe; then
    copy_for_testing
    if ! probe; then
      cat "$probe_dir/version.log" >&2
      echo "Crash guard handshake failed; no test was launched. Test copy: $copy_dir" >&2
      exit 125
    fi
  fi
  echo "Godot crash guard handshake verified; fatal signals become nonzero test exits." >&2
  set +e
  env DYLD_INSERT_LIBRARIES="$injected" AIFRONT_GODOT_GUARD_MARKER="$marker" "$engine" --disable-crash-handler "$@"
  status=$?
  set -e
  exit "$status"
}
main "$@"
