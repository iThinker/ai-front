# AI-front progress and handoff

Updated 2026-11-10 (Los Angeles). Read [PRODUCT.md](PRODUCT.md), the [research framework](research/provider-framework.md), [provider catalog](providers/README.md) and [blueprint](spec/README.md). The primary deliverable is a provider research and integration-guidance collection. The reference app supplies selected executable evidence; game plugins/mods are historical, with no active rebuild or marketplace milestone.

## Latest outcome

The owner reports registration in JetBrains, Poe and Cursor. Registration is recorded separately from authenticated local clients; no new login or inference was performed by the agent. **Cursor CLI 2026.11.10-731fb78** is now installed at `.local/tools/cursor/2026.11.10-731fb78/cursor-agent`; network-denied version/help/login-help/status-help checks passed. [Cursor setup](testing/cursor-installation.md) records provenance and its verification limits. Junie uses its existing installation. Poe requires an app-specific public client ID before a local OAuth probe can connect it. Cursor SDK login is distinct from CLI/desktop credentials and must use its own documented browser flow; do not copy one client's auth files into another.

**Research/guidance pivot completed.** The [framework](research/provider-framework.md) and [template](providers/TEMPLATE.md) now require route-specific entitlement/payer, workload and deployment permission, authentication, runtime, chat/content, privacy/tools, quota/fallback, dated evidence and reopen triggers. Candidate/conditional/blocked/mismatch/unverified verdicts are distinct from technical test levels. Negative findings remain in the catalog. Personal local, OSS, private/free, paid, hosted and downstream SDK uses are evaluated separately.

The **35 provider/product-route dossiers** were reapplied to the framework. Additional products/routes now have their own pages: Cursor, Junie, Amp, Continue, Qwen, Kimi, Z.ai, MiniMax, Windsurf/Devin, Replit, OpenRouter, Meta AI, Apple Foundation Models, VS Code's model API and Windows local AI. Meta Muse Code is now concretely assessed rather than left unidentified, and Mistral Vibe Code is distinguished from consumer Work/Chat. The catalog links every dossier; earlier comparison reports point forward to current decisions. Current sources corrected or exposed important distinctions around ChatGPT local-personal eligibility, Claude official-client hosting, Gemini individual access, Antigravity restrictions, coding-plan tool allowlists, aggregator credits, and privacy/fallback behavior.

The [owner shortlist](testing/provider-owner-checks.md) asks for **JetBrains/Junie Lite**, **Poe** and **Cursor** account inspection now; no purchase or inference. A follow-up primary-source check confirmed Cursor SDK user keys share the user's plan/pools, correcting the earlier billing uncertainty; prepaid/overage and child model limits remain. Existing ChatGPT/Copilot installations suffice for their next questions. Muse/Qwen/Mistral Vibe Code can use existing eligible accounts later, after their stated gates. New runtime adapters were not added merely because a route has documentation.

**Junie preinstalled:** official native macOS ARM64 **26.11.1 (4020.7)** under `.local/tools/junie/4020.7/Applications/junie.app/Contents/MacOS/junie`. Published archive SHA-256 matched; JetBrains signature, notarization and Gatekeeper assessment passed. Version/help/ACP-help exited zero from an empty directory under a network-denied sandbox. No login, agreement acceptance, inference or model download occurred; no shell profile/global shim was changed. Ordinary logs appeared under `~/.junie/logs`. Help expressly retains terminal tools in noninteractive mode; effective isolation and cached-account ACP remain unresolved. [Installation record](testing/junie-installation.md) has provenance, commands and owner steps.

No application/runtime source changed during this pivot. All 35 dossiers have review/verdict/next-check/reopen/owner-action fields and catalog links; repository documentation file links and whitespace checks pass. An independent source/coverage review corrected stale installation wording and broken historical outreach references. Validation also includes the scoped Junie inspection; prior browser/core/provider test results below were not rerun or relabeled as new evidence. No remote paid setup, outreach, repository publication or license selection was performed.

### Reference app baseline

**Active providers and connected accounts resume without sign-in.** Selecting the current provider returns to its existing chat, preserving transcript, draft, readiness, retry state and an active turn. Confirming unchanged configuration also skips setup checks and session creation. Settings now exposes explicit **Change account** or **Check provider setup**; Back from that management screen returns to Settings. Saved connected accounts have **Open chat**, with separate **Reconnect** and **Use another account** actions. Account cards and the secondary add action remain distinct at narrow widths.

Core checks and all **15 Mac browser journeys** passed; an additional two-account layout check passed. Desktop, 390px and 320px screenshots were reviewed. Windows ARM64 core plus **three focused browser journeys** passed on `ca3d38f`, including saved-account reuse, active-provider resume and disconnected-account recovery. A later focused Mac core regression on `b102347` also verifies that browsing another candidate cannot erase the active account's display label. This was a focused follow-up, not another full Windows/provider/vault run. Evidence: `.local/test-results/active-provider/` and `.local/test-results/resume-ux-windows/results.json`. Windows QA tasks/helpers/servers were removed and the owner's guest session was preserved.

The owner has now connected ChatGPT. The original Mac review at **5188** contains two messages and was preserved without restart. The fixed preview is **http://127.0.0.1:5190/**, launched with `./scripts/run-aifront.sh --urls http://127.0.0.1:5190`. Its real saved account opened chat; selecting the active provider preserved an unsent draft, and Open chat reused the connection without OAuth. The synthetic draft was removed. No new inference, consent grant or account change was performed. Use 5190 for current testing; 5188 retains the older running backend and conversation.

### Direct account implementation baseline

**Direct ChatGPT sign-in is implemented.** The provider-neutral setup contract now supports browser accounts alongside executable clients. The separate [adapter and guide](providers/chatgpt-sign-in.md) covers app-specific OAuth, protected storage, saved accounts, refresh, account-bound sessions and public Responses streaming. There is no Codex installation dependency, credential import, API-key fallback or AI-front inference relay. Models are discovered per account; the initial policy selects the first visible model in server order.

The reference UI has Continue with ChatGPT, saved account/new account choices, cancellable browser handoff, inline recovery, active account display, Manage usage and Disconnect. A confirmed account change clears conversation history; cancelled changes preserve it. The development mode is now **Your accounts**. The blueprint documents setup-method capabilities, account references, credential ownership and deployment-specific eligibility.

macOS: 24 offline provider scenarios, the core suite and all 14 browser journeys passed; desktop/narrow screens reviewed. A synthetic 16 KiB Keychain round-trip/overwrite/delete passed. The new identity dependency and transitives have no reported vulnerabilities. Windows ARM64: 24 provider scenarios and synthetic DPAPI storage passed on `989ecd3`; final core/account lifecycle and all 14 browser journeys passed on `cba877a` (44.1 seconds for the browser suite). Provider/storage code is unchanged between those checkpoints. Fixed test-only races in native fixture file cleanup and final JSON DOM rendering; the affected Mac content test also passed.

Windows evidence is under `.local/test-results/chatgpt-windows/summary.json`, alongside final logs and reviewed narrow/setup and desktop/settings screenshots. The isolated guest checkout `~/source/game_chat_plugin-chatgpt-qa` remains clean at `cba877a`; its temporary tasks/helpers/servers were removed. The main guest checkout and owner's installed-mode session remain untouched at `95b8e29`.

During the initial implementation, a real system-browser handoff reached OpenAI's **Connect AI-front to ChatGPT** plan-permission screen, then expired awaiting owner approval. The owner subsequently completed sign-in and used the app. The current task verified saved-connection reuse without making an inference request; the earlier automated Codex results remain separate from direct-route inference evidence.

An independent review fixed a concurrent disconnect/account-switch race in `c491b48`: the disconnect target is captured under the state lock. The overlapping disconnect/reconnect regression and Mac core suite passed. No other critical OAuth/storage/stream issues were identified by that focused review; it is not an external security audit.

OpenAI's current docs allow local personal projects without open-sourcing them. Paid/remotely hosted apps need access approval; eligibility does not automatically extend from a reusable library to every embedding host. No repository publication, project license selection or distribution approval was performed.

### Previous Windows baseline and research

**Windows validation passed.** The owner requested validation after completing Codex, Antigravity and Copilot sign-in. Exactly one short synthetic context query per provider succeeded, with no retries or API-key fallback. Provider switching cleared history; reopening and rich/plain presentation preserved completed replies without new requests. This was scoped authorization for this validation, not unrestricted future provider usage.

- Native ARM64 .NET core/content/setup tests passed on `e5fbc7c`, including cancellation and confirmed exit of an actual fixture child process.
- All 11 browser scenarios passed on `f1c5458`, with no Windows skips. The later commit changes only a test's newline expectation. Chromium is x64 under emulation; a separate native ARM64 Edge desktop/narrow smoke passed.
- Fixed one real UI issue: equivalent full and `~` paths now keep their Saved status. Replaced Unix-only readiness helpers with a shared native fixture, corrected Windows temporary-path assumptions and made semantic text assertions accept Windows line endings. Production inference logic was unchanged.
- Details, exact versions/revisions and manual limits: [Windows evidence](testing/windows-vm.md#windows-validation-evidence). Sanitized results: `.local/windows-vm/windows-validation.json`; final offline/Edge results: `.local/test-results/windows-arm64-final/`; three live results: `.local/test-results/windows-arm64-initial/live/`.

**Research followed validation.** [OpenClaw access](research/openclaw-access.md) separates paid APIs, subscription-backed access, local models and promotions, with pinned implementation sources. [New options](research/new-frontend-options.md) covers VS Code's host model API, Junie, Cursor, Amp, Continue and ACP. No research-time installation, sign-in, inference or outreach occurred.

Antigravity is now **blocked for release** after a published restriction was found; see its [qualification](providers/antigravity-cli.md). The earlier technical success is not release authorization. Prioritize supported app-specific ChatGPT plan authorization and the official Copilot SDK; do not copy internal endpoints or another application's credentials. Paid/downstream distribution and license decisions remain unresolved. New provider candidates are not supported adapters yet.

## Current implementation

- [Core](../src/AIFront.Core/): UI-independent MVVM, provider/context/setup ports, bounded attempts/history, cancellation/retry and shared content normalization. Every assistant message has canonical Text, Format and PlainText fallback.
- [CLI bridge](../src/AIFront.Providers.Cli/): reuses Codex, Antigravity, Copilot and Claude transports; credentials remain with approved provider clients. Common prompts describe user/host data. Model names are not bundled. The [direct ChatGPT adapter](../src/AIFront.Providers.ChatGpt/) independently owns its approved app-specific credentials in Keychain/DPAPI storage.
- [Test app](../apps/AIFront.TestApp/): launcher, provider/setup/chat/settings flow; copyable platform instructions, discovery, `~` display, inline recovery, waiting/Stop and preserved drafts. Developer mode/context/renderer controls occupy a separate pane.
- Known conversational response wrappers are extracted; explicit/arbitrary JSON and code are preserved. Shared parsing supplies safe rich rendering or readable plain text. Raw HTML is inactive, remote images are not loaded, active links are HTTP(S)-only and unsupported math is readable source.
- Context is automatic and fresh per attempt; failure never reuses stale context. Saved setup is checked on open. Changed/invalid provider configuration clears prior conversation history. Fixtures and real-client configuration are separate.

The [frontend recipe](spec/frontend-blueprint.md), [content contract](spec/content.md), [onboarding gate](spec/provider-onboarding.md), [platform contract](spec/platforms.md) and [provider template](providers/TEMPLATE.md) are the starting points for another implementation.

## Running sessions and tools

- Mac original session: http://127.0.0.1:5187/ still contains the owner's conversation. Do not stop it casually.
- Mac current fixed preview: http://127.0.0.1:5190/ via the explicit launcher command above. The **AI-front: Review preview** task on 5188 retains the owner's earlier conversation; do not restart it casually. Default fresh launch is `./scripts/run-aifront.sh` on 5187. Both VS Code tasks choose [PowerShell](../scripts/run-aifront.ps1) on Windows.
- Windows guest review: http://127.0.0.1:5187/ in the guest's Edge, using separate `.local/aifront/windows-review-settings.json`. The owner has switched it to **installed** mode; preserve that session. New account-route tests use an isolated guest checkout. Host and guest loopback URLs are different machines.
- Standard prerequisite: .NET SDK/ASP.NET Core runtime 8. Mac has the Unity-bundled SDK at `/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`; set `TMPDIR=/tmp` where needed. Browser tools use `.local/aifront-qa-venv`.
- Windows has .NET SDK 8.0.427 / runtime 8.0.33 at `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`; Git 2.56.0.windows.4, Python 3.13.17 and PowerShell 7.6.9 are ARM64. Use `AIFRONT_DOTNET` for the private SDK. The native Windows test fixture includes its own runtime.
- Run core checks with `dotnet run --project tests/AIFront.Core.Tests`; browser instructions are in [sample verification](testing/aifront.md). Earlier Mac adapter suites passed. Legacy POSIX transport fixture suites have not been qualified on Windows; do not claim those skipped/unsupported suites passed there.

The VM is **AI-front Windows ARM64 QA**, UUID `10462AB3-B941-4199-9E9E-5B4F3065D3AE`, Windows 11 Home build 26300.9711, 4 cores/8 GiB/80 GiB sparse disk. **Preserve `.local/windows-vm/`**, which contains the registered VM and installer media. Clipboard, host directory sharing, USB passthrough and host-network access remain isolated. UTM guest exec is asynchronous and runs as SYSTEM; user/account operations need the interactive user context. Temporary execution tasks/scripts were removed.

The private repository required source-only Git bundles rather than copying host credentials. The guest tested a clean committed checkout; future updates can use a new bundle and fast-forward after checking for user changes. [Windows handoff](testing/windows-vm.md) has the commands.

## Accounts and discovery

Windows used the owner's signed-in Codex desktop bundle (CLI 0.167.0-alpha.3.2), Antigravity CLI 1.5.4 and Copilot CLI 1.0.108. All are native ARM64 with valid vendor signatures. Codex ChatGPT readiness passed; Antigravity/Copilot retain honest UnknownAuth preflight metadata despite successful live replies. Codex's Windows Appx bundle required `AIFRONT_CODEX_PATH`; generic discovery does not locate it automatically.

Mac discovery additionally finds known local tools and the bounded VS Code Codex cache. Nonsecret real-provider setup is `.local/aifront/settings.json`, overridable with `AIFRONT_SETTINGS_PATH`; it contains an executable path or an opaque account connection ID. The view and setup store contain no provider credentials. The direct adapter's protected credential namespace is separate from `AIFRONT_SETTINGS_PATH`. The sample is one trusted local session per server, not a multi-user hosted service.

Focused live Codex checks using the owner's existing ChatGPT login remain authorized; do not ask again. Other live provider requests need applicable owner authorization. The three Windows checks above exhausted this task's scoped test plan. No purchases, API-key fallback or distribution licensing are authorized by successful sign-in. The owner has no Claude subscription. Research found no new blanket distribution permission.

## Next work and limits

1. Follow the research [plan](PLAN.md) and [owner shortlist](testing/provider-owner-checks.md). Record sign-in/catalog observations without treating them as permission or inference success; no paid upgrades or automatic prompts.
2. Resolve concrete gates before new adapters: Junie cached-account ACP and retained tools; Poe callback/credential/catalog behavior and API-term scope; Cursor SDK included-plan funding; Muse credential precedence/Contributor privacy and intended workload.
3. Keep negative findings, exact source dates and reopen triggers current. Recheck terms/funding before recommending a new deployment. Existing local/Windows reference evidence does not qualify other hosts, regions or licenses.
4. The test app is optional evidence infrastructure, not the primary product backlog. Engine/mod rebuilding and outreach are deferred; publication needs an explicit project license/visibility decision.

Legacy Terraria Codex chat was owner-reported working; Unity/Godot and mod evidence remains historical. Do not repeat the old SDL/computer-permission investigation. A bounded local Terra continuation job skips dirty trees and cannot detect exact quota resets; it must follow the current blueprint rather than the old game plan.
