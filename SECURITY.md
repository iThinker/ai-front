# Security and privacy

The security boundary keeps provider credentials and conversation content outside the Unity-facing API. Release qualification and known limits are recorded in [the test matrix](docs/testing/README.md) and [release plan](docs/release/asset-store.md).

The default design places provider credentials and conversation UI in a separate local companion and browser. The Unity-facing API can supply game context and request opening a window; it has no transcript, account, or provider-token read API. A game-write capability cannot authenticate to chat UI routes.

OAuth tokens and conversations are memory-only by default. Optional remembered sign-in stores account-bound credentials only through an allowlisted OS vault: macOS Keychain, Windows Credential Manager or Linux Secret Service. There is no plaintext fallback. Restart clears conversations; remembered credentials can restore a session. Logout clears memory, attempts vault deletion and provider revocation, and reports failures. Provider account settings remain the authoritative place to revoke access. Stable host/client registration metadata can remain on disk. Browser history, operating-system memory/swap/crash capture and provider-side retention are outside this storage boundary.

The default player flow automatically attaches game-selected context. Games should expose only player-visible, read-only facts, not hidden multiplayer state, anti-cheat information, personal data, credentials, or full saves. Developer guidance reaches the provider and cannot be treated as a secret. Untrusted state is not permission to execute tools. No SDK telemetry, remote project backend or automatic clipboard capture is included. Provider clients can have their own persistence, hooks and telemetry; their adapter documentation records those limits.

The optional Claude Desktop MCP connector exposes one argument-free read-only context tool. It requires a separate code-matched approval of a specific snapshot. Grants live only in memory, expire after two minutes, and are revoked by context/session changes, clear and logout. Claude Desktop owns its conversation and login; those credentials never enter the connector. A grant is not authorization to run other MCP tools.

The local HTTP service accepts loopback traffic only, rejects foreign hosts/origins, bounds input and session storage, and separates game and browser capabilities. This reduces accidental disclosure and browser-origin attacks. It does **not** protect against a malicious game running as the same OS user, debugging, modified plugin/companion code, hostile browser extensions, or a compromised machine. A Python process plus browser is not an OS sandbox. Shipping a stronger enclosure needs signed platform components, OS credential storage and a reviewed IPC/UI trust boundary. Even those cannot protect against a fully compromised OS.

Report a vulnerability privately through the repository owner's GitHub profile; never include real credentials or private conversations in an issue. No dedicated security-reporting service is configured yet.

