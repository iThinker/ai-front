# AI-front test app

This is a local frontend test harness for the reusable AI-front core, not a production or hosted backend. It defaults to offline fixtures; the badge remains visible in both modes. Fixture replies are simulated and do not establish provider account access.

Run from the repository root with the .NET 8 SDK:

```sh
./scripts/run-aifront.sh
```

The launcher uses `AIFRONT_DOTNET`, a `dotnet` on PATH, or an available Unity SDK, in that order. Open http://127.0.0.1:5187. The harness trusts one local test session shared by all tabs; only use it on a trusted computer and close it when finished. It rejects foreign Host and Origin headers and requires a custom header on mutations. It does not support remote access or serve as a security boundary against other local processes. Do not enter credentials into the app or developer controls.

Expand the separate Developer tools pane and choose **Offline demo** or **Your accounts**. Changing mode restarts the flow; collapsing Developer tools leaves a complete product pane. Context and guidance changes require Apply context; switching modes does not apply unsaved edits. Context is automatically captured on open and before sending, without a review step. Reset cancels the previous session.

In **Your accounts**, select **ChatGPT → Continue with ChatGPT** for first-time browser sign-in. No executable or API key is needed. Finish the permission screen, then return here; successful authorization opens chat. Selecting the already active provider resumes the current chat. **Settings → Change account** offers **Open chat** for a connected saved account, explicit **Reconnect**, and a separate **Use another account** action. Settings also shows Manage usage and Disconnect. See the [adapter guide](../../docs/providers/chatgpt-sign-in.md) for eligibility, protected storage and evidence. Use the system browser for real authorization; embedded-browser support is not assumed. Setup never performs inference.

The CLI providers still require an installed, authenticated official client. Their setup includes numbered platform-specific instructions, copyable commands and a detected or suggested executable path. Find installation again explicitly refreshes discovery; an edited path remains until confirmation or rediscovery. Discovery checks PATH and standard locations, with repository-local tools supplied by this harness. On macOS, it also checks the bounded VS Code Codex SDK cache; `AIFRONT_CODEX_PATH` can supply another location. Detected clients show confirmation first; missing clients and errors expand the full instructions. Invalid explicit paths do not silently fall back. No client is installed automatically, and preflight does not establish distribution rights.

Offline scenarios exercise chat success/error/slow response, invalid setup, account permission denial/expiry/waiting, formatted output, response envelopes, intentional JSON and untrusted markup. Account handoffs stay on localhost and create no provider registration. The development-only renderer switch shows the same conversation as safe rich text or readable plain text without sending another request. Provider output cannot execute HTML, load remote images or activate unsafe links.

Your accounts mode stores only the provider ID and its executable path or opaque account connection reference in `.local/aifront/settings.json`, using atomic replacement. Credentials remain in the approved client or direct adapter's protected store. Fixtures use separate in-memory settings. Set `AIFRONT_SETTINGS_PATH` to override frontend configuration for isolated tests; this does not change the direct adapter's credential namespace. Native storage tests use their own random namespace. Developer context and transcripts are in memory; use synthetic data. These controls and this localhost HTTP transport are examples, not requirements for another frontend.
