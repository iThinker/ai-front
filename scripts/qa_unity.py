#!/usr/bin/env python3
"""Build the offline demo for an installed Unity target."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("target", choices=("StandaloneOSX", "WebGL"))
parser.add_argument("--unity-editor", default=os.environ.get("UNITY_EDITOR", "Unity"),
                    help="Unity executable on PATH or a path (default: UNITY_EDITOR or Unity)")
parser.add_argument("--backend", choices=("Mono", "IL2CPP"), default="IL2CPP")
args = parser.parse_args()
editor = shutil.which(args.unity_editor)
if not editor:
    parser.error("Install Unity on PATH, set UNITY_EDITOR or pass --unity-editor with its executable path.")
results = root / ".local/test-results"
results.mkdir(parents=True, exist_ok=True)
output = root / ".local/unity-builds" / ("GameChatDemo.app" if args.target == "StandaloneOSX" else "WebGL")
output.parent.mkdir(parents=True, exist_ok=True)
environment = os.environ.copy()
environment.update(GAMECHAT_BUILD_TARGET=args.target, GAMECHAT_BUILD_PATH=str(output), GAMECHAT_BACKEND=args.backend)
with tempfile.TemporaryDirectory(prefix="gamechat-", dir="/tmp" if sys.platform == "darwin" else None) as temporary:
    environment["TMPDIR"] = temporary
    subprocess.run([editor, "-batchmode", "-nographics", "-quit", "-projectPath", str(root / "engines/unity/example"), "-executeMethod", "BuildDemo.Run", "-logFile", str(results / ("unity-build-" + args.target + "-" + args.backend + ".log"))], cwd=root, env=environment, check=True, timeout=1800)
if not output.exists():
    raise SystemExit("Unity did not produce " + str(output))
print("Built " + str(output))
