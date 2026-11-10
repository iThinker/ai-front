# Windows qualification in an isolated VM

Updated 2026-11-09. This Mac has Apple Silicon ARM64, 14 physical cores, 24 GiB RAM and approximately 812 GiB free disk space. The test VM uses 4 vCPUs, 8 GiB RAM and an 80 GiB sparse disk.

## Current Windows state

The owner completed Windows installation and reported signing into Codex. The running guest is Windows 11 Home build **26300.9711**, with an ARM64 processor (CIM architecture `12`). Codex credentials, account state and history were not inspected during this installation work.

Installed under the interactive Windows user's account, without starting provider login or sending inference:

| Tool | Verified version | Executable location | Architecture and integrity |
| --- | --- | --- | --- |
| Antigravity CLI | 1.5.4 | `%LOCALAPPDATA%\agy\bin\agy.exe` | ARM64 (`0xAA64`); valid Google signature; SHA512 matches official release manifest |
| GitHub Copilot CLI | 1.0.108 | `%LOCALAPPDATA%\Microsoft\WinGet\Links\copilot.exe` | ARM64 (`0xAA64`); valid GitHub signature; winget verified official archive hash |
| PowerShell 7 | 7.6.9 | `%LOCALAPPDATA%\Microsoft\WindowsApps\pwsh.exe` | ARM64 Microsoft MSIX (`7.6.9.0`); valid Microsoft signature |

Antigravity used its [official installer](https://antigravity.google/docs/getting-started?tab=cli). Copilot used `winget install --id GitHub.Copilot --exact --source winget --scope user --silent --disable-interactivity`; winget also installed its required PowerShell 7 dependency. Both CLIs' version commands ran successfully from the user's PowerShell 7; Copilot's login help confirms `--web-flow`. Sanitized versions, paths, PE architectures, signatures and hashes are saved in `.local/windows-vm/provider-install.json`. These are installation/startup checks, not account or AI-front qualification. [Copilot installation](https://docs.github.com/en/copilot/how-tos/copilot-cli/set-up-copilot-cli/install-copilot-cli).

### Owner sign-in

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

A clone contains only pushed commits. Verify the recorded commit matches the intended handoff revision before testing; if it is stale, fetch the owner's pushed changes. Do not copy `.local`, credentials, build outputs or Mac user profiles into the guest.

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

This invocation changes execution policy only for that process. Open <http://127.0.0.1:5187/> in the **guest** browser; leave **Offline demo** selected. Stop with Ctrl+C. For a busy port use `-Url http://127.0.0.1:5188`. See [sample verification](aifront.md) for scenarios and known exclusions. The POSIX installed-client mock is skipped on Windows; a pass does not establish native provider readiness.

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
