#!/bin/bash
set -euo pipefail

usage() {
    cat <<'USAGE'
Usage: preflight-macos.sh --engine /absolute/UE_ROOT [--check]
       preflight-macos.sh --engine /absolute/UE_ROOT --output /absolute/NEW_DIRECTORY

Check an explicitly supplied macOS Unreal installation, or run Epic's BuildPlugin
for GameChat on Mac. --check never builds or creates output. Build output must be
a new directory beneath an existing parent, outside the engine and plugin source.
Existing output is never reused or deleted. Failed build output is preserved.
This checks tool presence, not engine/Xcode compatibility or native UI behavior.
USAGE
}

fail() { printf 'Preflight failed: %s\n' "$*" >&2; exit 2; }

engine=''
output=''
check=false
while (($#)); do
    case "$1" in
        --help|-h) usage; exit 0 ;;
        --engine|--output)
            (($# >= 2)) || fail "$1 needs a path."
            case "$1" in --engine) engine="$2" ;; --output) output="$2" ;; esac
            shift 2 ;;
        --check) check=true; shift ;;
        *) fail "Unknown argument: $1 (see --help)." ;;
    esac
done

[[ -n "$engine" ]] || fail 'Supply --engine; no Unreal engine is bundled or auto-installed.'
[[ "$engine" = /* ]] || fail '--engine must be an absolute path.'
[[ "$(uname -s)" = Darwin ]] || fail 'This runner targets macOS only.'
[[ -d "$engine" ]] || fail "Engine root does not exist: $engine. Install/select Unreal through the owner-controlled Epic flow, then rerun."
engine="$(cd "$engine" && pwd -P)"
runner="$engine/Engine/Build/BatchFiles/RunUAT.sh"
[[ -f "$runner" && -x "$runner" ]] || fail "Missing executable: $runner"
[[ -f "$engine/Engine/Build/Build.version" ]] || fail 'Engine/Build/Build.version is missing.'
[[ -d "$engine/Engine/Binaries/Mac/UnrealEditor.app" ]] || fail 'The supplied engine has no macOS UnrealEditor.app.'

developer="$(xcode-select -p 2>/dev/null)" || fail 'Select a full Xcode installation first.'
[[ "$developer" = *.app/Contents/Developer ]] || fail 'Full Xcode is required; Command Line Tools alone are insufficient.'
xcodebuild -version || fail 'Xcode is not ready; owner must finish its setup.'
xcrun --find clang >/dev/null || fail 'Xcode clang is unavailable.'
xcrun --find metal >/dev/null || fail 'Xcode Metal compiler is unavailable; finish the selected engine toolchain requirements.'
xcrun --show-sdk-path >/dev/null || fail 'The macOS SDK is unavailable.'

source_dir="$(cd "$(dirname "$0")/GameChat" && pwd -P)"
plugin="$source_dir/GameChat.uplugin"
[[ -f "$plugin" ]] || fail "Plugin descriptor is missing: $plugin"
printf 'Engine: %s\nPlugin: %s\nTarget: Mac (%s host)\n' "$engine" "$plugin" "$(uname -m)"
cat "$engine/Engine/Build/Build.version"
printf '\nPresence checks passed; verify this engine supports the selected Xcode/SDK.\n'

if [[ -n "$output" ]]; then
    [[ "$output" = /* ]] || fail '--output must be an absolute path.'
    [[ ! -e "$output" && ! -L "$output" ]] || fail 'Output already exists; choose a new directory.'
    parent="$(dirname "$output")"
    name="$(basename "$output")"
    [[ -d "$parent" && "$name" != . && "$name" != .. ]] || fail 'Output needs an existing parent and a new directory name.'
    output="$(cd "$parent" && pwd -P)/$name"
    case "$output/" in
        "$engine/"*|"$source_dir/"*) fail 'Output must be outside the engine and plugin source.' ;;
    esac
fi

if "$check"; then
    printf 'Check only: no build or output creation.\n'
    exit 0
fi
[[ -n "$output" ]] || fail 'Build requires --output pointing to a new directory (or use --check).'
# Reserve only this new output; UAT owns its contents from this point onward.
mkdir "$output" || fail 'Could not reserve fresh output; no build was started.'
printf 'Running BuildPlugin; failed output will remain at %s\n' "$output"
"$runner" BuildPlugin "-Plugin=$plugin" "-Package=$output" -TargetPlatforms=Mac
printf 'BuildPlugin succeeded: compile/package evidence only, not import, UMG, provider or release qualification.\n'
