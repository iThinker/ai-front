#!/usr/bin/env python3
"""Explicitly run one owner-authorized Codex request through the sample app."""
import argparse
import json
import os
from pathlib import Path

from playwright.sync_api import expect
from run import ROOT, SampleAppTests


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-one-live-codex", action="store_true", required=True)
    parser.add_argument("--codex-path", default=os.environ.get("AIFRONT_CODEX_PATH"))
    args = parser.parse_args()
    path = Path(args.codex_path) if args.codex_path else None
    if path is None or not path.is_absolute() or not path.is_file():
        parser.error("--codex-path or AIFRONT_CODEX_PATH must name an existing absolute file path")
    app = SampleAppTests
    app.setUpClass()
    context = app.browser.new_context()
    result = {"provider": "Codex", "mode": "installed", "requests": 0, "success": False}
    try:
        page = context.new_page()
        page.goto(app.url)
        get = page.get_by_test_id
        get("mode").select_option("installed")
        expect(page.locator("#modeBadge")).to_contain_text("INSTALLED CLIENTS")
        get("context").fill('{"application":"Sample application","status":"ready"}')
        get("guidance").fill("Answer briefly using the supplied context.")
        get("apply-context").click()
        expect(page.locator("#devStatus")).to_have_text("Developer settings applied.")
        get("open").click()
        get("provider-codex").click()
        get("path").fill(str(path))
        get("use-provider").click()
        expect(get("draft")).to_be_visible(timeout=30000)
        get("draft").fill("Name application and status from supplied context.")
        result["requests"] = 1
        get("send").click()
        expect(get("conversation").locator(".assistant")).to_be_visible(timeout=120000)
        expect(get("waiting")).to_have_count(0, timeout=120000)
        response = get("conversation").locator(".assistant").last.inner_text()
        result["response"] = response
        result["success"] = "sample application" in response.lower() and "ready" in response.lower()
        if not result["success"]:
            raise AssertionError("Response did not identify both synthetic context values")
    finally:
        output = ROOT / ".local/test-results/aifront-live.json"
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_text(json.dumps(result, indent=2) + "\n")
        context.close()
        app.tearDownClass()
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
