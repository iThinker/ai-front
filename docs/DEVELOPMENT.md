# Local development and continuation

The owner's 2026-11-15 request also activates [Unreal/Roblox investigation](engines/expansion-plan.md) and [store preparation](release/publishing.md). Native Unreal work starts with an installed engine/toolchain and clean build/import; Roblox implementation depends on establishing a permitted player-entitlement route. Existing historical bindings are not qualified by this scope change.

Active work maintains the [provider research](providers/README.md), [AI-front blueprint](spec/README.md) and native Unity/Godot reference frontends. Apply the [research framework](research/provider-framework.md) before installing or implementing a route. Use the [test app](../apps/AIFront.TestApp/README.md), core and browser checks only when needed to resolve an implementation question; documentation changes need source, coverage and link review. Fixtures are the default. Follow [AGENTS.md](../AGENTS.md) for delivery and review; the [workflow review](agent-workflow-review.md) records the evidence and evaluation plan. The continuation job follows the current plan, not legacy companion/mod work.

Live-provider requests require authorization for the current task; repository documentation grants no access to a contributor's accounts. No API-key fallback or purchases are part of the default workflow. Use isolated settings and synthetic context, and preserve existing sessions and drafts.

## Local configuration

Install a .NET 8 SDK on PATH or set `AIFRONT_DOTNET` to its executable. Native QA
accepts explicit Unity/Godot locations; see the [engine guide](testing/engine-e2e.md).
Scripts do not depend on a particular Unity installation to supply .NET.

After moving a checkout, Python virtual environments can retain absolute paths in
activation scripts, console launchers and editable installs. Recreate affected
environments from their dependency files, or repair those generated paths with a
backup; do not commit them. Validate activation, imports and offline checks from
the new location. Native tool-path regression checks run without an editor:

```sh
python3 -m unittest discover -s tests/tooling -v
```

The shared offline verification task also includes these checks.

Keep credentials, account references, machine paths, private handoffs and optional
agent/editor configuration in ignored local storage. Shared tasks use portable
defaults. Follow [AGENTS.md](../AGENTS.md) without requiring personal skills or
symlinks. Do not copy ignored settings or evidence into public archives.

## Legacy companion development

The following companion-specific setup is retained as legacy evidence. Python dependencies are pinned in [requirements-lock.txt](../companion/requirements-lock.txt), with supported ranges in [pyproject.toml](../companion/pyproject.toml). Use an isolated virtual environment if working on that historical code.

The historical companion uses Python for the official provider SDK and a small browser UI. Unity uses C# without embedding those dependencies. A companion installer is not an active milestone. Python 3.9 was its bootstrap baseline; this does not define the runtime requirements of current native frontends.

## Historical companion accounts and services

These describe the earlier companion, not current adapter capabilities or the owner's current authorizations. Use the [provider catalog](providers/README.md) and [progress](PROGRESS.md) for those decisions.

- **Offline development:** no provider account or remote setup required. Fake providers exercise the same server interface as the real adapter.
- **Unity:** activate your free/personal license through Unity Hub when required. Batch tests do not accept your password or create a paid seat.
- **ChatGPT live test:** manually enable the preview and use the sign-in button. Check provider eligibility first; sending a message uses your account allowance. The agent does not log in or send paid/allowance-consuming test requests on your behalf.
- **Claude:** official website only, using the browser's own login. Direct third-party consumer credentials are not supported.
- **GitHub:** ordinary Git push is sufficient. No paid Actions plan, private registry, cloud database, hosting, or CI secret is required. No automatic CI has been configured.

## Resume after an interruption

Start with [progress](PROGRESS.md), then [plan](PLAN.md). Continue a bounded user outcome with explicit acceptance, run relevant checks, record actual results, and checkpoint it. Reuse evidence only while the relevant code, environment and preconditions remain unchanged. Preserve the user's changes.

The [continuation helper](../scripts/resume_work.py) can schedule up to four Codex invocations at least six hours apart using macOS `launchd`. It does not know provider reset times and cannot bypass a usage limit. Failed attempts count toward its cap. Your computer must be awake with your user logged in; a sleeping machine may run later. The helper uses the existing CLI's ChatGPT login, strips API-key environment overrides, forces the OpenAI/ChatGPT auth route, and never switches to paid API billing. Each invocation defaults to Terra, limited to one task and one hour with no additional subagents. Use `--model` to select another available model. There is no exact token budget available in this CLI workflow. This constrained automation is suitable for bounded chores; work requiring independent review remains pending until that review occurs. Its single-agent limit does not govern interactive project work.

```sh
python3 scripts/resume_work.py install --codex /absolute/path/to/codex
python3 scripts/resume_work.py status
python3 scripts/resume_work.py stop
python3 scripts/resume_work.py uninstall
```

Installation does not launch an immediate AI request. `stop` prevents future runs and lets an already running task finish. The job skips a dirty Git tree, serializes its own invocations, and uses a workspace-write sandbox; it can report a permission blocker rather than changing permissions. It starts a fresh CLI task from the repository handoff, not this IDE chat or its existing subagents. Its logs and state stay under ignored `.local/resume/` with owner-only creation permissions. The helper does not parse or copy authentication files.

Scheduled work may consume the same subscription allowance as interactive work. Stop it while actively editing or when you want to save that allowance. Inspect installation state locally with `status`; do not publish it in the project handoff. The script is also usable without installing a job.

Official references: [Codex non-interactive execution](https://learn.chatgpt.com/docs/non-interactive-mode), [CLI options](https://learn.chatgpt.com/docs/cli/reference), and [desktop scheduled tasks](https://learn.chatgpt.com/docs/automations). The helper uses the CLI; available IDE tools vary by session. No public exact-reset notification API was established in the original research.
