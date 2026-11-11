# Response content and rendering

Every provider and frontend follows this contract. Its purpose is to deliver the assistant's answer without exposing transport JSON, losing meaningful content or requiring a particular rendering toolkit.

```mermaid
flowchart LR
    W[Provider wire events] --> A[Adapter: assistant channel only]
    A --> N[Shared bounded normalization]
    N --> M[Text + format + plain-text fallback]
    M --> R[Safe supported formatting]
    M --> T[Text-only frontend]
```

## Normalized message

| Field | Meaning |
| --- | --- |
| Text | Canonical assistant content after recognized envelope removal; never generated HTML |
| Format | `markdown` or `plain_text` in the reference message contract |
| PlainText | Readable fallback, available even when the renderer cannot render formatting |

Formatting is a presentation capability. A text-only renderer displays PlainText directly. A Markdown renderer interprets only the declared supported format and falls back to PlainText when unavailable. Rendered HTML is an optional renderer-local projection, not the portable provider contract or conversation history.

The host's response preference and adapter's declared content format can explicitly preserve `json` or `plain_text`. In the reference API, the send preference defaults to `markdown`; `json` is a preservation policy and produces a plain-text message containing that JSON. Retry preserves the original preference. Prefer an explicit policy when the application needs structured output; guessing the user's intent from words is not a reliable contract.

## JSON is not one format problem

| Input | Required handling |
| --- | --- |
| Provider protocol JSON/NDJSON | Adapter extracts documented assistant-visible fields and terminal state. Metadata, reasoning, tools, usage and diagnostics are not chat content. |
| Exact conversational wrapper such as `{"response":"Hello"}` | The default readable policy may extract the single string response using the shared compatibility rule. The current rule accepts only this one-field shape, not arbitrary nesting or the first string in an object. |
| Explicit host/adapter JSON or plain-text policy | Preserve the content, including an object whose only property is `response`. |
| Other objects, arrays or mixed data | Preserve as readable text/data; do not discard fields to invent an answer. |
| JSON or code inside a fenced code block | Preserve the code. It is content, not a transport envelope. |
| Incomplete structured-looking output | Buffer while it could be an envelope, within the normal output bound. On completion preserve unrecognized content; malformed wire protocol remains an adapter failure. |

The observed Copilot `response` wrapper is a compatibility case, not a universal provider schema. A prompt that explains that JSON is input context reduces accidental echoing but cannot replace decoding and normalization. The reference implementation conservatively preserves additional apparent JSON/code requests; this heuristic does not replace an explicit format policy.

## Rich and plain presentation

- Use a maintained parser and one shared parsing configuration for rich output and its plain fallback. Do not strip Markdown with broad regular expressions.
- Preserve paragraphs, list order, code, equations, table cell separation and useful link destinations in the fallback. Remove presentation syntax where its meaning can be retained. Do not destroy code merely because it resembles markup.
- Raw HTML is inactive. The reference Markdown path treats it as literal content; a provider returning a different rich format must supply a tested safe conversion or readable fallback.
- Renderers must not execute scripts, event handlers or model-supplied HTML. The reference renderer permits only its safe Markdown-generated elements and HTTP(S) links, and does not load remote images. Image alternatives may be shown as text.
- Activating an assistant link uses the host's [external-browser contract](contracts.md#external-browser-host), just like setup and usage links. Do not navigate the embedded frontend, open a popup or launch anything merely because content was rendered. Unsupported schemes and URLs containing credentials remain inactive.
- Unsupported formatting must remain understandable through PlainText. A frontend does not need HTML, a WebView, a Markdown engine or network access to display an answer.

## Streaming, bounds and history

Attempt identity, terminal events, cancellation and response limits still apply before and after normalization. Bound the accumulated raw content as well as the display projection; buffering an envelope must not bypass limits. A late event cannot alter a cancelled or replacement attempt. A declared format must remain consistent within one attempt.

Completed model history contains canonical normalized assistant content, not rendered HTML or hidden protocol data. Failed/cancelled partial content is not a completed history turn. The renderer must preserve reading position and drafts as updates arrive, and show waiting feedback when buffered content is not yet displayable.

Required golden cases are listed in [provider onboarding](provider-onboarding.md). The [reference acceptance guide](../testing/aifront.md) records what has actually passed; a live plain sentence alone does not establish comprehensive formatting support.
