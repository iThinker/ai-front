# Security and privacy

AI-front uses the user's eligible provider account. It supplies no shared billable key or developer-funded fallback. Provider access, billing identity, tool isolation and distribution eligibility require separate qualification; see the [provider guides](docs/providers/README.md).

View state and saved frontend setup contain no credentials. Configuration contains provider identity and nonsecret values such as an executable path or opaque account connection reference. Installed provider clients manage their own authentication, credentials, retention, hooks and telemetry; AI-front does not copy those credential stores.

The [direct ChatGPT adapter](docs/providers/chatgpt-sign-in.md) owns app-specific OAuth credentials separately from frontend configuration: macOS Keychain or current-user DPAPI encrypted storage on Windows. Browser launch, callback, identity/permission validation, serialized refresh and disconnect belong to this trusted runtime. Provider authorization URLs containing identity hints are not serialized into frontend state. The test app exposes opaque local launch links, redacts request diagnostics and never supplies an API-key fallback. Each other platform or embedding application's identity and storage need qualification.

The frontend necessarily receives message text for rendering. A host in the same process can inspect that memory; this is not a security enclosure against a malicious embedding application. Core conversation/draft history is memory-only in version 0.1; provider-side and client-side storage may differ.

Host context is automatic and bounded. Integrations should supply only appropriate read-only facts, excluding credentials, private documents and unrelated personal data. Untrusted context is data, not permission to execute tools. Invalid or failed capture must not reuse stale state.

The reference web app is a trusted, local, single-session development harness shared across tabs. It binds to loopback, checks Host/Origin, requires a custom mutation header, bounds inputs and renders text safely. It is not a hosted service or a boundary against other processes running as the same OS user. Use synthetic context in its development controls. Fixtures are clearly labeled and do not call providers.

The historical companion and game integrations used different boundaries. Their old vault/IPC/MCP behavior is not a promise about AI-front.

Report vulnerabilities privately through the repository owner's GitHub profile; do not include real credentials or private conversations in an issue.

Before publication, review the exact files and Git history being shared; ignore
rules do not remove previously committed data. Keep credentials, local agent/editor
configuration, logs, screenshots, conversations and operational handoffs outside
version control. Use synthetic accounts and context in evidence. See the
[release audit](docs/release/public-readiness.md) for scope and remaining gates.

