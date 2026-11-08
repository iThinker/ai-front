#!/usr/bin/env python3
"""Create the development environment using the checked dependency snapshot."""

import os
from pathlib import Path
import subprocess
import sys
import venv

root = Path(__file__).resolve().parents[1]
environment = root / ".venv"
if sys.version_info < (3, 9):
    raise SystemExit("Python 3.9 or later is required.")
if not environment.exists():
    venv.EnvBuilder(with_pip=True).create(environment)
python = environment / ("Scripts/python.exe" if os.name == "nt" else "bin/python")
subprocess.run([str(python), "-m", "pip", "install", "-r",
                str(root / "companion/requirements-lock.txt"), "-e", str(root / "companion")],
               check=True, cwd=root)
print("Ready. Run the companion with: {} -m game_chat_companion".format(python))

