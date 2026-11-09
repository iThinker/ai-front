# Desktop CLI transport

This engine-independent library targets .NET 6 and .NET 8. `OfflineFixture` is an offline demonstration; it does not use a provider. `ClaudeCodeSession` launches the player-selected executable directly. It is **experimental, opt-in and not qualified for distribution or production**. `CheckAsync` checks the executable version and advertised flags; `experimental_unverified` does not establish provider access or safety.

```csharp
IChatSession session = new ClaudeCodeSession(absoluteCliPath, experimentalOptIn: true);
await session.SendAsync(id, new ChatRequest(message, revision, contextJson, guidance), e => {
    // Post e to the game's main thread before updating its chat UI.
});
session.Cancel(id);
```

The host supplies only consented context and guidance, validates scope and manages the chat lifecycle. Events are `delta`, `completed`, `error` or `cancelled`. Each request uses a separate process. `ShowcaseController` keeps up to 20 completed user/assistant turns in memory, with a 64 KiB serialized history limit; oldest turns are evicted. These turns accompany later requests as structured data. Failed and cancelled replies and raw context snapshots are excluded. Clear, provider change and closing chat erase the history. Prior messages or replies may themselves contain previously shared context, so use Clear to remove them after revoking sharing. The host may explicitly check reported login status without reading credentials. The library does not log in or install the CLI; a live request occurs only when the host sends one. The player installs and authenticates using the official CLI; the game must disclose provider data handling and local processing.

Offline process/controller tests and real executable version/help/login-status checks have run; live inference has not. The tool flags and `--restricted`, `--safe-mode`, empty MCP configuration and no persistence reduce exposure, but [managed settings may still run hooks](https://code.claude.com/docs/en/cli-reference). CLI version and effective configuration vary. The CLI can use multiple built-in authentication methods and [Anthropic's hosting conditions](https://code.claude.com/docs/en/legal-and-compliance) prohibit restricting those methods; player-owned funding cannot be guaranteed by this prototype. It does not inspect or copy credentials, and inherited environment variables are limited to operating-system essentials. Resolve permission, effective tool isolation and funding before distribution or live use. No model is hardcoded. The provider may change the CLI protocol.

Run offline checks with `dotnet run --project transports/dotnet/Tests/Tests.csproj`. The test process is a fake CLI and makes no inference requests.

## Shared game controller

To remember a player's sharing approval, store `PreviewFingerprint` only after an explicit successful `Approve()`, bound to that game and provider. On a later open, call `Preview()` and then `RestoreConsent(savedFingerprint)`. Restoration succeeds only for the same field shapes and guidance; normal state values may change. Clear saved approval on mismatch, capture failure, scope revocation or the player's Revoke action. Closing still stops capture and active sharing; storing an approval is not permission to send automatically or share with another provider.

The experimental `AntigravitySession` and `CopilotSession` also implement `IChatSession`. Their capability checks do not verify login. Their separate [Antigravity](../../docs/providers/antigravity-cli.md) and [Copilot](../../docs/providers/copilot-cli.md) guides describe client-managed retention, account setup and unverified behavior. Offline checks live in `TestsAntigravity`, `TestsCopilot` and `TestsConsent`; `TestsGamingLive` requires an explicit `--live` flag and owner authorization.

`ShowcaseController` accepts an `IChatSession` and a game-thread `Func<ContextSnapshot>`. Call `Open()`, `Preview()`, show its JSON and guidance to the player, then call `Approve()` only after explicit consent. `Send(message)` automatically refreshes approved context; changes to field types, array structures or guidance revoke consent and abort the send. `Revoke()` stops automatic capture. Use `Drain(callback)` on the game thread to receive queued events. `Stop()`, `Clear()`, `Close()` and `Switch(session)` suppress stale output; `IsOpen`, `HasConsent`, `IsBusy`, `LastError` and `Transcript` support the UI. The host remains responsible for displaying the consent scope and clearing its own UI.

The transport deliberately does not use `--bare`: the current CLI help says that mode skips OAuth and keychain reads. `--safe-mode` and `--restricted` retain ordinary authentication but cannot suppress every managed policy.

For this workspace's local macOS test binary, the player can authenticate themselves by running `.local/tools/claude-inspect/claude auth login` from the repository root. This binary was downloaded from Anthropic and checksum-verified for read-only version/help inspection; it is not a system-wide installation. Authentication is an explicit owner action. The library does not run that command or read credentials.

`CodexSession(absolutePath, experimentalOptIn: true)` implements the same interface using the player-installed Codex CLI. `CodexReadinessCheck.CheckAsync` reports a recognized ChatGPT login without exposing identity. Requests require that mode, use forced ChatGPT authentication and do not hardcode a model. Events contain a completed response rather than incremental text. Offline fixtures and four synthetic live requests on macOS passed; effective tool isolation and distribution remain unverified. See [Codex CLI](../../docs/providers/codex-cli.md) for controls and distribution limits.

For a local, non-inference readiness check, run `dotnet run --project transports/dotnet/Diagnostics -- claude /absolute/path/to/claude` (or `codex /absolute/path/to/codex`). It checks version, advertised controls and reported login using the same sanitized environment as chat, and prints only a login boolean and whitelisted auth mode. It does not print identity or credential fields. A login result is not proof of an eligible subscription, funding source, policy compliance or effective tool isolation. The retained user profile paths may allow normal CLI login state to be found; successful retention depends on the platform and must be checked after player sign-in.

For an explicitly authorized live Codex smoke, run `dotnet run --project transports/dotnet/Diagnostics -- codex --live /absolute/path/to/codex`. This sends two synthetic prompts, including fictional health and mana values, through the player account and stops on failure. It may consume the player’s provider allowance; it does not verify distribution permission or tool isolation.

The separate `--live-controller` option sends two synthetic prompts to check controller history and refreshed consented context, followed by local revoke and close checks.
