# Features

This is a developer build. “Implemented” does not mean live-provider or store qualification has passed. See [test evidence](testing/README.md) and [release requirements](release/asset-store.md).

| Feature | Current state |
| --- | --- |
| One-action Unity launcher setup | Implemented; runtime configuration and example state provider |
| Player-owned chat, outside the game process | Implemented in the local companion; game API cannot read transcripts or provider credentials |
| Provider selection and allowlist | Implemented for the initial providers; expanding through a shared adapter contract |
| ChatGPT personal-account sign-in | Implemented, offline-tested; real-account and distribution validation pending |
| Other providers | Separate [provider pages](providers/README.md) describe actual supported modes and remaining work |
| Developer guidance and game-state snapshots | Implemented; bounded, read-only, previewed, and shared only by player choice |
| Account-specific model choices | Implemented for ChatGPT; no bundled model names or guessed settings |
| Clear conversation and disconnect account | Implemented; local history removed and revocation attempted |
| Progressive replies and Stop button | In progress |
| Standalone companion | Unsigned macOS development bundle built and smoke-tested; store architecture approval remains required |
| Platform support | macOS development checks passed; player-build and other-platform qualification in progress |
| No project backend or telemetry | Implemented |

## Useful additions, in priority order

1. **Stop and recover:** cancel generation, preserve unsent drafts, explain quota/offline errors, never retry a billable request silently. Implementation underway.
2. **Context control:** show what will be shared, clear consent when it changes, provide a spoiler preference, and let the player reset a conversation. Preview/consent/reset exist; spoiler preference is planned.
3. **Installation and diagnostics:** remove the Python prerequisite, verify bridge compatibility, report missing platform components without exposing private data. Packaging/diagnostics underway.
4. **Account convenience:** optional OS credential vault and explicit account switching after privacy, provider and distribution boundaries are approved. Memory-only is the current default.
5. **Live game queries:** authenticated, read-only state requests after snapshot integration is qualified. No arbitrary file access, shell execution, or public tunnel.

Voice, screenshots, write-capable game tools, and developer-funded bots are outside the first release.
