# Contributing

Read [AGENTS.md](AGENTS.md), the [plan](docs/PLAN.md), and [progress](docs/PROGRESS.md). Keep changes small and checkpoint completed work. Do not introduce a hosted dependency, live provider test, or paid service into the default workflow.

Use Python 3.9+ for the development companion and Unity 6 for the Unity package. Local verification and setup commands are in [README](README.md). Tests use fake provider responses: no account, API key, or AI usage is required. Commit Unity `.meta` files alongside their assets; do not commit Unity caches, credentials, or chat transcripts.

Keep the engine adapter free of provider credentials and conversation content. Changes to the public bridge must update its [contract](docs/PLAN.md#local-bridge-v1-public-integration-contract) and add a meaningful regression test. Describe platform checks actually run; compiling on macOS is not Windows, mobile, or console validation.

Document public APIs and user-visible behavior, not implementation details. Before pushing, run the focused tests and `git diff --check`. Use ordinary Git commits; no paid CI or required GitHub feature is assumed.

