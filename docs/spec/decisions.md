# Architecture decisions

These decisions are provisional until the reference app and another frontend validate them. Update this ledger with evidence rather than treating the first UI implementation as the specification.

| Decision | Choice and reason | Alternative / limit |
| --- | --- | --- |
| Product boundary | AI-front is host-independent; providers and context are ports | Game-specific behavior stays in later integrations |
| Presentation | MVVM with a pure core and a thin view; test flow without rendering | Native MVP implementations may preserve the same semantic contract |
| Response contract | Shared normalized text, declared format and mandatory plain fallback for every provider | Protocol extraction remains adapter-owned; renderer widgets do not parse provider JSON |
| Structured answers | Exact known conversational wrappers can be unwrapped; explicit JSON/plain policy preserves data | No recursive first-string extraction; prompt heuristics cannot guarantee intent |
| Rich output | Maintained parser, shared configuration, safe renderer and plain fallback | Raw HTML and automatic external images are not supported |
| Platform resolution | Execution OS/architecture/shell resolved internally or supplied by the host | Browser user-agent, WSL and x64 emulation are not interchangeable platform evidence |
| Reference stack | .NET 8 core/bridge plus a local browser test app; reuse available tooling and adapters | This does not mandate .NET, HTTP or a web server for production |
| Native engine frontends | Unity embeds .NET Standard 2.1 Core/provider libraries; standard Godot uses GDScript ports and common conformance fixtures. macOS Godot uses an in-process Keychain bridge; Unity IL2CPP's optional CLI route uses an in-process process library | No embedded test app or required AI-front worker/runtime. Native authentication/storage and optional official CLIs need per-platform qualification |
| Native ChatGPT route | Prefer direct app-specific OAuth/Responses for new eligible desktop setups. Reuse our managed implementation in Unity; port protocol/contracts to GDScript in Godot. Preserve existing CLI connections | CLI-first reused earlier qualification but left the direct reference adapter behind. Node/Electron adds an unnecessary runtime; the DevKit's noncommercial source license is separate from service access. No code is copied from it |
| Setup flow | Missing/invalid saved setup opens the provider grid; selection opens instructions; confirmation enters chat | No silent fallback or automatic inference to validate an account |
| Setup guidance | Adapter-owned inline steps and platform-aware client discovery; preserve explicit/saved choices | Links are supplemental; suggested paths and found files do not prove usable setup |
| Context | Automatic bounded capture on open and before attempts | No JSON review; the editor is test-app-only |
| Retries | Explicit user retry, fresh context, new attempt, same visible user turn | Automatic retry risks duplicate usage and stale context |
| Conversation | In-memory history and drafts; successful turns only in model history | Persistent history requires a later privacy/storage decision |
| Authentication | Approved installed client or direct account adapter owns protected credentials; frontend setup contains only nonsecret references | Each browser callback, credential store and host deployment requires qualification; sign-in identity alone does not enable inference |
| Access routes | Evaluate protocol, account allowance and permitted deployment independently; prioritize official app-specific authorization/SDK surfaces | An open-source gateway may still use paid APIs or unsupported credential/endpoints; working code is not a permission grant |
| Model choices | Prefer a documented provider/account default; otherwise consider a provider-managed bot/agent connected once, then explicit model selection. Catalogs over five choices require typing search; optional API details aid selection | Website defaults do not imply API defaults. Poe requires a bot name; its public prompt-bot alternative is documented, not implemented. No fixed model identifiers in the frontend |
| Attachments | Capability-gated and hidden in the initial text-only app | No placeholder control that cannot deliver an attachment |
| Development | Deterministic fixtures, mode/renderer selection and context editing in a separate pane | Development controls must not become part of AI-front or qualify live/platform support |
| Legacy work | Preserve plugins/mods and useful transports as evidence; rebuild hosts from spec later | No further game-specific polish during this phase |

## Open decisions

- Which provider routes permit broad distribution across unrelated host applications, with an observable user-owned funding path?
- Can official in-process clients provide the desired native experience without the current CLI dependency?
- What portable error/authentication/capability metadata can adapters reliably expose?
- Which targets need native authentication, accessibility, attachments or persistent history first?

Current implementation and test outcomes are recorded in [progress](../PROGRESS.md) and [AI-front testing](../testing/aifront.md). Provider-specific uncertainties remain in [separate provider guides](../providers/README.md); they do not belong in every frontend screen.
