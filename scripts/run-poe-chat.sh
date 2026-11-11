#!/bin/sh
set -eu
script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
export AIFRONT_ENTRY_PROVIDER=poe
exec "$script_dir/run-aifront.sh" --urls http://127.0.0.1:5192 "$@"
