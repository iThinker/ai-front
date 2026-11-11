# Junie installation investigation

Checked 2026-11-10 on **macOS 27.2, Apple Silicon (`Darwin arm64`)**. Installed official **Junie 26.11.1 (4020.7)** locally and exercised version/help only. No login, registration, terms acceptance, project scan, inference, model download or payment occurred.

## Provenance and installation

The [official quickstart](https://junie.jetbrains.com/docs/junie-cli-usage.html) supplies `curl -fsSL https://junie.jetbrains.com/install.sh | bash`. Downloaded and inspected its payload first at ignored `.local/tools/junie/research/install.sh`; SHA-256 `d2bdb9679e739ebf15cea09e8c1154f1dc78974a11c42ff2c773903a720927b2` identifies that inspected script.

The installer hardcodes `~/.local/bin` and `~/.local/share/junie`; normal mode may edit shell profiles. Initial investigation stopped before execution. The subsequently authorized archive fallback used its own [vendor manifest](https://raw.githubusercontent.com/jetbrains-junie/junie/main/update-info.jsonl), selecting [official macOS ARM64 release 4020.7](https://github.com/JetBrains/junie/releases/download/4020.7/junie-release-4020.7-macos-aarch64.zip). The archive's SHA-256 matched the **published** value:

```text
c4d691e0be61df851b04f91e3955c6286f9a4284184f05c249cc508f76ea3f43
```

Inspected all 292 archive entries before extraction: no absolute/traversal paths or symlinks. Extracted with Apple's `ditto` into `.local/tools/junie/4020.7`, preserving the signed bundle. `codesign --verify --deep --strict` passed; signer **JetBrains s.r.o.**, Team ID **2ZEFAR8TH3**, native arm64, stapled notarization ticket. `spctl --assess --type execute` accepted it as **Notarized Developer ID**. These establish downloaded binary provenance, not service permission.

## Safe inspection and observed limits

From the repository root, this prefix reproduces offline help without changing `HOME` or shell profiles:

```sh
junie_binary="$PWD/.local/tools/junie/4020.7/Applications/junie.app/Contents/MacOS/junie"
cd .local/tools/junie/empty
sandbox-exec -p '(version 1) (allow default) (deny network*)' "$junie_binary" --help
```

`--version`, `--help` and `--acp true --help` each exited zero under this network-denied sandbox from the empty directory. The program wrote ordinary process logs under `~/.junie/logs`; no interactive agent was launched. ACP help is the common parser's help, **not an ACP handshake or session test**. Help output is retained at `.local/tools/junie/research/acp-help.txt`.

The help advertises config/MCP/model/skill/agent discovery controls, JSON streaming, ACP, and `--skip-update-check`. Crucially, `--allowed-tools` says **terminal tools always stay** in noninteractive mode. These flags do not prove a tool-free execution boundary. Cached-account ACP authentication, startup hooks, output/error/cancel behavior and account storage remain untested.

## Owner account setup, if evaluation resumes

For a scoped personal official-client evaluation, follow the [owner steps](provider-owner-checks.md#junie-owner-steps): launch from a fresh empty directory and choose **Continue with JetBrains account**, as described in the [official quickstart](https://junie.jetbrains.com/docs/junie-cli-usage.html). Existing accounts suffice; otherwise register at [JetBrains Account](https://account.jetbrains.com/). The owner must review any displayed agreement. Do not add API keys, purchase a plan or submit a prompt for the authentication check. General-host implementation remains subject to the separate [provider gates](../providers/junie.md); those release questions do not themselves forbid ordinary personal-client sign-in.

[Junie Lite](https://junie.jetbrains.com/docs/junie-lite.html) is a standing free baseline with **no card required**. Its underlying model may change, fixed quotas are unpublished, and capacity exhaustion stops requests rather than falling back. Select Lite explicitly. A later authorized account test could establish whether cached browser login serves ACP Lite without manual tokens; [headless documentation](https://junie.jetbrains.com/docs/junie-headless.html) still prescribes a generated token. This install cannot establish general-chat permission, downstream distribution or effective isolation. Login/inference remains outside this completed inspection scope.
