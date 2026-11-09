# Claude / Anthropic

Checked 2026-11-08.

- **Consumer integration:** Anthropic explicitly prohibits third-party developers from offering Claude.ai login in their own applications, routing requests through Free, Pro, Max, or Ultra plan credentials on users’ behalf, or collecting, storing, or intermediating Claude.ai credentials or session tokens. [Authentication policy](https://code.claude.com/docs/en/legal-and-compliance). Do not treat Claude API workload OAuth as consumer login. Claude plans and Console API usage are separate; eligible plans can provide separately claimed promotional API credits. [Billing distinction](https://support.claude.com/en/articles/9876003-why-is-claude-api-usage-billed-separately-from-my-paid-claude-plan), [subscriber credits](https://platform.claude.com/docs/en/about-claude/api-credits-for-subscribers).
- **Claude Desktop context:** An optional, separately configured local MCP server lets Claude Desktop read a player-approved game guidance and snapshot while the player chats in Claude Desktop. It does not integrate Claude chat into the game or access Claude login credentials. Each request must be paired in the companion using a matching code and a reviewed snapshot; approval expires and is invalidated by context changes and other revocation events. The SDK-based connector requires Python 3.11+ and a separate optional installation; the existing companion bundle does not yet include it. Local extension support and manual setup are documented by [Anthropic](https://support.claude.com/en/articles/10949351-getting-started-with-local-mcp-servers-on-claude-desktop) and the [MCP SDK](https://py.sdk.modelcontextprotocol.io/get-started/real-host/). Claude Desktop receives the approved data under Anthropic's terms. Commercial distribution approval is not established.
- **API alternative:** Claude Console API key, or supported workload credentials, calls `POST https://api.anthropic.com/v1/messages`. Official SDKs and API details are in the [API overview](https://platform.claude.com/docs/en/api/overview). Select an available model explicitly; validate current account availability rather than hardcoding a permanent default.
- **Discovery and required settings:** `GET https://api.anthropic.com/v1/models` lists models; model metadata includes a nullable `max_tokens` ceiling, not a recommended runtime budget. `POST /v1/messages` requires `model`, `messages`, and `max_tokens`. A future API integration must obtain an explicit output budget from the gamer and validate it against the returned ceiling when available; do not silently use the maximum as a default. If no ceiling is returned, do not invent one; rely on validated user input and provider rejection. Thinking can consume the same budget, and some models reject non-default sampling settings. [Models](https://platform.claude.com/docs/en/api/http/models), [message parameters](https://platform.claude.com/docs/en/api/messages/create), [model-specific sampling](https://platform.claude.com/docs/en/docs/about-claude/models/whats-new-sonnet-5).
- **Capabilities:** Messages supports SSE streaming and tool-use deltas. Supply conversation history; beta message threads offer limited server-side state. A local stream stop does not establish server-side cancellation or billing behavior. [Streaming](https://platform.claude.com/docs/en/build-with-claude/streaming), [messages](https://platform.claude.com/docs/en/build-with-claude/working-with-messages).
- **Credentials/platforms:** Never distribute a shared secret in a game. Anthropic documents App Attest for genuine registered iOS/macOS installations and workload identity for supported cloud environments; neither is a general Unity consumer-login solution. [Authentication](https://platform.claude.com/docs/en/manage-claude/authentication).
- **Fallback:** Open [Claude](https://claude.ai/) separately. Distribution permission and target-platform support require review.

## Manual Claude Desktop test

Use a test account and review provider eligibility before making a real chat request. The steps below change your own Claude Desktop configuration; automation has not changed it.

1. Install the optional connector in a separate Python 3.11+ environment:

   ```sh
   python3.13 -m venv .local/claude-desktop
   .local/claude-desktop/bin/python -m pip install -e './companion[claude-desktop]'
   ```

2. Follow Anthropic's [local MCP setup](https://support.claude.com/en/articles/10949351-getting-started-with-local-mcp-servers-on-claude-desktop) and add a server using the absolute path to that environment's `game-chat-claude-context` executable. On Windows use its `Scripts` directory. No token, API key or password belongs in the configuration:

   ```json
   {"mcpServers":{"game-chat":{"command":"/absolute/path/to/.local/claude-desktop/bin/game-chat-claude-context"}}}
   ```

3. Start the companion, run the Unity demo, open its companion window and select Claude. Restart Claude Desktop after adding the server.
4. In Claude Desktop, explicitly request `current_game_context`. Match the eight-digit code shown there with the pending request in the companion. Review the guidance/state, then approve that matching request. Call the tool again to read the approved snapshot.
5. Confirm a changed snapshot, clear, logout, closed game session or expiry blocks further reads until a new pairing is approved. Confirm the game cannot read your Claude conversation or login through this connector.

Approval lasts two minutes. This tests context access in Claude Desktop; it does not establish an embedded Claude chat UI, unrestricted ongoing state access, or Asset Store distribution permission.
