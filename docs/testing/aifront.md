# AI-front sample verification

Model-search follow-up (2026-11-10): Poe offline metadata/protocol tests, app build and five focused browser journeys passed at `a1bb01d` (15.950s). The search journey was extended for dynamic catalog reload and provider reset, then passed on final `d5e0ed0` (7.430s). It covers the five/six boundary, local case-insensitive name/ID/publisher matching, clear/no-results, optional escaped details, expandable long descriptions, keyboard/composition, no requests per keystroke, removed-selection recovery and preserved drafts. Main and QA reviewed desktop/320px screenshots under `.local/test-results/model-search/`; only one Clear action remains. Previous error/Settings and native-link regressions were included in the five-case run. Actual public Poe metadata also showed 204 eligible models, `muse` filtering to five and supplied details while preserving the saved model/draft. There was no new Windows or live inference run; native OS IME remains unqualified.

Recovery-layout follow-up (2026-11-10): Core checks, app build and **eight focused browser journeys** passed at `386d3a4` (18.419 seconds). The credits fixture reproduces the owner's error with long labels; tests verify one model control, screen-scoped errors/Retry, preserved drafts/failures, actual keyboard focus, non-overlapping controls and exactly one explicit send across navigation. Desktop/320px screenshots were reviewed by implementation, QA and the main session; a cramped header found during review was corrected and recaptured. Evidence: `.local/test-results/recovery-ui-review/`. No live provider requests or Windows rerun occurred.

Latest follow-up (2026-11-10): Poe/core/desktop offline suites and **six focused browser journeys** passed at `2c81c3a`. The added journeys cover direct model recovery with preserved drafts/questions and setup/usage/assistant links through the guarded external-browser port, including keyboard/middle/platform-modifier activation, failure/retry, unsafe URLs and foreign requests. Desktop/320px screenshots were reviewed under `.local/test-results/poe-recovery-links/`. A real VS Code **Manage usage** click visibly opened Poe settings in Firefox without replacing the chat; real model-picker Back preserved the question. No agent-initiated Poe inference or new Windows run occurred. The owner's original model rejection remains unverified; provider failure categories now survive the shared frontend boundary.

Updated 2026-11-10: the Poe addition validates all **17 Mac browser cases across runs**: 16 passed initially; a stale-Retry test was corrected and four affected cases passed on rerun. Poe/core/desktop offline suites also passed, with desktop/390px/320px layouts reviewed. Windows ARM64 at `5f3ae85` passed those three suites and three focused browser fixtures. Later `61ac0fd` auth-error and `7f1037b` reopen-recovery fixes have focused Mac evidence only. No agent-initiated Poe inference occurred; owner consent and public catalog retrieval are separate evidence. Results: `.local/test-results/poe-chat/` and `.local/test-results/poe-windows/summary.json`.

The earlier active-provider fix passed all 15 Mac browser scenarios and three focused Windows account journeys at `ca3d38f`. Keep the earlier full Windows baseline below separate from the latest focused run. The offline suite makes no live requests.

Earlier authorized Codex CLI evidence automatically found the owner's installation and verified its ChatGPT login. One request, “What app am I using?”, rendered the app name with basic emphasis. Broader formatting is covered by offline fixtures. This CLI result does not establish the new direct ChatGPT route's authorization or inference.

The sample app is a local harness for the shared presenter. Its default mode uses offline fixtures: it does not log in, launch provider executables, or make inference requests. **Your accounts** is a separate, explicit mode for direct account and installed-client adapters; it does not by itself establish provider eligibility or distribution approval.

The initial ChatGPT account addition passed 24 offline provider scenarios and 14 browser scenarios. The subsequent reuse fix adds an active-provider journey and extends saved-account checks: transcript/draft/request preservation without OAuth, local Open chat, explicit Reconnect, cancelled account changes and cleared history after a confirmed account switch. Existing CLI and permission/expiry/cancellation cases remain. The [provider guide](../providers/chatgpt-sign-in.md) records real-sign-in and platform evidence separately.

Run the direct provider protocol suite without contacting OpenAI:

```sh
dotnet run --project tests/AIFront.ChatGpt.Tests
```

An additional opt-in native credential-store check uses a new random namespace, synthetic 16 KiB data, overwrite and deletion. It does not read the app's account records or authenticate:

```sh
dotnet run --project tests/AIFront.ChatGpt.Tests -- --native-store-test
```

The native-store switch runs that check only; run both commands for protocol and platform-storage evidence. The regular protocol suite verifies PKCE/callback binding, issued registrations, signed token validation, permission checks, account isolation, refresh rotation across provider instances, revoked/failed sessions, bounded streaming/refusals and safe terminal failures. Real browser consent, account-specific model availability and live response completion require owner action; an offline pass is not proof of them.

Poe and the default-browser host have separate offline suites:

```sh
dotnet run --project tests/AIFront.Poe.Tests
dotnet run --project tests/AIFront.PoeAuthProbe.Tests
dotnet run --project tests/AIFront.Desktop.Tests
```

The [Poe owner flow](poe-authentication.md) reuses a saved credential and selects a model before chat. Automated fixtures cover this journey without user points. Native browser dispatch was visibly verified on macOS; Windows accepted a launch and visited a local fixture, but an OS-update screen prevented visual confirmation. Neither check performed provider sign-in or inference.

Run the repeatable browser check with Python 3.9 or newer, .NET SDK 8 and the ASP.NET Core 8 runtime. The runner checks `AIFRONT_DOTNET`, then `DOTNET`, then `PATH`, and finally installed Unity SDKs on macOS:

```sh
python3 -m venv .local/aifront-qa-venv
.local/aifront-qa-venv/bin/pip install -r tests/AIFront.App.Tests/requirements.txt
.local/aifront-qa-venv/bin/python -m playwright install chromium
.local/aifront-qa-venv/bin/python tests/AIFront.App.Tests/run.py
```

The runner starts and stops its own server on an available loopback port, uses temporary settings, and launches headless Chromium. It covers:

- All four CLI providers’ terminal-opening, install/sign-in and optional locate/paste instructions; separate copyable commands and expected lookup output; found versus suggested locations, manual correction and rediscovery. Direct ChatGPT setup uses account choices and browser sign-in instead of path controls.
- Home-directory paths displayed with `~`, canonical saved paths and unchanged-session/history preservation after equivalent path confirmation. Exact login-command copying covers spaces/apostrophes; a copied POSIX `~/…` command runs against a harmless temporary executable beneath the existing home directory.
- Offline demo versus Your accounts through the separate Developer tools pane; every development control remains outside AI-front and hidden when that pane is collapsed, including at 320 pixels. Missing-client errors, canceled setup checks, mock sign-in recovery, saved setup reuse and a deleted executable.
- Composer focus, Enter/Shift+Enter, synthetic IME composition across polling, draft/history preservation during navigation, oversized-message rejection and local connection recovery.
- Waiting/Stop, explicit retry with fresh context, retained errors, provider switching, reset and loopback request restrictions.
- Saved Poe connection to explicit model choice and chat; empty/failed catalog recovery; model changes; provider-built native browser handoff without an embedded popup. Public model availability and missing prices never imply entitlement or free usage.
- Safe Markdown headings, emphasis, lists, quotes, code and explicit links; a development-only switch demonstrates the same completed conversation in a readable text-only frontend without another provider call or state change.
- The observed Copilot answer `{"response":"You’re using the AI-front test app."}` becomes conversational text. Requested JSON and unrecognized multi-field JSON remain intact data, including meaningful `response` fields. Streaming uses the normalized shared state rather than provider-specific browser extraction.
- Raw HTML stays inert text; unsafe links are inactive; remote Markdown images render only their alternate text. The malicious fixture executes no script and makes no remote image request.
- Desktop screenshots and 320-pixel setup/rich chat/plain chat plus 390-pixel general chat layouts without horizontal page scrolling.

The installed-setup scenario uses a shared local mock executable; it never launches a real provider or sends inference. It runs on Windows as well as macOS, including readiness/recovery and executing copied PowerShell commands. Its first Windows build may restore a .NET runtime pack. The core suite also verifies bounded cancellation and exit of a real fixture child process. Developer context controls are outside AI-front; no JSON review or approval is required to send. A headless pass alone is not native input, installation or real-account acceptance.

To refresh screenshots, set `AIFRONT_SCREENSHOTS=.local/test-results/aifront` when running the suite. The output includes each provider’s initial setup and expanded instructions at desktop and narrow widths, plus provider selection, offline setup, chat, rich-chat, rich-chat-narrow, plain-chat-narrow and product-pane-narrow.

For manual inspection, run `./scripts/run-aifront.sh` and open http://127.0.0.1:5187/. Start in Offline demo. Expand the separate Developer tools pane to change Provider mode, fixture scenarios, response renderer or the next captured context. The external badge identifies the current mode even while that pane is collapsed. Mode and scenario changes restart the flow; changing only the renderer preserves the conversation and sends no request.

Before accepting a native platform, check the cases browser automation cannot establish:

- On a fresh supported OS, follow the displayed terminal-opening, install/sign-in steps, reopen the app, and verify automatic discovery. Confirm manual path recovery after moving the executable or installing outside PATH. In Windows PowerShell, run a copied login command for a `~` path containing spaces/apostrophes; macOS automation cannot establish native PowerShell execution. Installation and sign-in stay owner actions.
- Use a real Japanese/Chinese/Korean IME, keyboard-only navigation and a screen reader. Composition must survive polling; Enter must select a composition candidate before it sends a message.
- Check browser zoom, native clipboard permissions and a narrow window. Wrapped command display must copy the exact command, and every setup/chat action must remain reachable.
- With the intended account, verify provider eligibility, quota/auth failures and recovery through its own client. Only Codex with the owner's existing ChatGPT login is authorized for focused live checks; other providers' inference and purchases require explicit owner action.

The automated suite passes all 14 scenarios on Windows ARM64 at `cba877a`, using x64-emulated Chromium; the native core/account lifecycle run also passes. Direct-account protocol and isolated DPAPI checks passed on unchanged provider code at `989ecd3`. The earlier native Edge smoke and three CLI live checks remain separate [Windows evidence](windows-vm.md#windows-validation-evidence). The text-only mode demonstrates the portable fallback in this reference app, not a separate native frontend. Rich HTML is a renderer-local projection, not a required wire format. Native Windows x64, Linux, actual IME/accessibility and wider account/distribution qualification remain separate.

The separate live check asks “What app am I using?” once through the installed Codex CLI using the existing ChatGPT login and automatic synthetic context. It checks that the rendered response identifies AI-front test app. It is excluded from the offline runner and requires an owner-authorized live test. Use automatic discovery to verify the complete installed-client journey, or supply the absolute executable path with `--codex-path`/`AIFRONT_CODEX_PATH`:

```sh
.local/aifront-qa-venv/bin/python tests/AIFront.App.Tests/live_codex.py --run-one-live-codex --auto-discover
```

The sanitized result is written to `.local/test-results/aifront-live.json`, including discovery source, readiness, the single-request count and, on future runs, normalized text/format/plain-text fields. The recorded request captured the rendered sentence only; it was not repeated to collect more metadata. A successful run also captures `.local/test-results/aifront/live-codex-chat.png`.
