# AI-front test app

This is a local frontend test harness for the reusable AI-front core, not a production or hosted backend. It defaults to offline fixtures; the badge remains visible in both modes. Fixture replies are simulated and do not establish provider account access.

Run from the repository root with the .NET 8 SDK:

```sh
./scripts/run-aifront.sh
```

The launcher uses `AIFRONT_DOTNET`, a `dotnet` on PATH, or an available Unity SDK, in that order. Open http://127.0.0.1:5187. The harness trusts one local test session shared by all tabs; only use it on a trusted computer and close it when finished. It rejects foreign Host and Origin headers and requires a custom header on mutations. It does not support remote access or serve as a security boundary against other local processes. Do not enter credentials into the app or developer controls.

Developer tools sit outside the frontend. Context and guidance are automatically captured on open and before sending, without a review step. Scenarios exercise success, failure/retry, cancellation and invalid setup. Reset cancels the previous session. Installed-client mode is explicit and performs no inference until a message is sent. The user must install and authenticate each official client; provider readiness is experimental and a preflight is not proof of entitlement or distribution rights. Blank executable paths may discover known repository-local tools in this test harness; otherwise supply an absolute path. No client or login is installed automatically.

Installed mode stores only the provider ID and executable path in `.local/aifront/settings.json` using an atomic replacement. Fixtures use a separate in-memory store. Set `AIFRONT_SETTINGS_PATH` to override the installed-mode path for isolated testing. Developer context and fixture transcripts are held in memory in the test session and exposed to this custom frontend; use synthetic data. These controls and this localhost HTTP transport are examples, not requirements for an embedding application.
