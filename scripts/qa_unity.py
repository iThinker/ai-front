#!/usr/bin/env python3
"""Build the offline demo for an installed Unity target."""
import argparse
import os
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("target", choices=("StandaloneOSX", "WebGL"))
parser.add_argument("--unity-editor", default=os.environ.get("UNITY_EDITOR", "/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity"))
parser.add_argument("--backend", choices=("Mono", "IL2CPP"), default="IL2CPP")
args = parser.parse_args()
results = root / ".local/test-results"
results.mkdir(parents=True, exist_ok=True)
output = root / ".local/unity-builds" / ("GameChatDemo.app" if args.target == "StandaloneOSX" else "WebGL")
output.parent.mkdir(parents=True, exist_ok=True)
environment = os.environ.copy()
environment.update(GAMECHAT_BUILD_TARGET=args.target, GAMECHAT_BUILD_PATH=str(output), GAMECHAT_BACKEND=args.backend)
with tempfile.TemporaryDirectory(prefix="gamechat-", dir="/tmp" if sys.platform == "darwin" else None) as temporary:
    environment["TMPDIR"] = temporary
    subprocess.run([args.unity_editor, "-batchmode", "-nographics", "-quit", "-projectPath", str(root / "samples/UnityGameChat"), "-executeMethod", "BuildDemo.Run", "-logFile", str(results / ("unity-build-" + args.target + "-" + args.backend + ".log"))], cwd=root, env=environment, check=True, timeout=1800)
if not output.exists():
    raise SystemExit("Unity did not produce " + str(output))
print("Built " + str(output))
