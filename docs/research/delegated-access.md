# Delegated access for a reusable game SDK

Historical game-SDK research, retained for context. Use the current [provider catalog](../providers/README.md) and [research framework](provider-framework.md) for route verdicts and evaluation; approved-JSON language below is not the current AI-front flow.

Checked 2026-11-08. The SDK may let each player authorize a provider to spend that player's entitlement without a developer-funded inference key. Provider authorization, billing, commercial distribution and embedding across independent games are separate requirements; none follows from login alone.

| Candidate | Documented entitlement and access | Fit and unresolved issues |
| --- | --- | --- |
| [Poe](../providers/poe.md) | Public PKCE obtains a user-owned API key; API usage consumes the user's Poe points. | Strongest documented candidate; confirm commercial terms, registration across many games and native platforms. App-owned UI; Poe is an aggregator, not another provider's subscription. |
| [Hugging Face](../providers/huggingface.md) | Public OAuth and inference scope; PRO includes $2/month general compute credit, with possible paid overage. | Conditional, limited credit; router and token combination, commercial multi-game use and user billing need confirmation. Hugging Face aggregates third-party inference. |
| [Puter](../providers/puter.md) | Player's Puter allowance and funded usage through its JavaScript SDK. | Separate service and wallet; native Unity, origins and terms unverified. |
| [ChatGPT and others](subscription-access.md) | Individual provider terms and access differ. | Direct provider access is preferred when it satisfies the requirements; a consumer login or subscription alone does not establish delegated inference. |

## What gets registered

A **client ID** identifies an app registration and can be public; it is not an inference credential. A **client secret** authenticates a confidential app and cannot be protected inside a distributed game. A **user access token or issued key** authorizes actions on that person's account and must be protected and revocable. The **billing account or subscription** supplies any available entitlement or incurs charges, according to the provider's rules. PKCE protects a public client's authorization exchange; it does not turn a public client ID into a secret or by itself grant paid usage. Identity-only scopes establish identity, not permission to infer or a subscription entitlement.

A reusable library is not necessarily a single provider-registered application. One SDK-wide public ID could simplify setup, but may present the SDK publisher on consent screens, centralize quotas and revocation, and require registered redirect URIs for all games. Individual game IDs can identify each publisher and isolate registrations, but impose setup and possibly approval on each developer. Provider policy may mandate either arrangement or reject SDK reuse. Native platforms, custom schemes, app associations, web origins and redirects may each require separate configuration. Obtain the provider's written answer rather than assuming a shared ID is allowed. [Hugging Face OAuth](https://huggingface.co/docs/hub/oauth) specifically requires registered redirects, with a loopback-port exception; its device flow avoids redirects.

## Comparable non-AI services

- [Google OAuth for desktop](https://developers.google.com/identity/protocols/oauth2/native-app) treats installed applications as public clients and uses scopes for access; [Google policy](https://developers.google.com/identity/protocols/oauth2/policies) requires platform-appropriate OAuth clients. Sign-in and access to a particular API are distinct.
- **Meta Facebook Login / Graph API:** Meta’s [Android SDK](https://github.com/meta/facebook-android-sdk) supports Login and Graph API; its [access-token manager](https://github.com/meta/facebook-android-sdk/blob/main/facebook-core/src/main/java/com/facebook/AccessTokenManager.kt) queries granted permissions using a user token. An app ID identifies the registration; an app secret must not be treated as secret in a distributed game. Exact review, platform and permission rules require current Meta documentation; the developer docs returned rate limits during this check. This analogy does not establish access to consumer Meta AI.
- [GitHub Apps device authorization](https://docs.github.com/en/apps/creating-github-apps/authenticating-with-a-github-app/generating-a-user-access-token-for-a-github-app) issues a user access token following consent using a client ID and device code. It is an example of delegated user access, not evidence of AI subscription access.
- [Spotify PKCE](https://developer.spotify.com/documentation/web-api/concepts/authorization) works without a client secret for public clients, and its [Web Playback SDK](https://developer.spotify.com/documentation/web-playback-sdk/tutorials/getting-started) requires the user's Premium account. Spotify also restricts commercial streaming integrations; this demonstrates that technical authorization and distribution rights are separate, not permission to embed Spotify in a commercial game.

## Provider question

> We publish a commercial reusable multi-engine SDK that independent developers embed in games from many independent publishers. Can one SDK-publisher public, non-billable OAuth client ID be used by all these games, or must each game/publisher register its own client? Which publisher appears on consent; what redirect URI, device-code, platform, origin, verification, quota and revocation rules apply? Can each consenting player authorize direct in-game inference using their existing personal subscription/credits, without a shared billable secret, vendor or developer inference liability, or our relay? With explicit player consent, can the game automatically supply read-only structured JSON context while chat is open? Are any purchases or overage charges possible, can spending be capped, and do your commercial and redistribution terms permit this SDK and all downstream games? Is there a supported provider-hosted embeddable chat UI?

Do not enable paid services or perform live authorization or inference without owner action.

## Other direct-provider checks

No public delegated consumer-subscription route for arbitrary games was established in these checks. Ask the provider; absence from these documents is not proof that no partnership is possible. Do not reuse credentials issued for a provider's own CLI or coding product.

| Provider | Current official evidence | Assessment |
| --- | --- | --- |
| Qwen / Alibaba Cloud | [Model Studio's personal Token Plan](https://www.alibabacloud.com/help/en/model-studio/token-plan-personal-overview.md) is for interactive coding and agent tools and restricts out-of-scope use; its [setup](https://www.alibabacloud.com/help/en/model-studio/token-plan-personal-quick-start) requires a plan key. | No documented game entitlement or delegated login found. Ordinary API and plan billing are distinct; ask about a suitable game integration. |
| Kimi / Moonshot | [Kimi's help](https://www.kimi.com/en/help/kimi-api/api-troubleshooting) separates consumer membership from general API billing. [Kimi Code](https://www.kimi.com/en/help/kimi-code/membership-guide) includes subscription-backed access for programming tools via manual key and directs product integrations to the separate API. | The documented programming route is not a game-chat entitlement. Third-party delegated access is unverified. |
| Z.ai | [ZCode](https://zcode.z.ai/en/docs/configuration) supports account authorization for its own coding app; its Coding Plan is limited to coding scenarios, while general API usage uses separate prepaid resources. | Its own app's account flow does not establish third-party delegated game access. |
| MiniMax | [Paid terms](https://platform.minimax.io/protocol/paid-agreement) describe a subscription key for designated workflows and separate pay-as-you-go API keys. | Game use, delegated login and SDK redistribution remain unverified; a manually configured subscription key does not meet the intended login flow. |

Current provider-specific questions and reopen triggers are recorded in the [provider catalog](../providers/README.md). Outreach remains deferred.
