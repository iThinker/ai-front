#!/usr/bin/env python3
"""Run local offline tests, optionally including Unity EditMode tests."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--unity", action="store_true")
    parser.add_argument("--unity-editor", default=os.environ.get("UNITY_EDITOR"))
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    subprocess.run([sys.executable, "-m", "unittest", "discover", "-s", "companion/tests", "-v"],
                   cwd=root, check=True)
    for folder in (root / "engines/unity/com.ithinker.gamechat", root / "engines/unity/example/Packages"):
        for pattern in ("*.json", "*.asmdef"):
            for path in folder.rglob(pattern):
                json.loads(path.read_text())
    subprocess.run(["git", "diff", "--check"], cwd=root, check=True)
    if not args.unity:
        return
    editor = args.unity_editor
    if not editor and sys.platform == "darwin":
        candidates = sorted(Path("/Applications/Unity/Hub/Editor").glob("*/Unity.app/Contents/MacOS/Unity"))
        pinned = [path for path in candidates if "6000.6.8f1" in str(path)]
        editor = str((pinned or candidates)[-1]) if candidates else None
    if not editor or not Path(editor).is_file():
        raise SystemExit("Set UNITY_EDITOR or pass --unity-editor with the Unity executable path.")
    results = root / ".local/test-results"
    results.mkdir(parents=True, exist_ok=True)
    report = results / "unity-editmode.xml"
    report.unlink(missing_ok=True)
    command = [editor, "-batchmode", "-nographics", "-projectPath",
               str(root / "engines/unity/example"), "-runTests", "-testPlatform", "EditMode",
               "-testResults", str(report), "-logFile", str(results / "unity.log")]
    with tempfile.TemporaryDirectory(prefix="gamechat-", dir="/tmp" if sys.platform == "darwin" else None) as temporary:
        environment = os.environ.copy()
        environment["TMPDIR"] = temporary
        completed = subprocess.run(command, cwd=root, timeout=900, env=environment)
    if completed.returncode or not report.exists():
        raise SystemExit("Unity verification failed or produced no results. Inspect .local/test-results/unity.log.")
    suite = ET.parse(report).getroot()
    if int(suite.get("failed", "0")) or int(suite.get("total", "0")) == 0:
        raise SystemExit("Unity tests failed or no tests were discovered: {}".format(report))
    print("Unity: {} tests, {} passed.".format(suite.get("total"), suite.get("passed")))


if __name__ == "__main__":
    main()

