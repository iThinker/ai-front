# Native Windows engine qualification

Recorded 2026-11-11. Source **2c2b9cc** passed the checks below in the existing Windows 11 ARM64 QA VM. This qualifies these offline library and standard-Godot paths; it does not qualify Unity's Windows player, live provider access, distribution rights or another Windows architecture.

## Environment and isolation

- Windows 11 Home build 26300, ARM64. The existing per-user .NET SDK **8.0.427**, host **8.0.33**, reports `win-arm64`. The SDK builds/runs development tests; it is not a Unity/Godot runtime prerequisite.
- Godot **4.7.2.stable.official.ed1daf0bf**, standard Windows ARM64 editor/console, PE machine `0xAA64`, valid Authenticode signature. The [official release](https://github.com/godotengine/godot-builds/releases/tag/4.7.2-stable) supplied `Godot_v4.7.2-stable_windows_arm64.exe.zip`; its SHA256 matched official asset metadata: `2d206e0b1d2366eb3508971c670c52333dcd7218b818102d77ca7ceaa86892ba`.
- Source-only Git bundles fast-forwarded the clean isolated `~/source/game_chat_plugin-chatgpt-qa` checkout. Commands ran as the interactive Windows user through a temporary scheduled task. The primary checkout, installed-provider review session and provider accounts were preserved.
- Godot import generated an untracked script UID before a later source update. The update guard refused the dirty checkout; that test-generated file was preserved in the isolated checkout's ignored `.local/native-qa-checkpoints/` before fast-forwarding to its subsequently committed version. No user changes were discarded.
- The provider executable was the existing **self-contained ARM64 test fixture**, extended with deterministic completion and an owned child process. It is test infrastructure, not a shipped AI-front executable. The offline checks performed no provider authentication, credential copying, inference, purchase or API-key fallback. A separately authorized single Codex live journey is recorded below.

## Results

Every final command exited **0**, with no timeout:

| Command | Evidence |
| --- | --- |
| `dotnet run --project tests/AIFront.Core.Tests -p:PortableLibraries=true` | Runtime assertions confirm Core, CLI bridge and CLI transport are the actual .NET Standard 2.1 assemblies. Context/content/setup/lifecycle checks, injected-launcher isolation and real native parent/descendant cancellation passed. |
| `dotnet run --project tests/AIFront.Core.Tests` | Existing .NET 8 behavior passed the same relevant acceptance checks. |
| `Godot --headless --editor --path engines/godot --import --quit` | Standard native project imported successfully. |
| `Godot --headless --path engines/godot --script res://tests/contract_test.gd` | Native account/model fixture, chat, fresh context, Settings/error recovery, Stop, draft preservation and late-callback handling passed. |
| `Godot --headless --path engines/godot --script res://tests/conformance_test.gd` | Shared normalization/context fixtures and native navigation/setup regressions passed. |
| `Godot --headless --path engines/godot --script res://tests/windows_process_test.gd` | The built-in PowerShell bridge launched the native fixture, verified ChatGPT-mode readiness, delivered JSON/context through stdin with EOF, decoded its known reply, excluded the unapproved environment sentinel, killed the slow owned process tree and removed the private workspace. |

The first Windows wrapper run exposed PowerShell task results appearing in stdout, preventing version recognition. Explicitly discarding asynchronous copy results and suppressing progress output fixed this; the successful run uses the same production environment allowlist. Fixture-only diagnostics established the cause without exposing real provider output.

Sanitized machine-readable results and stdout/stderr logs are under `.local/test-results/native-windows/2c2b9cc-final/`. The earlier failure remains under `1459137-initial/`. Source bundles and test orchestration scripts are preserved under `.local/windows-vm/native-qa/`.

## One authorized Codex live journey

At **043d1c3**, the native Windows ARM64 Godot main scene completed exactly **one** explicit Send through its actual provider/setup/chat controls in headless mode. It reused the existing signed-in official ARM64 Codex Appx executable (`OpenAI.Codex` **26.1103.7773.0**, valid signature); no credentials were copied, login repeated, API key supplied or alternative provider selected.

Automatic context was captured twice: health **75** when setup opened chat, then **42** immediately before Send. The response identified **Godot AI-front Windows example** and health **42**. The process exited 0, with no timeout or frontend error. The driver durably records the Send before activation and performs no retry; the external runner refuses to repeat an existing attempt.

The native UTF-8 `result.json`, sanitized task metadata and stdout/stderr are preserved under `.local/test-results/native-windows/live-043d1c3/`. The task's original PowerShell 5 JSON parsing misdecoded smart quotes in its outer summary; the original Godot result contains the correct UTF-8 reply and is the authoritative content artifact. This did not affect Godot's response handling. No additional request was made to repair test metadata.

This establishes the tested Windows Godot/Codex/ChatGPT-account route, not another provider, model, account or distribution permission. It remains separate from windowed visual/input qualification.

## Managed dependency audit

`dotnet list src/AIFront.Providers.Cli/AIFront.Providers.Cli.csproj package --vulnerable --include-transitive` reported **no vulnerable packages** against NuGet's current sources on 2026-11-11. No unrelated package upgrade was performed.

The staged Unity libraries include Markdig **1.6.0** (BSD-2-Clause), System.Text.Json **8.0.6** (MIT) and System.Text.Encodings.Web **8.0.0** (MIT). The staging scripts supply their license/notice texts and a version/license/SHA256 manifest. Unity supplies its .NET Standard profile dependencies separately. This audit does not cover every Unity-bundled component or grant a project/provider distribution license.

## Remaining qualification

These Windows Godot checks are headless native UI and process tests. They do not establish Windows desktop/narrow visual layout, native IME, screen-reader behavior, a Windows export, Unity Windows Mono/IL2CPP behavior or another live provider route. The Mac native UI/export evidence remains separate. No skipped POSIX-shell fixture suite is represented as a Windows pass.
