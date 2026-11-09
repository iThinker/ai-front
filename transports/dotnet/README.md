# Desktop CLI transport

This .NET 6 library is engine-independent. `OfflineFixture` is an offline demonstration; it does not use a provider. `ClaudeCodeSession` launches the player-selected executable directly. It is **experimental, opt-in and not qualified for distribution or production**. `CheckAsync` checks the executable version and advertised flags; `experimental_unverified` does not establish provider access or safety.

```csharp
IChatSession session = new ClaudeCodeSession(absoluteCliPath, experimentalOptIn: true);
await session.SendAsync(id, new ChatRequest(message, revision, contextJson, guidance), e => {
    // Post e to the game's main thread before updating its chat UI.
});
session.Cancel(id);
```

The host supplies only consented context and guidance, validates scope and manages the chat lifecycle. Events are `delta`, `completed`, `error` or `cancelled`. Each request uses a separate process. `ShowcaseController` keeps up to 20 completed user/assistant turns in memory, with a 64 KiB serialized history limit; oldest turns are evicted. These turns accompany later requests as structured data. Failed and cancelled replies and raw context snapshots are excluded. Clear, provider change and closing chat erase the history. Prior messages or replies may themselves contain previously shared context, so use Clear to remove them after revoking sharing. No login, account inspection, installation or live request is performed by the library unless the host explicitly sends a request. The player installs and authenticates using the official CLI; the game must disclose provider data handling and local processing.

Only source and fake-process tests have been exercised. The tool flags and `--restricted`, `--safe-mode`, empty MCP configuration and no persistence reduce exposure, but [managed settings may still run hooks](https://code.claude.com/docs/en/cli-reference). CLI version and effective configuration vary. The CLI can use multiple built-in authentication methods and [Anthropic's hosting conditions](https://code.claude.com/docs/en/legal-and-compliance) prohibit restricting those methods; player-owned funding cannot be guaranteed by this prototype. It does not inspect or copy credentials, and inherited environment variables are limited to operating-system essentials. Resolve permission, effective tool isolation and funding before distribution or live use. No model is hardcoded. The provider may change the CLI protocol.

Run offline checks with `dotnet run --project transports/dotnet/Tests/Tests.csproj`. The test process is a fake CLI and makes no inference requests.

## Shared game controller

`ShowcaseController` accepts an `IChatSession` and a game-thread `Func<ContextSnapshot>`. Call `Open()`, `Preview()`, show its JSON and guidance to the player, then call `Approve()` only after explicit consent. `Send(message)` automatically refreshes approved context; changes to field types, array structures or guidance revoke consent and abort the send. `Revoke()` stops automatic capture. Use `Drain(callback)` on the game thread to receive queued events. `Stop()`, `Clear()`, `Close()` and `Switch(session)` suppress stale output; `IsOpen`, `HasConsent`, `IsBusy`, `LastError` and `Transcript` support the UI. The host remains responsible for displaying the consent scope and clearing its own UI.

The transport deliberately does not use `--bare`: the current CLI help says that mode skips OAuth and keychain reads. `--safe-mode` and `--restricted` retain ordinary authentication but cannot suppress every managed policy.

For this workspace's local macOS test binary, the player can authenticate themselves by running `.local/tools/claude-inspect/claude auth login` from the repository root. This binary was downloaded from Anthropic and checksum-verified for read-only version/help inspection; it is not a system-wide installation. Authentication is an explicit owner action. The library does not run that command or read credentials.

`CodexCompatibility.CheckAsync(absolutePath)` runs only `--version`. It returns `unverified_tool_isolation` for a recognized Codex CLI, or `unavailable`; neither status starts a chat or checks an account. No Codex transport is enabled. The inspected 0.167.0-alpha.3.2 CLI reports `shell_tool`, `hooks`, `plugins`, `apps`, `view_image`, `browser_use` and `computer_use` disabled when each is explicitly disabled; `unified_exec` still reports enabled. The [official configuration reference](https://learn.chatgpt.com/docs/config-file/config-reference) says unified-exec user opt-outs are ignored, while `shell_tool` controls command execution. It does not establish the resulting complete set of tools when these switches are combined, whether file-edit tools remain, or whether all managed MCP and hook sources are excluded. `--ignore-user-config` retains CLI authentication but does not itself prove those conditions. The [non-interactive documentation](https://learn.chatgpt.com/docs/non-interactive-mode) describes a read-only sandbox, which does not by itself disable tools. Permitted player-owned funding and SDK distribution also remain unresolved.
