#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
output="$root/.local/godot-test-guard/verification"
mkdir -p "$output"
cc -std=c11 -Wall -Wextra -Werror "$root/scripts/godot-test/probe.c" -o "$output/probe"
set +e
"$root/scripts/run-godot-quiet.sh" "$output/probe" >"$output/abort.log" 2>&1
abort_status=$?
"$root/scripts/run-godot-quiet.sh" "$output/probe" --exit-seven >"$output/exit.log" 2>&1
exit_status=$?
set -e
if [[ $abort_status != 134 || $exit_status != 7 ]]; then
  cat "$output/abort.log" "$output/exit.log" >&2
  echo "Guard verification failed: abort=$abort_status, ordinary exit=$exit_status" >&2
  exit 1
fi
if ! /usr/bin/grep -q 'fatal signal 06; exiting without crash report' "$output/abort.log" ||
   ! /usr/bin/grep -q 'Synthetic preserved stdout' "$output/exit.log"; then
  echo "Guard verification diagnostics/stdout missing." >&2
  exit 1
fi
printf 'PASS: verified handshake before synthetic SIGABRT; ordinary exit 134; stdout and exit 7 preserved.\n'
cat "$output/abort.log"
