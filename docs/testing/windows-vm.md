# Windows qualification in an isolated VM

Updated 2026-11-09. This Mac has Apple Silicon ARM64, 14 physical cores, 24 GiB RAM and approximately 812 GiB free disk space. The test VM uses 4 vCPUs, 8 GiB RAM and an 80 GiB sparse disk.

## Current Windows state

The owner completed Windows installation and signed into Codex, Antigravity and Copilot. The running guest is Windows 11 Home build **26300.9711**, with an ARM64 processor (CIM architecture `12`). The separately authorized Windows validation passed for all three existing accounts. Credentials and prior conversations were not copied or inspected.

Verified clients and shell:

| Tool | Verified version | Executable location | Architecture and integrity |
| --- | --- | --- | --- |
| Codex desktop's bundled CLI | 0.167.0-alpha.3.2 | Installed Codex Appx `app\resources\codex.exe` | ARM64 (`0xAA64`); valid vendor signature |
| Antigravity CLI | 1.5.4 | `%LOCALAPPDATA%\agy\bin\agy.exe` | ARM64 (`0xAA64`); valid Google signature; SHA512 matches official release manifest |
| GitHub Copilot CLI | 1.0.108 | `%LOCALAPPDATA%\Microsoft\WinGet\Links\copilot.exe` | ARM64 (`0xAA64`); valid GitHub signature; winget verified official archive hash |
| PowerShell 7 | 7.6.9 | `%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe` | ARM64 Microsoft MSIX (`7.6.9.0`); valid Microsoft signature |

Antigravity used its [official installer](https://antigravity.google/docs/getting-started?tab=cli). Copilot used `winget install --id GitHub.Copilot --exact --source winget --scope user --silent --disable-interactivity`; winget also installed its required PowerShell 7 dependency. Both CLIs' version commands ran successfully from the user's PowerShell 7; Copilot's login help confirms `--web-flow`. Sanitized installation versions, paths, PE architectures, signatures and hashes are saved in `.local/windows-vm/provider-install.json`. [Copilot installation](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/install-copilot-cli).

## Direct ChatGPT account checks

The 2026-11-10 reuse/navigation follow-up passed native core and three focused browser cases on `ca3d38f`: active provider resume, saved account Open chat/switch/cancel, and disconnected-account recovery. Desktop and 390/320px account layouts were captured and reviewed. This did not repeat the entire browser, provider or native-store suite. Evidence is `.local/test-results/resume-ux-windows/results.json` and its sibling screenshots directory. Temporary tasks and QA servers were removed; the owner's session remained untouched.

The direct [ChatGPT sign-in adapter](../providers/chatgpt-sign-in.md) was tested in a separate guest checkout, `~/source/game_chat_plugin-chatgpt-qa`, so the owner's existing installed-provider session and main checkout remained untouched at `95b8e29`.

| Check | Result | Source |
| --- | --- | --- |
| Offline OAuth/identity, refresh, profiles and response protocol | All 24 cases passed | `989ecd3` |
| Native Windows protected storage | Current-user DPAPI round-trip of 16,000 bytes, overwrite with 16,011 bytes, deletion and absent-record verification passed under an isolated random namespace | `989ecd3` |
| Core, setup, native child lifecycle and overlapping account disconnect/reconnect | Passed | `cba877a` |
| Full browser suite, including three account journeys | All 14 passed in 44.1 seconds | `cba877a` |

Provider/storage source did not change between those checkpoints. .NET and DPAPI ran natively on ARM64 as the interactive user; the browser suite used the existing x64-emulated Chromium. Fixtures never authenticated or called OpenAI. The native storage test did not read any account credentials. Browser account handoffs stayed on localhost. Real direct-route consent, models and inference remain a separate owner test.

The run exposed two test synchronization issues: Windows can briefly retain a released executable image, and a completed backend response can precede the final DOM render. Cleanup now waits for owned child exit and retries only bounded Windows file-sharing failures. JSON checks await scenario/send responses and the matching completed DOM content. No arbitrary sleep or production-response change was introduced.

Sanitized results, logs and reviewed account screenshots are in `.local/test-results/chatgpt-windows/`, with `summary.json` recording the checkpoints and commands. The isolated QA checkout is clean at `cba877a`; its test servers and temporary execution tasks were removed. The owner's main installed-mode session is preserved.

## Windows validation evidence

Recorded 2026-11-09 in the guest's own checkout, `~/source/game_chat_plugin`, running as the interactive Windows user:

- .NET SDK **8.0.427**, .NET/ASP.NET Core **8.0.33**, Git **2.56.0.windows.4**, Python **3.13.17** and PowerShell **7.6.9** are ARM64. The SDK was installed per-user from Microsoft's installer; Git and Python used official winget packages with verified installer hashes. SDK, Git and Python executables have valid vendor signatures.
- The private repository could not be cloned without a separate Git Credential Manager authorization. Source-only Git bundles supplied committed history without sharing host directories or credentials. The guest checkout was fast-forwarded to **e5fbc7c** and was clean after testing.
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

At the end of that original run, the guest review app was left at <http://127.0.0.1:5187/> in **Offline demo**, with a fixture conversation. The owner subsequently selected **installed** mode; preserve that session. Its settings use the separate `.local/aifront/windows-review-settings.json`. New account-route tests use the separate checkout above. Future live calls still require applicable owner authorization; fixtures remain the default.

Remaining native manual checks are real IME composition, screen-reader behavior, zoom and browser clipboard permission prompts. Synthetic composition, keyboard entry and copied-command execution passed; automation did not establish those OS/accessibility interactions. This ARM64 VM does not qualify a native x64 Windows OS, another frontend or distribution rights.

Research after this validation changed Antigravity's release status; see its [current qualification](../providers/antigravity-cli.md). Technical pass records remain accurate and must not be read as release authorization.

### Sign-in reference

The recorded validation used existing completed sign-ins. These steps are for future recovery, not actions to repeat now.

Open **PowerShell 7** from Windows Start, or run `pwsh` in a new Windows terminal. Start Antigravity in the prepared empty working folder:

```powershell
Set-Location "$env:USERPROFILE\AI-front-sign-in"
& "$env:LOCALAPPDATA\agy\bin\agy.exe"
```

Follow its first-run prompts and personal Google-account browser sign-in. If it asks whether to trust the folder, this is the dedicated sign-in folder, rather than your entire home directory. Stop after sign-in; no test prompt is required. [Antigravity setup](https://antigravity.google/docs/getting-started?tab=cli).

For Copilot, open a **second PowerShell 7 window** so this command is not entered into Antigravity's chat, then run:

```powershell
& "$env:LOCALAPPDATA\Microsoft\WinGet\Links\copilot.exe" login --web-flow
```

Finish the GitHub sign-in/authorization in the guest browser using your own eligible account, then return to the terminal and wait for its success message. No API key or pasted token is needed. The explicit executable paths also work before a terminal picks up the newly installed PATH entries. [Copilot authentication](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/authenticate-copilot-cli).

## Prepared on this Mac

- Installed official [UTM 5.0.8](https://github.com/utmapp/UTM/releases/tag/v5.0.8) in `/Applications/UTM.app`. The 304,304,581-byte DMG matched GitHub's SHA256 `7b2d7b2e2a02b3de1757ef19a8f36573e6d9cceae8c8cca0abcbcaa4a852019a`. macOS code-signature verification passed and Gatekeeper accepted its notarized Turing Software, LLC Developer ID (`WDNLXAD4W8`).
- Downloaded official Windows ARM64 English ISO from [Microsoft](https://www.microsoft.com/en-us/software-download/windows11arm64), without an account or EULA acceptance: build 26300.9457, 26H2, 8,528,523,264 bytes. SHA256 `8992f2d2cfd2fa647e579e9eb31fc21f34da8333c29b6170fde17d2ed6623e9c` matches Microsoft's English image table. Media: `.local/windows-vm/Windows11-arm64-en-US-26300.9457.iso`.
- Created and registered `AI-front Windows ARM64 QA`, UUID `10462AB3-B941-4199-9E9E-5B4F3065D3AE`, at `.local/windows-vm/AI-front Windows ARM64 QA.utm`. Configuration: ARM64 QEMU/hardware virtualization, 4 vCPUs, 8192 MiB RAM, verified 80 GiB sparse QCOW2 disk, UEFI and TPM 2.0, shared/NAT network with **Isolate Guest from Host** enabled and no port forwards. Clipboard, directory sharing and USB passthrough are disabled. The official UTM guest-tools virtual CD is attached.
- Initial staging booted the verified ISO to **Windows 11 Setup → Select language settings**, leaving EULA/edition/account choices to the owner. That historical staging evidence is saved in `.local/windows-vm/preparation.json`; the owner subsequently completed Windows setup as recorded above.
- Preserve this VM directory and its installer media: they are registered test assets despite the `.local` location. Do not remove them during scratch/build cleanup.

VM location on this Mac: `~/Documents/Work/game_chat_plugin/.local/windows-vm/AI-front Windows ARM64 QA.utm`. UTM retains a registered shortcut to it; `~` means the current user's home folder.

The direct UTM download is free; its paid App Store build adds automatic updates. Windows media availability does not supply a Windows license. The owner must provide a valid license and accept Microsoft's guest terms. Personal Windows Home/Pro initial setup requires internet and a Microsoft account. [UTM installation](https://docs.getutm.app/installation/macos/), [UTM Windows guide](https://docs.getutm.app/guides/windows/), [Microsoft requirements](https://www.microsoft.com/en-us/windows/windows-11-specifications).

## Windows installation reference

The owner has completed OS setup. Retain these steps for a new installation or recovery; do not reinstall the current guest.

1. Open UTM and select `AI-front Windows ARM64 QA`. If its shortcut is missing, open `.local/windows-vm/AI-front Windows ARM64 QA.utm` in Finder. Leave shared directories empty, guest/host network isolation enabled, and clipboard/directory sharing disabled. Do not attach host home directories or provider credential stores.
2. Continue from the language screen. If restarting, press a key when prompted to boot the installer. If the boot prompt times out into `Shell>`, type `exit`, choose **Boot Manager**, select the first **UEFI QEMU USB HARDDRIVE** entry, and press Enter again at the boot prompt; this was exercised successfully. Owner: review and accept the Windows EULA, select the edition covered by your license, and finish account/login setup. Do not use requirement-bypass instructions. Windows specifies at least 2 CPU cores, 4 GB RAM, 64 GB storage, UEFI/Secure Boot and TPM 2.0; current UTM provides Secure Boot/TPM for its Windows template. If prerequisites fail, stop and inspect configuration. [Windows requirements](https://www.microsoft.com/en-us/windows/windows-11-specifications), [UTM guide](https://docs.getutm.app/guides/windows/).
3. Eject the installer ISO after installation. Install UTM Windows Guest Tools inside the guest, run Windows Update and restart. If setup shows a blank screen or lacks networking, use the troubleshooting for the installed UTM version in its official guide; do not fetch third-party driver bundles.
4. Shut Windows down. In UTM's **Snapshots** tab create `Clean Windows before provider login`. A stopped copy of the entire VM bundle is the fallback if this build lacks snapshots. Keep snapshots private: later snapshots may include signed-in credentials. Restore only after saving uncommitted work outside that snapshot. [UTM snapshots](https://docs.getutm.app/advanced/snapshots/).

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

A clone contains only pushed commits. Verify the recorded commit matches the intended handoff revision before testing; if it is stale, fetch the owner's pushed changes. A private repository may require the owner's separate GitHub authorization. The validation instead used a source-only bundle transferred through UTM's guest-file API: clone it with `git clone --branch main <bundle-file> game_chat_plugin`, then set the origin URL. Subsequent bundles can be fetched and merged with `--ff-only`. Never copy host authentication files, `.local`, build outputs or user profiles into the guest.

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

In VS Code, **AI-front: Run test app** and **AI-front: Review preview** use the native PowerShell launcher on Windows, on ports 5187 and 5188 respectively.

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
The owner may install/sign into official provider clients. Focused live Codex
tests with their existing ChatGPT login are authorized; no API-key fallback.
Do not infer authorization for other providers, purchases or distribution.
Use only the new isolated VM; do not open host shares or import credentials.
Record OS/build/OSArchitecture, shell, SDK/runtime and client architecture/version.
Separate ARM64-native, x64-emulated, offline, live and distribution evidence.
```
