# In-game account access

> Dated investigation: use the [current provider dossiers](../providers/README.md), [research framework](provider-framework.md) and [owner shortlist](../testing/provider-owner-checks.md) for current decisions. Earlier game-specific scope and rankings below are historical evidence, not the active delivery plan.

Decision updated 2026-11-08: the product is a Unity plugin, not a companion application. No separately installed or launched helper is required. Existing companion code remains useful research/test infrastructure; it is not the release architecture.

## What actually blocks delivery

The executable restriction discussed earlier applies to the companion design we chose. It is not an inherent blocker to a Unity plugin. A source-only plugin can use provider-authorized HTTPS and platform SDKs without our own hosted backend or standalone program. Normal store review still applies.

The unresolved dependency is **provider permission and capability**: signing in must authorize inference against the player's entitlement, support a native/public client, and permit commercial game distribution. Identity-only sign-in or an existing consumer website session is insufficient. We do not substitute developer-billed inference, embedded shared secrets or manually supplied API keys.

Poe's documented subscription OAuth and OpenAI's eligible plan-usage flow are the strongest cloud candidates; see [comparison](subscription-access.md). OAuth may issue a credential internally. That is compatible with player sign-in; it does not require the developer to fund inference or the gamer to copy a key.

## Context flow

1. The player presses the game's chat button and selects an available provider.
2. Provider-controlled sign-in grants access to the player's plan, where supported.
3. The game supplies guidance and a bounded, read-only snapshot. The player previews and approves sharing.
4. The plugin sends that approved context with the conversation. Optional replacement snapshots are accepted only while chat is open and follow the sharing policy.
5. Closing chat stops further context updates; cancellation, clear and disconnect remain available.

The game does not need an MCP server. Model-initiated queries can be a future optional adapter capability. Source-only engine bindings now implement the in-game UI and consented snapshot flow with injectable sessions; an authorized production provider transport and authentication remain unimplemented.

## UI and privacy boundary

Two boundaries must not be confused:

- **Game-facing API isolation:** the plugin can avoid returning tokens or transcripts to game scripts and keep credentials out of serialization/logs.
- **Protection from a hostile host game:** an in-process library cannot guarantee that its host cannot inspect memory or rendered text. A Unity-rendered chat necessarily handles text in the game process.

A provider-owned embedded chat surface could offer stronger isolation, if the provider explicitly supports it. No cross-platform, subscription-backed hosted chat widget meeting all requirements was established in this research. A text SDK is not that widget. Keep this distinction explicit rather than claiming a helper is mandatory or that private fields are a security enclosure.

## Next validation

- **Cloud:** register a public-client prototype with a provider that supports player entitlements; validate desktop/native callbacks, commercial terms, live sign-in, quota and context handling. The owner performs account registration and live use. No payment or credential collection is automated.
- **Device:** prototype the on-device system model through an in-process Unity native bridge on eligible Apple devices. The availability probe passed locally; no inference or Unity integration has been validated. See [platform research](platform-assistants.md).
- **No hidden setup:** use already-ready OS model capabilities when downloads are disallowed; otherwise report unavailable. Do not silently install models, launch extra programs or switch to paid cloud inference.
