# Claude / Anthropic

Reviewed: 2026-11-10. **Verdict: Blocked for third-party Claude.ai OAuth; official binary is separately conditional.** Technical evidence: **docs only; see linked route evidence**. Follow the [research framework](../research/provider-framework.md).

## Routes and verdict

| Dimension | Finding |
| --- | --- |
| Entitlement and payer | Claude subscription is separate from Console API billing/promotional credits. Third-party credential routing is prohibited; user-owned unmodified Claude Code hosting has a distinct allowance. |
| Deployment/workload | Direct Claude.ai OAuth: blocked across personal-local/OSS/private-free/paid/remote/downstream applications under cited policy. This is not a blanket binary-hosting ban. API credentials are a different payer route; Desktop MCP is external chat, not embedded UI. |
| Primary permission source | [Authentication and hosting policy](https://code.claude.com/docs/en/legal-and-compliance); reviewed today, not a legal approval. |

## Integration and constraints

See [Claude Code](claude-code.md) for the official-client route. Messages API details below are alternative research; no runtime/account testing. API/tool/privacy capabilities do not grant consumer entitlement. For any new adapter use the [onboarding gate](../spec/provider-onboarding.md) and [shared normalization/plain fallback](../spec/content.md); runtime availability does not establish permission.

## Evidence and next check

- **Next check:** Clarify permitted noncoding workload and billing controls for unmodified binary hosting, rather than implement third-party OAuth.
- **Reopen trigger:** New authorized consumer app flow or applicable agreement.
- **Owner action:** None; owner has no paid Claude entitlement. Do not buy a plan to resolve policy.

## Retained route details and evidence

Checked 2026-11-08.

- **Consumer integration:** Anthropic explicitly prohibits third-party developers from offering Claude.ai login in their own applications, routing requests through Free, Pro, Max, or Ultra plan credentials on users’ behalf, or collecting, storing, or intermediating Claude.ai credentials or session tokens. [Authentication policy](https://code.claude.com/docs/en/legal-and-compliance). Do not treat Claude API workload OAuth as consumer login. Claude plans and Console API usage are separate; eligible plans can provide separately claimed promotional API credits. [Billing distinction](https://support.claude.com/en/articles/9876003-why-is-claude-api-usage-billed-separately-from-my-paid-claude-plan), [subscriber credits](https://platform.claude.com/docs/en/about-claude/api-credits-for-subscribers).
- **Claude Desktop context:** An optional, separately configured local MCP server lets Claude Desktop read a player-approved game guidance and snapshot while the player chats in Claude Desktop. It does not integrate Claude chat into the game or access Claude login credentials. Each request must be paired in the companion using a matching code and a reviewed snapshot; approval expires and is invalidated by context changes and other revocation events. The SDK-based connector requires Python 3.11+ and a separate optional installation; the existing companion bundle does not yet include it. Local extension support and manual setup are documented by [Anthropic](https://support.claude.com/en/articles/10949351-getting-started-with-local-mcp-servers-on-claude-desktop) and the [MCP SDK](https://py.sdk.modelcontextprotocol.io/get-started/real-host/). Claude Desktop receives the approved data under Anthropic's terms. Commercial distribution approval is not established.
- **API alternative:** Claude Console API key, or supported workload credentials, calls `POST https://api.anthropic.com/v1/messages`. Official SDKs and API details are in the [API overview](https://platform.claude.com/docs/en/api/overview). Select an available model explicitly; validate current account availability rather than hardcoding a permanent default.
- **Discovery and required settings:** `GET https://api.anthropic.com/v1/models` lists models; model metadata includes a nullable `max_tokens` ceiling, not a recommended runtime budget. `POST /v1/messages` requires `model`, `messages`, and `max_tokens`. A future API integration must obtain an explicit output budget from the gamer and validate it against the returned ceiling when available; do not silently use the maximum as a default. If no ceiling is returned, do not invent one; rely on validated user input and provider rejection. Thinking can consume the same budget, and some models reject non-default sampling settings. [Models](https://platform.claude.com/docs/en/api/http/models), [message parameters](https://platform.claude.com/docs/en/api/messages/create), [model-specific sampling](https://platform.claude.com/docs/en/docs/about-claude/models/whats-new-sonnet-5).
- **Capabilities:** Messages supports SSE streaming and tool-use deltas. Supply conversation history; beta message threads offer limited server-side state. A local stream stop does not establish server-side cancellation or billing behavior. [Streaming](https://platform.claude.com/docs/en/build-with-claude/streaming), [messages](https://platform.claude.com/docs/en/build-with-claude/working-with-messages).
- **Credentials/platforms:** Never distribute a shared secret in a game. Anthropic documents App Attest for genuine registered iOS/macOS installations and workload identity for supported cloud environments; neither is a general Unity consumer-login solution. [Authentication](https://platform.claude.com/docs/en/manage-claude/authentication).
- **Fallback:** Open [Claude](https://claude.ai/) separately. Distribution permission and target-platform support require review.

## Legacy Claude Desktop experiment (not current product flow)

Historical pairing/review gates below belong only to the legacy companion experiment and must not be reintroduced into AI-front. Use a test account and review provider eligibility before making a real chat request. The steps below change your own Claude Desktop configuration; automation has not changed it.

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
