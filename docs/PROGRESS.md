# AI-front progress and handoff

Updated 2026-11-09. **The product has pivoted.** Read [PRODUCT.md](PRODUCT.md) and [the specification](spec/README.md). AI-front is a reusable frontend for personal subscription-based AI services. The standalone test app establishes the architecture before any host-specific frontend is rebuilt.

## Current iteration

First-use UX review is in progress: Sol agents own provider setup/discovery, app interaction improvements and independent acceptance testing. Priorities are inline platform-specific installation/sign-in, detected versus suggested client paths, actionable recovery, clear test modes and keyboard/focus behavior. Preserve the working reference flow; no legacy game work or new providers are part of this iteration.

## Current implementation

- [Core](../src/AIFront.Core/): UI-independent MVVM state and commands, setup/context/settings/provider ports, bounded conversation, explicit retry and cancellation. No game, HTTP or filesystem dependency.
- [CLI bridge](../src/AIFront.Providers.Cli/): reuses the existing Codex, Antigravity, Copilot and Claude adapters. Credentials remain with the installed clients.
- [Test app](../apps/AIFront.TestApp/): local browser UI with launcher, provider grid, setup instructions/links, chat and Settings. Errors and Retry are inline; waiting/streaming, Stop, keyboard entry and draft preservation are implemented. Attachments are hidden because the reference adapters are text-only.
- Development controls sit outside AI-front: synthetic host-context editor, guidance, fixture scenarios and explicit installed-client mode. Fixtures are visibly labeled and default on. The loopback web host and these controls are NOT production requirements.
- Valid saved setup opens chat; absent or invalid setup opens the provider grid. Unknown authentication is distinct from verified login. Confirmation commits nonsecret configuration. Provider changes clear the conversation only after confirmation.
- Context is automatic, bounded and refreshed for each attempt. Failed capture does not reuse old context. Retry uses a new attempt and fresh context without duplicating the visible user turn. Stale completions cannot change current state.

## Verification

- .NET app and bridge build with zero warnings/errors.
- Focused core tests pass: duplicate/deep/oversized context, fresh retry, stale events, cancellation during capture/setup, reopening, retained error/draft and validated path prefill.
- Two headless Chromium scenarios pass, covering complete screen flow, setup/reopen, streaming, retry, Stop, context snapshots, keyboard input, provider change and localhost request restrictions.
- Desktop and narrow screenshots were inspected: provider selection, setup and chat are legible; developer controls stay separate.
- **One authorized live Codex request through the new app/Core/bridge passed.** It correctly returned the synthetic application and status. Evidence: .local/test-results/aifront-live.json. No Antigravity, Copilot or Claude inference ran.
- Latest tests, commands and limits: [AI-front testing](testing/aifront.md). Screenshots: .local/test-results/aifront/. These checks do not qualify every account, platform or distribution path.

Review fixes include launcher Back/Open getting stuck, stale setup results, cancellation during context capture, preserved inline failure across Settings, candidate path prefill, duplicate-confirm prevention, polling backoff and quiet request logging. Confirming unchanged setup retains the active session; editing context preserves the draft; resetting or stopping the test host cancels active work. The final browser suite passed after these fixes.

## Run and resume

Run `./scripts/run-aifront.sh` and open http://127.0.0.1:5187/. The VS Code task **AI-front: Run test app** runs the same launcher. It resolves AIFRONT_DOTNET, PATH, then an available Unity-bundled SDK; Unity is not a requirement. Normal prerequisite: .NET SDK and ASP.NET Core runtime 8.

Core checks: `dotnet run --project tests/AIFront.Core.Tests`. Browser checks use tests/AIFront.App.Tests/run.py and the isolated .local/aifront-qa-venv; see the test guide. The separate live_codex.py requires explicit live opt-in and uses isolated settings. No inference belongs in the offline suite.

The installed-mode setup store is .local/aifront/settings.json, overridable with AIFRONT_SETTINGS_PATH. It contains only provider ID/path. Fixtures use a separate memory store. The sample is one trusted local session shared across tabs, not a multi-user server. Do not expose it beyond loopback.

Available SDK: /Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet. Use TMPDIR=/tmp where needed. The currently tested Codex executable is /Users/romant/Library/Application Support/Code/agent-host/sdk-cache/codex/0.163.0/darwin-arm64/node_modules/@openai/codex-darwin-arm64/vendor/aarch64-apple-darwin/bin/codex. Other clients remain under .local/tools/antigravity/agy, .local/tools/copilot/bin/copilot and .local/tools/claude-inspect/claude.

Live Codex tests with the owner's existing ChatGPT login are authorized: **do not ask again**. Keep requests focused and provide no API-key fallback. Other providers' live requests, purchases and distribution licensing remain owner actions. The owner has no Claude subscription.

## Next work

1. Iterate on the test app and specification together. Keep interaction, architecture, contracts, decisions and acceptance evidence aligned; do not make test-only facilities production requirements.
2. Qualify adapter error/authentication metadata and cancellation behavior with the appropriate accounts. Existing CLI limitations and unknown authentication remain explicit in provider docs.
3. Validate the contracts with another frontend only after this flow is stable. Native authentication, attachments and durable history need separate decisions.
4. Rebuild engine plugins/mods from the validated spec later. They are legacy, not the active design.

## Legacy evidence

The earlier Terraria mod was built and staged, and the owner reported Codex chat worked. Its isolated pause-hook probe passed; synthetic native input did not reach the SDL game. Do not repeat that computer-permission investigation. Earlier Unity/Godot checks passed; Unreal was source-only. Those details remain in Git history and [legacy showcase docs](showcase/README.md).

Provider research and existing transports remain reusable. The historical companion is not a required backend. Outreach is deferred. A bounded local Terra continuation job remains configured for at most four attempts every six hours, skips dirty trees and cannot detect exact quota resets; it must follow the new product/spec, not the legacy game plan.
