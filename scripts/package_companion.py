#!/usr/bin/env python3
"""Build an unsigned, platform-specific development companion."""
import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parent.parent
output = root / ".local" / "companion-package"
subprocess.run([
    sys.executable, "-m", "PyInstaller", "--noconfirm", "--clean", "--onefile",
    "--name", "game-chat-companion", "--noupx",
    "--distpath", str(output / "dist"), "--workpath", str(output / "build"),
    "--specpath", str(output), "--paths", str(root / "companion"),
    "--add-data", str(root / "companion/game_chat_companion/web") + ":game_chat_companion/web",
    "--copy-metadata", "openai", "--copy-metadata", "pydantic", "--collect-all", "keyring",
    str(root / "scripts/companion_entry.py"),
], cwd=root, check=True)
subprocess.run([sys.executable, str(root / "scripts/inventory_companion_licenses.py")], cwd=root, check=True)
print("Unsigned development binary: " + str(output / "dist"))
