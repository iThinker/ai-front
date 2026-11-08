#!/usr/bin/env python3
"""Manage bounded local Codex continuation on macOS without an API-key fallback."""

import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import plistlib
import shutil
import signal
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
STATE_DIR = ROOT / ".local/resume"
LABEL = "dev.ithinker.game-chat.continue"
DEFAULT_MODEL = "gpt-6.1-terra"
PLIST = Path.home() / "Library/LaunchAgents" / (LABEL + ".plist")
PROMPT = """Continue the authorized game-chat-plugin project in this repository. Read
AGENTS.md, docs/PLAN.md and docs/PROGRESS.md first. Complete ONE small, highest-value
unblocked remaining task, with focused offline tests. Inspect existing changes
before editing. Do not duplicate completed work. Do not pay, run live AI inference,
extract credentials, weaken security, add a hosted service, or create new scheduled
jobs. Do not change licensing rights or promise unsupported provider/platform access.
Do not ask for interactive login: record the blocker and continue independent work.
Avoid subagents for this small continuation to conserve usage. Save intermediate
work often. Update docs/PROGRESS.md with verified results and next task, then commit
your completed changes if permissions allow. Do not force-push or overwrite changes.
If all remaining work needs a person/provider approval, create .local/resume/STOP
and explain the exact next action in docs/PROGRESS.md. Stop after this one task.
"""


def save(path, value):
    temporary = path.with_suffix(".tmp")
    temporary.write_text(json.dumps(value, indent=2) + "\n")
    temporary.chmod(0o600)
    temporary.replace(path)


def clean_environment():
    env = os.environ.copy()
    for name in ("OPENAI_API_KEY", "CODEX_API_KEY", "OPENAI_BASE_URL"):
        env.pop(name, None)
    return env


def authenticated(binary):
    result = subprocess.run([binary, "login", "status"], capture_output=True,
                            text=True, timeout=30, env=clean_environment())
    status = (result.stdout + result.stderr).lower()
    return result.returncode == 0 and "chatgpt" in status and "api key" not in status


def run(model=None):
    import fcntl

    with (STATE_DIR / "lock").open("w") as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            return
        config = json.loads((STATE_DIR / "config.json").read_text())
        state_file = STATE_DIR / "state.json"
        state = json.loads(state_file.read_text()) if state_file.exists() else {"attempts": 0}
        if (STATE_DIR / "STOP").exists() or state["attempts"] >= config["maxAttempts"]:
            return
        dirty = subprocess.check_output(["git", "status", "--porcelain"], cwd=ROOT)
        if dirty:
            print("Skipped: working tree has changes.")
            return
        if not authenticated(config["codex"]):
            print("Stopped: the Codex CLI needs ChatGPT login. No API-key fallback.")
            (STATE_DIR / "STOP").touch()
            return
        state.update(attempts=state["attempts"] + 1,
                     lastStarted=datetime.now(timezone.utc).isoformat())
        save(state_file, state)
        command = [config["codex"], "--no-daemon", "-a", "never", "exec",
                   "--ignore-user-config", "--sandbox", "workspace-write",
                   "--model", model or config.get("model") or DEFAULT_MODEL,
                   "-c", 'forced_login_method="chatgpt"', "-c", 'model_provider="openai"',
                   "-C", str(ROOT), "--color", "never", "--output-last-message",
                   str(STATE_DIR / "last-result.md"), "-"]
        with (STATE_DIR / "last-run.log").open("w") as log:
            process = subprocess.Popen(command, stdin=subprocess.PIPE, stdout=log, stderr=log,
                                       text=True, cwd=ROOT, env=clean_environment(), start_new_session=True)
            try:
                process.communicate(PROMPT, timeout=3600)
                state["lastExitCode"] = process.returncode
            except subprocess.TimeoutExpired:
                os.killpg(process.pid, signal.SIGTERM)
                try:
                    process.wait(timeout=10)
                except subprocess.TimeoutExpired:
                    os.killpg(process.pid, signal.SIGKILL)
                    process.wait()
                state["lastExitCode"] = "timeout"
        save(state_file, state)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("install", "run", "status", "stop", "uninstall"))
    parser.add_argument("--codex", default=shutil.which("codex"))
    parser.add_argument("--model", help="Codex model (default: gpt-6.1-terra)")
    parser.add_argument("--interval-hours", type=int, default=6)
    parser.add_argument("--max-attempts", type=int, default=4)
    args = parser.parse_args()
    if sys.platform != "darwin":
        raise SystemExit("Automatic scheduling currently supports macOS launchd only.")
    os.umask(0o077)
    STATE_DIR.mkdir(parents=True, exist_ok=True, mode=0o700)
    if args.action == "install":
        if args.interval_hours < 6 or not 1 <= args.max_attempts <= 4:
            parser.error("Use an interval of at least six hours and one to four attempts.")
        if not args.codex or not authenticated(args.codex):
            raise SystemExit("Pass --codex PATH to a CLI already logged in with ChatGPT.")
        if PLIST.exists():
            raise SystemExit("A schedule already exists. Uninstall it before replacing it.")
        save(STATE_DIR / "config.json", {"codex": str(Path(args.codex).resolve()),
                                       "model": args.model or DEFAULT_MODEL,
                                       "maxAttempts": args.max_attempts,
                                       "intervalHours": args.interval_hours})
        save(STATE_DIR / "state.json", {"attempts": 0})
        (STATE_DIR / "STOP").unlink(missing_ok=True)
        PLIST.parent.mkdir(parents=True, exist_ok=True)
        value = {"Label": LABEL, "ProgramArguments": [sys.executable, str(Path(__file__).resolve()), "run"],
                 "WorkingDirectory": str(ROOT), "StartInterval": args.interval_hours * 3600,
                 "RunAtLoad": False, "ProcessType": "Background",
                 "StandardOutPath": str(STATE_DIR / "schedule.log"),
                 "StandardErrorPath": str(STATE_DIR / "schedule.log")}
        PLIST.write_bytes(plistlib.dumps(value))
        try:
            subprocess.run(["launchctl", "bootstrap", "gui/{}".format(os.getuid()), str(PLIST)], check=True)
        except subprocess.CalledProcessError:
            PLIST.unlink()
            raise
        print("Scheduled every {} hours, at most {} attempts; not reset-aware. No immediate run.".format(
            args.interval_hours, args.max_attempts))
    elif args.action == "run":
        run(args.model)
    elif args.action in ("stop", "uninstall"):
        (STATE_DIR / "STOP").touch()
        if args.action == "uninstall" and PLIST.exists():
            subprocess.run(["launchctl", "bootout", "gui/{}/{}".format(os.getuid(), LABEL)], check=False)
            PLIST.unlink()
        print("Future runs stopped. An already running task can finish.")
    else:
        print("Installed:", PLIST.exists(), "Stopped:", (STATE_DIR / "STOP").exists())
        for name in ("config.json", "state.json"):
            path = STATE_DIR / name
            if path.exists():
                print(path.read_text().strip())


if __name__ == "__main__":
    main()
