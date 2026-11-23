# Windows qualification in an isolated VM

Recorded 2026-11-09 on a macOS Apple Silicon host. The Windows ARM64 test VM used 4 vCPUs, 8 GiB RAM and an 80 GiB sparse disk. This guide describes the evidence and a reproducible isolated setup; it does not assume an existing local VM or signed-in account.

## Recorded Windows environment

Validation ran on Windows 11 Home build **26300.9711**, with an ARM64 processor (CIM architecture `12`). Separately authorized checks passed for the Codex, Antigravity and Copilot routes described below. Credentials and prior conversations were not copied or inspected.

Verified clients and shell:

| Tool | Verified version | Executable location | Architecture and integrity |
| --- | --- | --- | --- |
| Codex desktop's bundled CLI | 0.167.0-alpha.3.2 | Installed Codex Appx `app\resources\codex.exe` | ARM64 (`0xAA64`); valid vendor signature |
| Antigravity CLI | 1.5.4 | `%LOCALAPPDATA%\agy\bin\agy.exe` | ARM64 (`0xAA64`); valid Google signature; SHA512 matches official release manifest |
| GitHub Copilot CLI | 1.0.108 | `%LOCALAPPDATA%\Microsoft\WinGet\Links\copilot.exe` | ARM64 (`0xAA64`); valid GitHub signature; winget verified official archive hash |
| PowerShell 7 | 7.6.9 | `%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe` | ARM64 Microsoft MSIX (`7.6.9.0`); valid Microsoft signature |

Antigravity used its [official installer](https://antigravity.google/docs/getting-started?tab=cli). Copilot used `winget install --id GitHub.Copilot --exact --source winget --scope user --silent --disable-interactivity`; winget also installed its required PowerShell 7 dependency. Both CLIs' version commands ran successfully from the user's PowerShell 7; Copilot's login help confirms `--web-flow`. Sanitized installation versions, paths, PE architectures, signatures and hashes are saved in `.local/windows-vm/provider-install.json`. [Copilot installation](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/install-copilot-cli).

## Direct ChatGPT account checks

The 2026-11-10 reuse/navigation follow-up passed native core and three focused browser cases on `ca3d38f`: active provider resume, saved account Open chat/switch/cancel, and disconnected-account recovery. Desktop and 390/320px account layouts were captured and reviewed. This did not repeat the entire browser, provider or native-store suite. Evidence is `.local/test-results/resume-ux-windows/results.json` and its sibling screenshots directory. Temporary tasks and QA servers were removed without affecting unrelated sessions.

The direct [ChatGPT sign-in adapter](../providers/chatgpt-sign-in.md) was tested in a separate guest checkout to isolate it from existing installed-provider sessions.

| Check | Result | Source |
| --- | --- | --- |
| Offline OAuth/identity, refresh, profiles and response protocol | All 24 cases passed | `989ecd3` |
| Native Windows protected storage | Current-user DPAPI round-trip of 16,000 bytes, overwrite with 16,011 bytes, deletion and absent-record verification passed under an isolated random namespace | `989ecd3` |
| Core, setup, native child lifecycle and overlapping account disconnect/reconnect | Passed | `cba877a` |
| Full browser suite, including three account journeys | All 14 passed in 44.1 seconds | `cba877a` |

Provider/storage source did not change between those checkpoints. .NET and DPAPI ran natively on ARM64 as the interactive user; the browser suite used the existing x64-emulated Chromium. Fixtures never authenticated or called OpenAI. The native storage test did not read any account credentials. Browser account handoffs stayed on localhost. Real direct-route consent, models and inference remain a separate owner test.

The run exposed two test synchronization issues: Windows can briefly retain a released executable image, and a completed backend response can precede the final DOM render. Cleanup now waits for owned child exit and retries only bounded Windows file-sharing failures. JSON checks await scenario/send responses and the matching completed DOM content. No arbitrary sleep or production-response change was introduced.

Sanitized results, logs and reviewed account screenshots are in `.local/test-results/chatgpt-windows/`, with `summary.json` recording the checkpoints and commands. The QA checkout was clean at `cba877a`; its test servers and temporary execution tasks were removed.

## Windows validation evidence

Recorded 2026-11-09 in a guest-local checkout, running as the interactive Windows user:

- .NET SDK **8.0.427**, .NET/ASP.NET Core **8.0.33**, Git **2.56.0.windows.4**, Python **3.13.17** and PowerShell **7.6.9** are ARM64. The SDK was installed per-user from Microsoft's installer; Git and Python used official winget packages with verified installer hashes. SDK, Git and Python executables have valid vendor signatures.
- Source-only Git bundles supplied committed history without sharing host directories or credentials. The guest checkout was fast-forwarded to **e5fbc7c** and was clean after testing.
- The app built with **zero warnings/errors**. Core/content/setup checks passed on **e5fbc7c**, including signed-out/API-key rejection fixtures, native executable discovery and bounded cancellation that confirmed the spawned Windows child process exited.
- **All 11 browser scenarios passed with no skips** on **f1c5458**. The subsequent commit changes only a test's Windows newline assumptions. The shared native CLI fixture exercises readiness/auth recovery, saved setup/reopen/invalidation and executing the copied PowerShell command for a `~` path containing spaces/apostrophes. Fixture retry, Stop, context capture, draft/navigation recovery, safe rich/plain rendering and 320-pixel layouts passed.
- Playwright **1.60.0** has an ARM64 Python driver, but its Chromium **148.0.7778.96** test browser is x64 under Windows emulation. A separate **native ARM64 Edge 157.0.4341.46** smoke passed keyboard Enter, fixture chat, rich/plain preservation, desktop and 320-pixel rendering with no horizontal overflow. These browser architectures are recorded separately.
- Exactly **three live Send attempts** ran through the actual AI-front UI on **ca5b13e**: **one each for Codex, Antigravity and Copilot**, all successful, asking only “What app am I using?” with automatic synthetic context. All identified AI-front test app. No retries, API-key fallback or other provider calls ran. Provider switches began with empty history; rich/plain and Close/Open preserved completed messages without another request. Later fixes affect path presentation and tests; live requests were not repeated.

Codex reused the official desktop bundle through the test host's `AIFRONT_CODEX_PATH` candidate and verified ChatGPT readiness. General CLI discovery does not automatically locate that Appx bundle; no duplicate Codex install or new login was needed. Antigravity and Copilot were found on PATH and correctly retained **UnknownAuth** setup metadata: their adapters cannot independently verify sign-in even though these authorized live responses succeeded.

The prepared SDK executable is `%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe`. If a new terminal cannot find `dotnet`, set `$env:AIFRONT_DOTNET = "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"` for the launcher/runner, and invoke `& $env:AIFRONT_DOTNET` for direct SDK commands.

The Windows run exposed and fixed an actual UI issue where an absolute saved path was shown as unchecked when its display alias used `~`. It also corrected two test assumptions about user-contained temporary paths and Windows line endings. Existing POSIX-shell transport fixture suites are still not qualified on Windows; the native fixture covers readiness and process cancellation, while the three live checks establish only the tested account/client/request paths.

Sanitized evidence on the Mac:

- `.local/windows-vm/windows-validation.json`: environment, revisions, results and exact live counts.
- `.local/test-results/windows-arm64-final/`: final core result, browser log, 24 offline screenshots and native Edge results/screenshots.
- `.local/test-results/windows-arm64-initial/live/`: the three live results and desktop/narrow screenshots. Their normal assistant content is synthetic; no auth/provider protocol dumps are included.

Use separate checkout/settings paths for later account-route tests. Future live calls require applicable authorization; fixtures remain the default.

Remaining native manual checks are real IME composition, screen-reader behavior, zoom and browser clipboard permission prompts. Synthetic composition, keyboard entry and copied-command execution passed; automation did not establish those OS/accessibility interactions. This ARM64 VM does not qualify a native x64 Windows OS, another frontend or distribution rights.

Research after this validation changed Antigravity's release status; see its [current qualification](../providers/antigravity-cli.md). Technical pass records remain accurate and must not be read as release authorization.

### Sign-in reference

These commands are an authentication reference, not a request to repeat live checks. Review the provider dossier before installing or signing in; Antigravity remains blocked for release.

Open **PowerShell 7** from Windows Start, or run `pwsh` in a new Windows terminal. If a scoped Antigravity evaluation is separately authorized, start it in a new empty working folder:

```powershell
New-Item -ItemType Directory -Force "$env:TEMP\AI-front-sign-in" | Out-Null
Set-Location "$env:TEMP\AI-front-sign-in"
& "$env:LOCALAPPDATA\agy\bin\agy.exe"
```

Follow its first-run prompts and personal Google-account browser sign-in. If it asks whether to trust the folder, this is the dedicated sign-in folder, rather than your entire home directory. Stop after sign-in; no test prompt is required. [Antigravity setup](https://antigravity.google/docs/getting-started?tab=cli).

For Copilot, open a **second PowerShell 7 window** so this command is not entered into Antigravity's chat, then run:

```powershell
& "$env:LOCALAPPDATA\Microsoft\WinGet\Links\copilot.exe" login --web-flow
```

Finish the GitHub sign-in/authorization in the guest browser using your own eligible account, then return to the terminal and wait for its success message. No API key or pasted token is needed. The explicit executable paths also work before a terminal picks up the newly installed PATH entries. [Copilot authentication](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli).

## VM preparation reference

The recorded setup used official [UTM 5.0.8](https://github.com/utmapp/UTM/releases/tag/v5.0.8). The 304,304,581-byte DMG matched GitHub's SHA256 `7b2d7b2e2a02b3de1757ef19a8f36573e6d9cceae8c8cca0abcbcaa4a852019a`; macOS code-signature verification and notarized Gatekeeper assessment passed for Turing Software, LLC (`WDNLXAD4W8`).

Official [Windows ARM64 English media](https://www.microsoft.com/en-us/software-download/windows11arm64), build 26300.9457 / 26H2, was 8,528,523,264 bytes. SHA256 `8992f2d2cfd2fa647e579e9eb31fc21f34da8333c29b6170fde17d2ed6623e9c` matched Microsoft's English image table. These hashes identify the inspected versions; use current official media for a new setup.

Create a new ARM64 Windows VM in your chosen private location. The tested configuration used QEMU/hardware virtualization, 4 vCPUs, 8192 MiB RAM, an 80 GiB sparse QCOW2 disk, UEFI and TPM 2.0, shared/NAT networking with **Isolate Guest from Host** enabled and no port forwards. Clipboard, directory sharing and USB passthrough were disabled. Do not attach host home directories or provider credential stores.

1. Boot official Windows media and complete installation using your own license and account. Review Microsoft's EULA personally. Windows specifies at least 2 CPU cores, 4 GB RAM, 64 GB storage, UEFI/Secure Boot and TPM 2.0; check the installed UTM version's Windows-template support. Stop and inspect configuration if prerequisites fail. Do not bypass requirements.
2. Eject the installer ISO. Install official UTM Windows Guest Tools, run Windows Update and restart. Use the installed UTM version's troubleshooting guide for blank-screen or networking issues.
3. Shut Windows down and create a clean snapshot before provider sign-in, or make a stopped copy of the VM bundle if snapshots are unavailable. Later snapshots may contain credentials; keep them private and preserve work before restoring.

The direct UTM download is free; its paid App Store build adds automatic updates. Media availability does not supply a Windows license. Personal Windows Home/Pro initial setup requires internet and a Microsoft account. See [UTM installation](https://docs.getutm.app/installation/macos/), [Windows guide](https://docs.getutm.app/guides/windows/), [snapshots](https://docs.getutm.app/advanced/snapshots/) and [Microsoft requirements](https://www.microsoft.com/en-us/windows/windows-11-specifications).

## Install development tools inside Windows

Use the guest browser and official installers. Select ARM64 variants when available. Do not copy installed tools, user profiles or authentication files from macOS.

- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), **Windows Arm64**. Its SDK includes .NET and ASP.NET Core runtimes. A .NET 10-only installation does not supply the required 8.x runtime. If multiple architectures are installed, set `AIFRONT_DOTNET` to the intended executable. ARM64 uses `C:\Program Files\dotnet\dotnet.exe`; x64 SDKs use its `x64` subdirectory. [Microsoft installation guidance](https://learn.microsoft.com/en-us/dotnet/core/install/windows).
- [Git for Windows ARM64](https://git-scm.com/install/windows).
- [Python 3.13 Windows ARM64 installer](https://www.python.org/downloads/windows/), with pip and the launcher. Use a regular installer rather than the embeddable package. The repository pins Playwright 1.60.0; Microsoft publishes a [Windows ARM64 wheel](https://pypi.org/project/playwright/1.60.0/). Browser download/runtime success is still a qualification check.
- An agent through the official [Codex Windows setup](https://learn.chatgpt.com/docs/windows/windows-sandbox) or [IDE extension](https://learn.chatgpt.com/docs/codex/ide). Owner installs/signs in using the existing ChatGPT account. Choose native Windows/PowerShell execution for this task; a WSL session tests Linux. If the offered app build does not support ARM64, use an official supported CLI/IDE route and record any x64 emulation. No API-key fallback.

Open a fresh PowerShell window after installation. Check:

```powershell
[System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture
$PSVersionTable.PSVersion
git --version
py -3.13 --version
dotnet --info
dotnet --list-sdks
dotnet --list-runtimes
```

Expected: ARM64 OS, an 8.x SDK, `Microsoft.NETCore.App 8.x` and `Microsoft.AspNetCore.App 8.x`. Missing `dotnet` after installation: restart PowerShell or set `$env:AIFRONT_DOTNET = 'C:\Program Files\dotnet\dotnet.exe'`. Use that explicit executable for the core command below if it is absent from PATH.

## Transfer the current source and run offline checks

Clone into the guest filesystem, without sharing the Mac repository:

```powershell
New-Item -ItemType Directory -Force "$env:USERPROFILE\source" | Out-Null
Set-Location "$env:USERPROFILE\source"
git clone https://github.com/iThinker/game_chat_plugin.git
Set-Location game_chat_plugin
git status --short
git rev-parse HEAD
```

A clone contains only pushed commits. Verify the recorded commit matches the intended handoff revision before testing; if it is stale, fetch the intended pushed changes. A private repository may require separate GitHub authorization. The validation instead used a source-only bundle transferred through UTM's guest-file API: clone it with `git clone --branch main <bundle-file> game_chat_plugin`, then set the origin URL. Subsequent bundles can be fetched and merged with `--ff-only`. Never copy host authentication files, `.local`, build outputs or user profiles into the guest.

```powershell
dotnet run --project tests/AIFront.Core.Tests
py -3.13 -m venv .local/aifront-qa-venv
& .\.local\aifront-qa-venv\Scripts\python.exe -m pip install -r tests/AIFront.App.Tests/requirements.txt
& .\.local\aifront-qa-venv\Scripts\python.exe -m playwright install chromium
$env:AIFRONT_SCREENSHOTS = '.local/test-results/aifront-windows-arm64'
& .\.local\aifront-qa-venv\Scripts\python.exe tests/AIFront.App.Tests/run.py
```

The runner owns its temporary loopback server and settings. Start a separate manual review session with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\run-aifront.ps1
```

This invocation changes execution policy only for that process. Open <http://127.0.0.1:5187/> in the **guest** browser; leave **Offline demo** selected. Stop with Ctrl+C. For a busy port use `-Url http://127.0.0.1:5188`. See [sample verification](aifront.md) for scenarios and known exclusions. The shared native CLI fixture now runs the setup checks on Windows; it makes no provider request.

In VS Code, **AI-front: Run test app** uses the native PowerShell launcher on Windows at port 5187. Launch a separate review instance with an explicit `-Url` and isolated settings.

## Windows evidence and handoff

Record commands, exit status, skipped checks and sanitized results. Review desktop and 320/390-pixel layouts. Exercise the actual copied PowerShell install/sign-in/location commands, custom `~` paths containing spaces/apostrophes, terminal restart/rediscovery, native keyboard/IME, drafts, retry and Stop. Native client install/sign-in requires the owner. Do not claim that browser screenshots establish installation or account eligibility.

An ARM64 VM establishes only its tested environment. Windows x64 applications may run through Windows emulation; record that separately from native ARM64. Native Windows x64 and other frontends still need their own evidence. See [platform contract](../spec/platforms.md).

Paste this into the new guest agent after selecting the intended repository:

```text
Continue AI-front Windows ARM64 qualification. Read AGENTS.md, docs/PROGRESS.md,
docs/PRODUCT.md, docs/spec/README.md and docs/testing/windows-vm.md. Verify this
checkout includes the current pushed Mac changes; record the commit.
AI-front is host/provider independent, uses the user's subscription/entitlement,
automatic bounded read-only context, and no host-developer inference liability.
No API keys, billable relay, JSON review or sharing gate. Legacy game plugins are
not the active implementation. Work natively in Windows PowerShell, not WSL.
Default to offline fixtures. Run core and offline browser acceptance, fix native
Windows defects with focused tests, inspect desktop/narrow screens and save work
and evidence frequently. Qualify native executable discovery, quoting, setup,
draft preservation, retry/cancellation and recovery; report skipped checks.
The owner may install/sign into official provider clients. Live tests require
explicit authorization for the selected provider/account; no API-key fallback.
Do not infer authorization for other providers, purchases or distribution.
Use an isolated VM; do not open host shares or import credentials.
Record OS/build/OSArchitecture, shell, SDK/runtime and client architecture/version.
Separate ARM64-native, x64-emulated, offline, live and distribution evidence.
```
