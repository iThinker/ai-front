# Roblox feasibility

Reviewed 2026-11-08 against the linked official documentation. **The prioritized player-installed CLI integration is not supported by the documented published-experience runtime.** A reusable Roblox package is a possible future integration, but no qualifying player-entitlement transport or account-return flow has been established. Do not ship a simulated adapter as a working integration.

## Runtime and distribution

- Luau's sandbox removes process execution, filesystem access and native module loading; it does not provide a way for an experience to launch the player's provider CLI. [Luau sandbox](https://luau.org/sandbox/)
- Roblox documents HTTP requests from **experience servers**, not LocalScripts. HTTP must be enabled for each experience. A request from a server cannot reach a player's own localhost. Studio plugins can access localhost and separately installed software, but this is a creator-side Studio capability, not evidence of a published game client bridge. [HttpService](https://create.roblox.com/docs/reference/engine/classes/HttpService), [in-game HTTP](https://create.roblox.com/docs/cloud-services/http-service)
- Creators can distribute reusable models, scripts and UI through the Creator Store or packages. A Studio plugin installs into Studio, not into every player's game client. Store listing, asset permissions and licensing still need qualification. [Creator Store](https://create.roblox.com/docs/production/creator-store), [packages](https://create.roblox.com/docs/projects/assets/packages)

## Accounts and funding

Server HTTP can technically call third-party services, but that alone does not establish a permitted login, secure per-player credential lifecycle, provider entitlement or zero developer/vendor inference charges. Roblox's per-game secrets are managed by the game or group owner and available to server scripts; they are not a documented player OAuth credential vault. A developer-funded server key would change the product's funding model. [HTTP](https://create.roblox.com/docs/cloud-services/http-service), [secrets](https://create.roblox.com/docs/cloud-services/secrets)

Roblox's [Open Cloud OAuth](https://create.roblox.com/docs/cloud/auth/oauth2-overview) authorizes access to Roblox resources; it is not evidence of a third-party AI account login. Roblox restricts external links, and its documented social-link mechanism does not establish an in-experience provider OAuth redirect or return. This is an unresolved qualification question, not proof that all third-party account linking is prohibited. [Account safety](https://en.help.roblox.com/hc/en-us/articles/203313380-Keep-Your-Account-Safe), [social links](https://create.roblox.com/docs/production/promotion/social-media-links)

[TextGenerator](https://create.roblox.com/docs/reference/engine/classes/TextGenerator) offers Roblox-served LLM responses and conversation context, with Roblox rate limits. It does not establish use of the player's existing external AI subscription or provider choice; its funding and applicable terms need separate verification. It is a different product option, not a silent fallback.

## UI and safety

Roblox provides customizable in-game chat UI. Its generative AI rules require third-party AI text inputs and outputs to go through TextChatService. Platform-integrated chat can restrict access to message text, so an implementation that complies with both requirements remains unverified. Player-to-player chat must also use TextChatService; do not bypass filtering or permissions. [Generative AI rules](https://create.roblox.com/docs/generative-AI), [chat overview](https://create.roblox.com/docs/chat/in-experience-text-chat), [chat guidelines](https://create.roblox.com/docs/chat/guidelines)

Roblox's [generative AI rules](https://create.roblox.com/docs/generative-AI) apply to both Roblox and third-party models. They require disclosure in the Content Maturity questionnaire, a visible AI notice at the start and throughout a conversation, and outputs appropriate to the experience's content maturity, among other safeguards. Its defined extended interactions—including a main purpose of unlimited AI conversation or cross-session AI memory—require a Restricted label, inaccessible to users under 18. A contextual AI chat feature does not automatically meet that definition; evaluate the actual experience. Follow the policy's full safety and disclosure requirements, including crisis responses.

## Next decision

Keep Roblox as a research candidate. A future SDK binding could expose the existing consented, bounded JSON context and in-game controls only after a documented, policy-compliant player-funded transport and account return are verified for multiple developers. Any server-mediated direct-provider alternative needs explicit review of credential handling, transcript exposure, provider distribution permission, funding and Roblox rules; it is not the current no-relay CLI architecture. No live account, paid inference, Studio runtime or distribution test was performed.
