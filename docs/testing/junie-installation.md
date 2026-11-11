# Junie installation investigation

Checked 2026-11-10 on macOS (`Darwin arm64`). **Download/inspection only; no Junie version installed or executed.** No login, account creation, terms acceptance, project scan, inference, model download or payment occurred.

## Observed installer boundary

The [official quickstart](https://junie.jetbrains.com/docs/junie-cli-usage.html) supplies `curl -fsSL https://junie.jetbrains.com/install.sh | bash`. Instead of executing the pipe, downloaded its HTTPS payload to the ignored repository-local location `.local/tools/junie/research/install.sh` and inspected it. SHA-256:

```text
d2bdb9679e739ebf15cea09e8c1154f1dc78974a11c42ff2c773903a720927b2
```

The script hardcodes installation destinations to `~/.local/bin` and `~/.local/share/junie`; its command flags only expose help and optional local-model setup. Normal installation writes a shim/current link and may edit shell profiles. Its internal one-shot mode avoids shim/PATH changes but still uses the owner's home data directory. It does not provide the requested isolated installation prefix. **Stopped before execution**, as scoped instructions required. No home-directory or shell-profile override was attempted.

The script references the vendor's `jetbrains-junie/junie` GitHub release manifest, verifies published archive SHA-256 when available, and uses Apple's `ditto` to preserve signed macOS bundles. These are inspected installer behaviors, not evidence that a binary signature/hash was verified here. No installed version, native help, ACP help or usable safe launch prefix can be reported. The prepared empty directory is `.local/tools/junie/empty`.

## Owner setup, if evaluation resumes

Use the [official quickstart](https://junie.jetbrains.com/docs/junie-cli-usage.html), review its current installer, and intentionally choose its normal user-level installation or first establish a supported isolated alternative. Do not run an interactive agent in the repository for setup investigation. After installation qualification, launch from an empty directory and choose **Continue with JetBrains account**. An existing account suffices; otherwise register a free account at [JetBrains Account](https://account.jetbrains.com/). Inspect the displayed agreement before accepting it.

[Junie Lite](https://junie.jetbrains.com/docs/junie-lite.html) explicitly requires no card and is a standing free baseline, not a paid-plan trial. Its underlying model can change, published fixed quotas are absent, and capacity exhaustion stops requests rather than falling back. Select Lite explicitly; do not add API keys or purchase a plan.

The purpose of a later scoped test is to establish version/platform, startup/config isolation and whether ACP can use cached browser-account Lite access without manual tokens. Installation alone cannot answer general-chat permission, downstream distribution or effective tool isolation. [Provider gates](../providers/junie.md) remain open; [headless docs](https://junie.jetbrains.com/docs/junie-headless.html) still prescribe a generated token. Any account or inference test requires separate applicable owner authorization.
