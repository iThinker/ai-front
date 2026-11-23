# Contributing

Read [AGENTS.md](AGENTS.md), the [AI-front spec](docs/spec/README.md), and [progress](docs/PROGRESS.md). Keep changes small and checkpoint completed work. Do not introduce a hosted dependency, live provider request or paid service into the default test workflow.

The active test app uses .NET 8; headless browser tests use isolated Python/Playwright dependencies. See [README](README.md) and [testing](docs/testing/aifront.md). Offline tests require no account, API key or AI usage. Do not commit generated caches, credentials, personal paths or private transcripts. Legacy engine assets retain their metadata.

Keep credentials out of frontend state and settings. Public contract changes must update the [specification](docs/spec/contracts.md) and a meaningful regression test. Separate test-only facilities from production behavior. Describe checks actually run; a local fixture pass is not provider-account or platform qualification.

Document public APIs and user-visible behavior, not implementation details. Before pushing, run the focused tests and `git diff --check`. Use ordinary Git commits; no paid CI or required GitHub feature is assumed.

Keep machine-specific tool paths in environment variables or ignored local settings.
Review `git diff --cached` and the [publication checklist](docs/release/public-readiness.md)
before sharing a release. Never upload the whole working directory: ignored files
can contain accounts, drafts, private evidence and local backups.

