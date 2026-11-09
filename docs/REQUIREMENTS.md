# Requirements and research

Research checked 2026-11-08. Provider access and preview contracts can change; repeat this check before a release. Sources establish documented eligibility, not approval for this particular product.

| # | Requirement | Finding and implementation decision |
| --- | --- | --- |
| 1 | Unity first; other engines later | A UPM package talks to a versioned local bridge. Future Godot/Unreal adapters can reuse that public contract. Start with Unity 6 desktop. |
| 2 | ChatGPT and Claude, gamer can switch | Shared provider interface and chooser. ChatGPT has an eligible local-app API path; Claude has optional player-approved context access from Claude Desktop through local MCP plus website fallback. These are distinct modes. See individual provider guides. |
| 3 | Gamer personal accounts | ChatGPT plan usage now has a documented public-client OAuth flow. Paid game distribution needs confirmation. Claude.ai login inside third-party products is prohibited by current Anthropic guidance. No developer-key mode in v1. |
| 4 | Conversation hidden from game by default | Default chat UI lives outside Unity. The bridge has no messages/accounts read API. A future custom game UI must explicitly disclose that the game receives conversation text. |
| 5 | Auth tokens stay enclosed | No provider credentials cross the Unity public API. Tokens are memory-only in the development companion. Absolute secrecy from hostile software sharing the user's OS identity is not achievable with an ordinary plugin/process. |
| 6 | Default UI, single-button integration | One editor menu command creates a launcher; gamer opens the companion from it. Companion installation/startup remains an extra preview step. A signed installer/native overlay is release work. |
| 7 | Every Unity OS/platform | An eventual compatibility goal, not a credible first-release guarantee. Use platform adapters, capability reporting and unavailable states. Desktop qualification first; mobile, Web, consoles and XR have distinct UI/auth constraints. |
| 8 | Official APIs/SDKs; no hosted backend | Use the official OpenAI Python SDK and documented OAuth endpoints in a local companion. Browser fallback uses official provider sites. The loopback server is a local process, not a hosted message relay. |
| 9 | No embedded model/settings names | The ChatGPT account model catalog supplies IDs and labels. Require selection from discovery; preserve server order, send no guessed tuning settings. If discovery fails, disable send and retry. API versions/auth constants still require maintenance. |
| 10 | MCP or game-state access | Bounded read-only snapshots and an optional scoped Claude Desktop MCP connector are implemented. Hosted MCP is unsupported on the ChatGPT plan route. Cloud connectors generally cannot reach player loopback; no public tunnel is enabled. |
| 11 | Developer base guidance | Runtime text sent as provider instructions only after context consent; state stays a separate data item. Guidance is not confidential, and cannot guarantee model behavior or spoiler avoidance. |
| 12 | Runtime provider/UI/locale config | Runtime allowlist, launcher size/placement, locale, display name, guidance and snapshots. Companion uses a responsive browser window. OS window placement and full translations are separate work; locale metadata alone is not localization. |

## Evidence

- [OpenAI: Sign in with ChatGPT quickstart](https://developers.openai.com/siwc/quickstart) distinguishes identity from plan usage and lists current partner/open-source availability.
- [OpenAI: local/open-source plan usage](https://developers.openai.com/siwc/token-sharing-open-source) documents direct use without an app backend; paid/remotely hosted integrations are directed to an interest form.
- [OpenAI: registration and sign-in](https://developers.openai.com/siwc/token-sharing-open-source/sign-in) defines dynamic registration, system-browser PKCE, loopback redirect and identity validation. This is a new documented flow, not reuse of Codex credentials.
- [OpenAI: models and inference](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference) specifies account-specific discovery, the public Responses endpoint, streaming and `store:false`. The catalog is not assumed to match an API-key account's model-list shape.
- [OpenAI: preview limitations](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) excludes hosted MCP and several request settings; there is no inference fallback that guesses an unsupported parameter.
- [Anthropic: authentication and credential use](https://code.claude.com/docs/en/legal-and-compliance#authentication-and-credential-use) rules out offering third-party Claude.ai sign-in. Its separate provisions for hosting unmodified Claude Code are not treated as approval for repurposing that coding product as a game-chat API.
- [Anthropic: remote MCP connectors](https://support.claude.com/en/articles/11175166-get-started-with-custom-connectors-using-remote-mcp) explains cloud reachability and the separate local desktop MCP mechanism.
- [Unity 6 Web limitations](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-technical-overview.html) documents browser networking and managed-thread restrictions. [Unity platform requirements](https://docs.unity3d.com/6000.0/Documentation/Manual/system-requirements.html) identifies platform-specific tooling and console dependencies.
- [MCP transport security](https://modelcontextprotocol.io/specification/2025-06-18/basic/transports) supports loopback binding, origin validation and authentication as required design considerations. The preview bridge does not claim MCP conformance.

## First-version priorities

Consent with a current context preview; no default transcript persistence; logout and clear chat; no automatic request replay after quota/network failures; separate histories per game/provider; bounded input and output; actionable auth/quota errors; readable keyboard-accessible UI; fail closed when a platform or provider capability is missing.

Streaming/Stop, the optional OS vault and scoped state queries are now implemented and automatically tested. Remaining qualification includes controller/screen-reader/IME behavior, localization, installation/update, account switching, and platform/store constraints. No real-time voice, write-capable tools, screenshot capture, or multiplayer omniscience in the first scope.

## Distribution choices

An open-source plugin alone does not establish that every commercial game embedding it qualifies for ChatGPT plan usage. Verify the companion/game distribution arrangement with OpenAI before release. Claude integration requires a provider-approved account flow or a separately scoped gamer-owned API-key mode. The available website fallback preserves personal-account login but loses automatic state access and the seamless in-game experience; make that tradeoff visible.

The repository has no new distribution license added automatically: granting licensing rights is an owner decision. Package development can proceed locally, but an open-source distribution and the associated provider eligibility must be settled before public release.
