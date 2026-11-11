#!/bin/sh
# Test-only official-client protocol fixture; never contacts a provider.
case "$*" in
  --version) echo 'codex-cli 0.0.0'; exit 0 ;;
  'exec --help') echo '--json --ephemeral --ignore-user-config --skip-git-repo-check --sandbox --disable'; exit 0 ;;
  'login status') echo 'Logged in using ChatGPT'; exit 0 ;;
esac
[ "$1" = '-a' ] && [ "$2" = 'never' ] && [ "$3" = 'exec' ] || exit 2
payload=$(cat)
case "$payload" in
  *slow*) sleep 30 ;;
esac
printf '%s\n' '{"type":"thread.started"}' '{"type":"turn.started"}' '{"type":"item.completed","item":{"type":"agent_message","text":"Native installed-client fixture passed."}}' '{"type":"turn.completed"}'
