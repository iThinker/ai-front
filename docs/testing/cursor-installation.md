# Cursor CLI installation and sign-in

Inspected 2026-11-10 on macOS ARM64. Official CLI **2026.11.10-731fb78** was inspected; account authentication and inference were outside that inspection. See the [provider assessment](../providers/cursor.md) for entitlement, workload and deployment limits. Installing this client does not qualify a general AI-front adapter.

## Authentication reference

After extracting the inspected release into the repository-local layout below, run from the repository root:

```sh
mkdir -p .local/tools/cursor/empty
cd .local/tools/cursor/empty
../2026.11.10-731fb78/cursor-agent login
```

Complete the official browser flow with your existing Cursor account. Review any account permissions yourself; account creation alone does not authenticate this CLI. If the browser does not open, repeat with `NO_OPEN_BROWSER=1` before the command and follow the CLI's displayed instructions. No API key is needed for this browser-login route.

Then check:

```sh
../2026.11.10-731fb78/cursor-agent status
```

Report only whether authentication succeeded, without copying credentials or complete account output. Stop after status; do not start a prompt, buy credits or enable top-up for this check. SDK authentication is a separate route and has not been established by CLI sign-in.

## Provenance and installation scope

The [official installation page](https://prod.cursor.com/docs/cli/installation) links `https://cursor.com/install`. Its downloaded installer was inspected without execution and selected this archive:

`https://downloads.cursor.com/lab/2026.11.10-731fb78/darwin/arm64/agent-cli-package.tar.gz`

The archive was extracted with its leading `dist-package` component removed into `.local/tools/cursor/2026.11.10-731fb78/`. Its unchanged launcher is `cursor-agent`. No global shim, shell profile modification or `HOME` override was used. The standard installer would replace user-level `agent` and `cursor-agent` shims; manual extraction avoided those changes.

Archive SHA-256: `ad92a8c07ea17778ec7d20fd8736e1334b895fa48cbe9c8b82c29a989c39b14a`. This is a **local integrity record**, not a comparison against a provider-published checksum: the inspected installer supplies no checksum/signature verification. The bundled ARM64 Node executable has a Node.js Foundation Developer ID signature (`HX7739G8FX`), and `codesign --verify --strict` passed. The separate `cursor-agent-sea` file is unsigned. These findings do not establish a Cursor signature over the whole package.

## Verification boundary

From the empty directory above, `--version`, `--help`, `login --help` and `status --help` exited zero under `sandbox-exec` with network access denied. Version output matched the archive version. Help confirms browser login and the status command; no actual login or status query was run, and credentials were not inspected. The launcher can create a Node compile cache in the normal user cache directory. The official documentation says the CLI attempts automatic updates by default; future executions need not remain on this inspected version.

No agreement acceptance, account grant, inference request, model download, API-key fallback or application/adapter change was performed. Help explicitly states that print mode retains write and shell tools; safe effective isolation remains a separate research question.
