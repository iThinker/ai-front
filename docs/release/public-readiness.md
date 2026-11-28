# Public repository readiness

Reviewed 2026-11-20 against the working source based on `16a5926`.

**No security-critical secret exposure was identified in the scanned source or reachable Git history.** History retains nonsecret personal and operational details; those findings alone do not require a history rewrite. The owner accepts disclosure of their email and local paths. The source-only ZIP is an optional clean starting point. The project adopted the [MIT License](../../LICENSE) on 2026-11-27; the audit scope below is unchanged.

This supersedes the initial warning that the existing history was unsafe to publish. That warning conflated privacy cleanup with credential exposure.

## Scope and changes

Target: a portable source repository with offline defaults, preserving existing work, accounts and running sessions. Native deployment, provider entitlement and distribution contracts are unchanged. No publication, history rewrite or live provider request was performed.

- Removed personal paths, VM/session identifiers, private account/subscription/balance notes, draft details and personal agent setup from public documentation. Historical technical results retain versions, revisions and qualification limits; the archive is explicitly sanitized.
- Removed machine-specific SDK/editor defaults and repository-local provider-client hints. Tools use PATH or explicit overrides, with clear missing-tool errors. Saved client paths still take precedence.
- Removed the personal review-preview task and added ignore rules for local agent/editor configuration, credentials, signing material and transfer/package archives. Existing private data remains local.
- Retained public provider client identifiers, synthetic test accounts and required third-party attribution. These are not personal credentials.

## Evidence

| Check | Result |
| --- | --- |
| Source inventory | 459 tracked/nonignored files; no symlinks; only binary is the Gradle wrapper JAR |
| Privacy review | Current files and all 1,247 reachable historical blobs checked for personal paths, private session/VM references, email addresses, private IPs and credential patterns; commit identity literals absent from current source |
| Git metadata | All 202 locally reachable commits checked; author/committer email and older personal/operational document details remain in history |
| Secret scanner | Gitleaks 8.30.1 default rules, full redaction, no repository allow comments: no findings in the source snapshot or Git patch scan (178 commits reported by the scanner); separate blob/metadata audit covers the full 202-commit inventory |
| Binary inspection | Gradle wrapper's 35 ZIP entries inspected; expected Gradle/META-INF namespaces and no privacy-pattern findings |
| Portability | 33 synthetic tooling checks passed, including PATH/override precedence, paths with spaces, missing tools and argument preservation |
| Reference app | Build passed with zero warnings/errors; existing Core/CLI setup offline checks passed |
| Source hygiene | 120 Markdown files have no missing local link targets; whitespace, 14 private-file ignore probes and three shared-file exceptions passed |
| Publication archive | Exact source contents compared with every ZIP member; regular files only, fixed timestamps, preserved executable modes, no extra fields/comments or Git metadata |

Gitleaks was downloaded from its [official release](https://github.com/gitleaks/gitleaks/releases/tag/v8.30.1); both the release checksum and GitHub asset digest matched before execution. Scans ran locally. Raw audit reports, private originals and synthetic check scripts are retained under ignored `.local/public-release-audit/` and must not be published.

The sandboxed Core run failed a home-path assertion; the identical built test passed after filesystem restrictions were removed, without a code change. Sandboxed compilation also stalled; unrestricted builds passed. No browser/native-engine suite or live account qualification was repeated for this cleanup.

## Historical findings and risk

The history findings are author email, local filesystem paths, a VM UUID, a local
session URI, provider account/setup status, and short draft/workflow notes. The
recorded draft question was generic. No password, API key, OAuth token, private
key or credential-store payload was identified. Credential-shaped URLs in tests
use synthetic `example.com` values.

These details disclose aspects of the development environment and workflow. No
finding demonstrated an ability to authenticate, spend account funds or remotely
access the machine. Local VM/session identifiers were not identified as bearer
credentials. Removing these nonsecret details from old commits is an optional
privacy choice, not a security remediation required by this audit.

## Publication boundary

The local deliverable is `.local/public-release/aifront-public-source.zip`, with `SHA256SUMS` and a per-file manifest beside it. It contains the reviewed 2026-11-20 source snapshot and excludes `.git`, ignored configuration, credentials, backups, logs and generated builds. Later completion fixes are recorded in [progress](../PROGRESS.md); regenerate and verify the archive before publication. It is a source snapshot, not an engine binary release. Historical commit identifiers in documents are provenance references and may not exist in new public history.

1. Review the exact release candidate and include the [MIT License](../../LICENSE) for original project code and documentation. Preserve third-party licenses and notices separately.
2. Existing Git history can be retained if its described nonsecret disclosures are acceptable. The local audit found no credential-related reason to replace it. Alternatively, use the ZIP to start fresh; rewriting history or changing author email is optional.
3. Check the destination's issues, pull requests, releases/assets, Actions logs/artifacts, wiki and other hosted metadata before changing its visibility. Those remote surfaces and unreachable local Git objects were not audited. No publication or history rewrite has been performed.

Pattern scanners cannot guarantee the absence of every secret or identifying detail. Conclusions are limited to the inspected source and locally reachable history. Regenerate the snapshot after changes; do not upload the working directory or raw local evidence. Generated Unity/Godot/mod packages require their own content, archive-metadata, license and provider-distribution review under the [release guidance](publishing.md).
