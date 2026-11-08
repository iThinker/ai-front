# Security and privacy

This is a development preview, not a security-certified enclosure. Do not distribute it as a production credential vault.

The default design places provider credentials and conversation UI in a separate local companion and browser. The Unity-facing API can supply game context and request opening a window; it has no transcript, account, or provider-token read API. A game-write capability cannot authenticate to chat UI routes.

The preview uses in-memory OAuth tokens and conversations. Restarting the companion clears them. Logout drops local tokens and attempts provider revocation; provider account settings remain the authoritative place to revoke access. A stable host identifier and registration metadata may remain on disk to permit later sign-in. Browser history, operating-system memory/swap/crash capture, and provider-side retention are outside this memory-only promise.

Game state is opt-in. Review the context preview before sharing. Games should expose only player-visible, read-only facts, not hidden multiplayer state, anti-cheat information, personal data, credentials, or full saves. Developer guidance is visible to the player and provider; it cannot be treated as a secret. Untrusted state is not a tool-execution permission. No telemetry, remote project backend, automatic clipboard capture, or arbitrary file/shell/MCP execution is included.

The local HTTP service accepts loopback traffic only, rejects foreign hosts/origins, bounds input and session storage, and separates game and browser capabilities. This reduces accidental disclosure and browser-origin attacks. It does **not** protect against a malicious game running as the same OS user, debugging, modified plugin/companion code, hostile browser extensions, or a compromised machine. A Python process plus browser is not an OS sandbox. Shipping a stronger enclosure needs signed platform components, OS credential storage and a reviewed IPC/UI trust boundary. Even those cannot protect against a fully compromised OS.

Report a vulnerability privately through the repository owner's GitHub profile; never include real credentials or private conversations in an issue. No dedicated security-reporting service is configured yet.

