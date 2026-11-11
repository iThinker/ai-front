# Local development and continuation

Active work maintains the [provider research](providers/README.md) and [AI-front blueprint](spec/README.md). Apply the [research framework](research/provider-framework.md) before installing or implementing a route. Use the [test app](../apps/AIFront.TestApp/README.md), core and browser checks only when needed to resolve an implementation question; documentation changes need source, coverage and link review. Fixtures are the default. The continuation job must follow the current research plan, not resume legacy game or companion work.

## Legacy companion development

The following companion-specific setup is retained as legacy evidence. Python dependencies are pinned in [requirements-lock.txt](../companion/requirements-lock.txt), with supported ranges in [pyproject.toml](../companion/pyproject.toml). Use an isolated virtual environment if working on that historical code.

The companion uses Python for the official provider SDK and a small browser UI. Unity uses C# without embedding those dependencies. A signed/bundled companion installer is a later milestone; developers currently start it separately. Python 3.9 is the local bootstrap baseline; a maintained Python release is preferred for production packaging.

## Accounts and services

- **Offline development:** no provider account or remote setup required. Fake providers exercise the same server interface as the real adapter.
- **Unity:** activate your free/personal license through Unity Hub when required. Batch tests do not accept your password or create a paid seat.
- **ChatGPT live test:** manually enable the preview and use the sign-in button. Check provider eligibility first; sending a message uses your account allowance. The agent does not log in or send paid/allowance-consuming test requests on your behalf.
- **Claude:** official website only, using the browser's own login. Direct third-party consumer credentials are not supported.
- **GitHub:** ordinary Git push is sufficient. No paid Actions plan, private registry, cloud database, hosting, or CI secret is required. No automatic CI has been configured.

## Resume after an interruption

Start with [progress](PROGRESS.md), then [plan](PLAN.md). Continue the smallest unblocked task, run focused checks, record actual results, and checkpoint it. Avoid redoing research or completed tests without a reason. Preserve the user's changes.

The [continuation helper](../scripts/resume_work.py) can schedule up to four Codex invocations at least six hours apart using macOS `launchd`. It does not know provider reset times and cannot bypass a usage limit. Failed attempts count toward its cap. Your computer must be awake with your user logged in; a sleeping machine may run later. The helper uses the existing CLI's ChatGPT login, strips API-key environment overrides, forces the OpenAI/ChatGPT auth route, and never switches to paid API billing. Each invocation runs Terra directly, limited to one task and one hour with no additional subagents. Use `--model` to select another available model. There is no exact token budget available in this CLI workflow.

```sh
python3 scripts/resume_work.py install --codex /absolute/path/to/codex
python3 scripts/resume_work.py status
python3 scripts/resume_work.py stop
python3 scripts/resume_work.py uninstall
```

Installation does not launch an immediate AI request. `stop` prevents future runs and lets an already running task finish. The job skips a dirty Git tree, serializes its own invocations, and uses a workspace-write sandbox; it can report a permission blocker rather than changing permissions. It starts a fresh CLI task from the repository handoff, not this IDE chat or its existing subagents. Its logs and state stay under ignored `.local/resume/` with owner-only creation permissions. The helper does not parse or copy authentication files.

Scheduled work may consume the same subscription allowance as interactive work. Stop it while actively editing or when you want to save that allowance. The current installation state, if any, is in [progress](PROGRESS.md); the script is also usable without installing a job.

Official references: [Codex non-interactive execution](https://learn.chatgpt.com/docs/non-interactive-mode), [CLI options](https://learn.chatgpt.com/docs/cli/reference), and [desktop scheduled tasks](https://learn.chatgpt.com/docs/automations). This IDE session has no scheduling-management tool, so the local helper uses the documented CLI instead. No public exact-reset notification API was established in this research.
