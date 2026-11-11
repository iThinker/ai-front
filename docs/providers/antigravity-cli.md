# Antigravity CLI qualification

Reviewed: 2026-11-10. **Verdict: Blocked for assessed third-party frontend access; live observed separately.** Technical evidence: **live observed (one Windows ARM64 request)**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Owner’s Google account returned one reply; exact allowance, credit/overage and configuration-based payer were not established. No developer key supplied. |
| Deployment/workload | Clause 6 restricts third-party access/service connection to non-Google products. No personal-local, OSS, private-free, paid, hosted or downstream exception was established for this arrangement. Blocking is a policy assessment, not technical impossibility. |
| Primary permission source | [Additional Terms clause 6](https://antigravity.google/terms); reviewed today, not a legal approval. |

## Integration and constraints

Terms reviewed 2026-11-10; no displayed effective date. They describe stored interactions, reviewer access and improvement use with preferences; telemetry off is not no processing. Native Windows ARM64 1.5.4 live observed; macOS 1.5.3 inspected. Runtime/auth/chat/hook limits retained below. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Seek applicable authorization for this precise official-client frontend arrangement before further integration testing.
- **Reopen trigger:** Changed clause 6 or written authorization covering the intended host, workload and distribution.
- **Owner action:** None. Existing binaries suffice for historical evidence; another install/reply would not resolve the restriction.

## Retained route details and evidence

**Status: technically demonstrated, blocked for release.** On 2026-11-09, one owner-authorized Windows context query succeeded. Subsequent research found that [Google's current terms, clause 6](https://antigravity.google/terms), expressly restrict third-party access and name OpenClaw with Antigravity OAuth. An applicable authorization for our official-CLI hosting arrangement was not established. A successful request does not resolve this release blocker.

## Earlier macOS investigation

On 2026-11-08, the installed macOS Antigravity app reported version 2.29.1 and a Google LLC code signature. The separate `agy` command was absent from PATH and its documented default installation location. The app login does not establish CLI authentication.

[Google's setup instructions](https://antigravity.google/docs/getting-started?tab=cli) describe a separate CLI installation and initial interactive setup. The official installer was inspected and its macOS ARM64 1.5.3 archive downloaded to a local development directory; its SHA-512 matched the release manifest and the executable was signed by Google LLC. Shell setup was not run. [Headless mode](https://antigravity.google/docs/cli/headless/) documents newline-delimited JSON input and output and cached CLI credentials. No CLI login or inference was performed.

The documented headless client inherits execution and permission settings. [CLI permissions](https://antigravity.google/docs/permissions) describe wildcard denies for `read_file`, `write_file`, `read_url`, `execute_url`, `command` and `mcp`, with deny taking precedence over allow. Strict mode requests approval for every tool action; headless mode soft-denies requests it cannot approve. Version 1.5.3 supports per-session `--settings` and `--disable-slash-commands`. An empty-stdin startup using strict mode and those wildcard denies reported strict mode while still advertising tools; advertisement alone does not establish that those actions can execute. Effective deny enforcement has not been tested.

[Hooks](https://antigravity.google/docs/hooks?tab=cli) can run shell commands at session start and before model calls, and are loaded separately from global and plugin configuration. CLI help exposes no option to disable them, and the documentation says hooks in `settings.json` are not loaded. Therefore session permission overrides alone do not isolate inherited hooks. Rejecting tool events after emission would not prevent an already-executed action.

The empty-input startup exited successfully without revealing authentication status; it did not submit a prompt. Help lists no dedicated authentication-status command. Google's [authentication documentation](https://antigravity.google/docs/install/) says local surfaces share sign-in, but actual CLI authentication and funding mode remain unverified. Interactive setup, if required, can be started by the owner with the locally installed `agy` executable from an empty trusted directory. Provider distribution rights also remain unqualified.

## Experimental transport

`AntigravitySession` requires an absolute player-selected executable and explicit experimental opt-in. Capability checks validate version and required flags, but do not establish login status or entitlement. The transport sends one bounded NDJSON user message via stdin, containing the player message, approved JSON context, guidance and bounded history. It uses a fresh temporary working directory, a sanitized environment, no hardcoded model or API key, and a 120-second deadline. It rejects tool events, malformed or unexpected events, unsuccessful results and nonzero exits with sanitized errors.

Session settings request strict permissions and wildcard denies for file, URL, command and MCP actions, disable slash commands, set history size to zero and leave `modelProvider` empty. The CLI reported strict mode during empty-input initialization; neither deny enforcement nor provider-side funding has been verified. Tool events may occur after an action has already run, so rejecting them does not prevent execution. Global and plugin hooks can execute independently of session permissions and no disabling flag was identified. This experiment does not establish production isolation, account funding, or permission to distribute the SDK.

On 2026-11-08, the configured local 1.5.3 CLI returned its version on stdout and its help on stderr. The capability check accepts help from either stream; a .NET 8.0.33 ARM64 preflight using the tModLoader runtime recognized the installed CLI without sending a prompt. The check returns sanitized status codes for missing executables, startup and help failures, timeouts, invalid versions and unsupported versions or flags; it does not expose CLI stderr.

Run offline fixtures with `dotnet run --project transports/dotnet/TestsAntigravity`. They do not make provider requests.

On 2026-11-09, CLI 1.5.4 was installed under the interactive user's account in the Windows 11 ARM64 test VM. Its native ARM64 executable has a valid Google signature and matches the official release manifest's SHA512. After owner sign-in, exactly one authorized AI-front request answered correctly from automatic synthetic context. Rich/plain rendering, provider switching and reopening passed; preflight still honestly reports UnknownAuth. This limited [Windows evidence](../testing/windows-vm.md#windows-validation-evidence) does not establish billing, effective tool isolation or permission to release the integration. No further live checks followed the terms finding.
