# AI-front sample verification

Recorded 2026-11-09 on macOS: app/bridge builds and focused core checks pass; two headless browser scenarios pass, including context-edit draft preservation and reset. Desktop provider/setup/chat and narrow chat screenshots were reviewed. One explicitly authorized Codex request through the new app returned the synthetic application and status correctly; other providers were not called. This is reference-app evidence, not production or cross-platform qualification.

The sample app is a local harness for the shared presenter. Its default mode uses offline fixtures: it does not log in, launch provider executables, or make inference requests. Installed-client mode is a separate, explicit selection and does not by itself establish provider eligibility or distribution approval.

Run the repeatable browser check with Python 3.9 or newer, .NET SDK 8 and the ASP.NET Core 8 runtime. The runner checks `AIFRONT_DOTNET`, then `DOTNET`, then `PATH`, and finally installed Unity SDKs on macOS:

```sh
python3 -m venv .local/aifront-qa-venv
.local/aifront-qa-venv/bin/pip install -r tests/AIFront.App.Tests/requirements.txt
.local/aifront-qa-venv/bin/python -m playwright install chromium
.local/aifront-qa-venv/bin/python tests/AIFront.App.Tests/run.py
```

The runner starts and stops its own server on an available loopback port, uses a temporary settings path, and launches headless Chromium. The checks cover provider setup, reopen, keyboard input, retry, cancellation, context refresh, provider switching, and loopback request restrictions. Developer context controls are outside AI-front; no JSON review or approval is required to send. A headless pass alone is not visual or real-account acceptance.

For manual inspection, launch the app with `dotnet run --project apps/AIFront.TestApp -- --urls http://127.0.0.1:5187` and open that address. The developer panel changes fixture scenarios and the next captured context. Use the offline mode unless the owner explicitly chooses an installed client. Other providers' live requests and any purchases require explicit owner action.

The separate live check sends one synthetic request through the installed Codex CLI using the existing ChatGPT login. It is excluded from the offline runner and requires an owner-authorized live test. Supply the absolute executable path explicitly, or set `AIFRONT_CODEX_PATH`:

```sh
.local/aifront-qa-venv/bin/python tests/AIFront.App.Tests/live_codex.py --run-one-live-codex --codex-path /absolute/path/to/codex
```

The sanitized result is written to `.local/test-results/aifront-live.json`.
