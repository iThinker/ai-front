# Architecture decisions

These decisions are provisional until the reference app and another frontend validate them. Update this ledger with evidence rather than treating the first UI implementation as the specification.

| Decision | Choice and reason | Alternative / limit |
| --- | --- | --- |
| Product boundary | AI-front is host-independent; providers and context are ports | Game-specific behavior stays in later integrations |
| Presentation | MVVM with a pure core and a thin view; test flow without rendering | Native MVP implementations may preserve the same semantic contract |
| Reference stack | .NET 8 core/bridge plus a local browser test app; reuse available tooling and adapters | This does not mandate .NET, HTTP or a web server for production |
| Setup flow | Missing/invalid saved setup opens the provider grid; selection opens instructions; confirmation enters chat | No silent fallback or automatic inference to validate an account |
| Setup guidance | Adapter-owned inline steps and platform-aware client discovery; preserve explicit/saved choices | Links are supplemental; suggested paths and found files do not prove usable setup |
| Context | Automatic bounded capture on open and before attempts | No JSON review; the editor is test-app-only |
| Retries | Explicit user retry, fresh context, new attempt, same visible user turn | Automatic retry risks duplicate usage and stale context |
| Conversation | In-memory history and drafts; successful turns only in model history | Persistent history requires a later privacy/storage decision |
| Authentication | Approved provider client owns credentials; persist only nonsecret setup | Future native OAuth needs provider-specific qualification |
| Model choices | Provider defaults/capabilities | No fixed model identifiers in the frontend |
| Attachments | Capability-gated and hidden in the initial text-only app | No placeholder control that cannot deliver an attachment |
| Development | Deterministic fixtures, fault injection and context editing outside AI-front | Fixtures do not establish live account or platform support |
| Legacy work | Preserve plugins/mods and useful transports as evidence; rebuild hosts from spec later | No further game-specific polish during this phase |

## Open decisions

- Which provider routes permit broad distribution across unrelated host applications, with an observable user-owned funding path?
- Can official in-process clients provide the desired native experience without the current CLI dependency?
- What portable error/authentication/capability metadata can adapters reliably expose?
- Which targets need native authentication, accessibility, attachments or persistent history first?

Current implementation and test outcomes are recorded in [progress](../PROGRESS.md) and [AI-front testing](../testing/aifront.md). Provider-specific uncertainties remain in [separate provider guides](../providers/README.md); they do not belong in every frontend screen.
