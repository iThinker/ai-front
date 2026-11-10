# AI-front progress and handoff

Updated 2026-11-09. **The product has pivoted.** Read [PRODUCT.md](PRODUCT.md) and [the specification](spec/README.md). AI-front is a reusable frontend for personal subscription-based AI services. The standalone test app establishes the architecture before any host-specific frontend is rebuilt.

## Latest iteration

The primary deliverable is now explicit in the [frontend blueprint](spec/frontend-blueprint.md), [response contract](spec/content.md), [provider onboarding gate](spec/provider-onboarding.md) and [platform contract](spec/platforms.md). A [provider guide template](providers/TEMPLATE.md) captures access, platform, protocol/content mapping and required evidence. The reference stack is not a requirement for other frontends.

Developer mode/context/renderer controls are isolated in their own pane. Shared content normalization supplies canonical Text, Format and PlainText to every frontend; it extracts the exact observed conversational `response` wrapper, preserves explicit/arbitrary JSON and code, buffers structured prefixes and normalizes completed history. Safe Markdown rendering and plain fallback share a parser. HTML stays inactive, remote images are not loaded, links are HTTP(S)-only and unsupported math is shown as readable formula source. Common CLI prompts now describe user/host data rather than a game or an output JSON envelope.

Core/content and all four CLI adapter offline suites pass. Eleven browser scenarios pass; focused rendering tests passed after final math/autolink corrections. Desktop and narrow rich/plain/product-pane layouts were reviewed. One authorized live Codex request to “What app am I using?” answered correctly with basic emphasis; broader formatting/safety coverage is offline. No other provider inference was sent.

The isolated Windows ARM64 VM is **AI-front Windows ARM64 QA**, 4 cores/8 GiB/80 GiB sparse disk. The owner completed Windows installation and reports signing into Codex. Windows 11 Home build 26300.9711 was verified. Antigravity CLI **1.5.4**, Copilot CLI **1.0.108** and PowerShell **7.6.9** are installed under the interactive user's account; all three are native ARM64 with valid vendor signatures. Both clients' version/startup checks and Copilot's browser-login command help passed. Provider login and inference were not initiated; Codex credentials/history were untouched. Temporary installation tasks/scripts were removed. The [Windows guide](testing/windows-vm.md) contains owner sign-in steps and paths; sanitized evidence is in `.local/windows-vm/provider-install.json`. UTM guest exec is asynchronous and runs as SYSTEM, so user-scoped operations need the interactive user context. **Preserve `.local/windows-vm/`**: it contains the registered VM and installation media, not disposable test output. Native AI-front/account qualification remains separate; ARM64 evidence will not qualify native x64.

The setup walkthrough explains opening Terminal/PowerShell, copying and running commands, installation, sign-in, optional location lookup and connection. Paths inside the current OS user's home display as `~/…`, with unchanged absolute paths for checks and execution. Equivalent spellings preserve the conversation. Copied home-relative commands were tested against harmless temporary executables.

The updated review preview is running at http://127.0.0.1:5188/ through the persistent **AI-front: Review preview** task. The older session at http://127.0.0.1:5187/ still contains the user's conversation; keep that process alive until it is no longer needed. A fresh default launch still uses port 5187. Both tasks select the PowerShell launcher on Windows.

Sol agents completed the first-use UX pass and independent acceptance checks. Setup now includes inline platform-specific installation/sign-in, exact copyable commands, detected versus suggested paths, explicit rediscovery and actionable failures. Found clients put confirmation before expandable instructions; missing clients or errors expand the guide. Sign-in commands use the selected executable, including paths outside PATH. Claude's guide states its paid-plan requirement. No legacy game work or new providers were added.

The app has a mode switch in the separate developer pane, fixture setup that requires no installation and separate context Apply. It preserves rejected drafts and setup edits, handles input-method composition, prevents blank/double sends and exposes waiting/cancellation/recovery. Changed or invalidated saved setup clears prior-provider conversation history. [AGENTS.md](../AGENTS.md) requires complete user journeys and visual review, using Sol for complex UX/integration work.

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
- Eleven headless Chromium scenarios pass, covering all-provider inline guidance and copied commands, discovery/manual correction, mock sign-in recovery, invalid saved setup, setup cancellation, navigation/drafts, IME composition, oversized-message rejection, connection recovery, streaming/retry/Stop, context snapshots, pane separation, normalized content, safe rendering, plain fallback and localhost request restrictions.
- Desktop and narrow screenshots were inspected: provider selection, setup and chat are legible; developer controls stay separate.
- **The latest authorized live Codex request passed using automatic discovery and the existing ChatGPT login, with no pasted executable path.** It correctly answered “What app am I using?” from synthetic host context with basic emphasis. Evidence: .local/test-results/aifront-live.json. Two earlier reference-app requests also passed. No agent-initiated Antigravity, Copilot or Claude inference ran; the owner-provided Copilot conversation supplied the response-wrapper regression example.
- Latest tests, commands and limits: [AI-front testing](testing/aifront.md). Screenshots: .local/test-results/aifront/. These checks do not qualify every account, platform or distribution path.

Review fixes include launcher Back/Open getting stuck, stale setup results, cancellation during context capture, preserved inline failure across Settings, candidate path prefill, duplicate-confirm prevention, polling backoff and quiet request logging. Confirming unchanged setup retains the active session; editing context preserves the draft; resetting or stopping the test host cancels active work. The final browser suite passed after these fixes.

## Run and resume

Run `./scripts/run-aifront.sh` and open http://127.0.0.1:5187/. The VS Code task **AI-front: Run test app** runs the same launcher. It resolves AIFRONT_DOTNET, PATH, then an available Unity-bundled SDK; Unity is not a requirement. Normal prerequisite: .NET SDK and ASP.NET Core runtime 8.

Core checks: `dotnet run --project tests/AIFront.Core.Tests`. Browser checks use tests/AIFront.App.Tests/run.py and the isolated .local/aifront-qa-venv; see the test guide. The separate live_codex.py requires explicit live opt-in and uses isolated settings. No inference belongs in the offline suite.

The installed-mode setup store is .local/aifront/settings.json, overridable with AIFRONT_SETTINGS_PATH. It contains only provider ID/path. Fixtures use a separate memory store. General discovery checks PATH and standard platform locations; the test harness additionally supplies known local tools and a bounded macOS VS Code Codex cache lookup. AIFRONT_CODEX_PATH can supply a test-app location. Those development fallbacks are not production dependencies. All four installed clients were located on this Mac; only Codex's account and inference have live evidence. The sample is one trusted local session shared across tabs, not a multi-user server. Do not expose it beyond loopback.

Available SDK: /Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet. Use TMPDIR=/tmp where needed. The currently tested Codex executable is ~/Library/Application Support/Code/agent-host/sdk-cache/codex/0.163.0/darwin-arm64/node_modules/@openai/codex-darwin-arm64/vendor/aarch64-apple-darwin/bin/codex. This records a tested installation, not a hardcoded default; discovery resolves the current user's home and installed version. Other clients remain under .local/tools/antigravity/agy, .local/tools/copilot/bin/copilot and .local/tools/claude-inspect/claude.

Live Codex tests with the owner's existing ChatGPT login are authorized: **do not ask again**. Keep requests focused and provide no API-key fallback. Other providers' live requests, purchases and distribution licensing remain owner actions. The owner has no Claude subscription.

## Next work

1. Iterate on the test app and specification together. Keep interaction, architecture, contracts, decisions and acceptance evidence aligned; do not make test-only facilities production requirements.
2. Qualify adapter error/authentication metadata and cancellation behavior with the appropriate accounts. Existing CLI limitations and unknown authentication remain explicit in provider docs.
3. Validate the contracts with another frontend only after this flow is stable. Native authentication, attachments and durable history need separate decisions.
4. Rebuild engine plugins/mods from the validated spec later. They are legacy, not the active design.

## Legacy evidence

The earlier Terraria mod was built and staged, and the owner reported Codex chat worked. Its isolated pause-hook probe passed; synthetic native input did not reach the SDL game. Do not repeat that computer-permission investigation. Earlier Unity/Godot checks passed; Unreal was source-only. Those details remain in Git history and [legacy showcase docs](showcase/README.md).

Provider research and existing transports remain reusable. The historical companion is not a required backend. Outreach is deferred. A bounded local Terra continuation job remains configured for at most four attempts every six hours, skips dirty trees and cannot detect exact quota resets; it must follow the new product/spec, not the legacy game plan.
