#!/usr/bin/env python3
"""Stage portable assemblies and export the ready-to-import Unity package locally."""
from pathlib import Path
import subprocess
import tarfile
import shutil
import sys

root = Path(__file__).resolve().parents[2]
package = root / "engines/unity/com.ithinker.gamechat"
if sys.platform == "darwin":
    subprocess.run([str(root / "engines/unity/native/build.sh")], cwd=root, check=True)
if not (package / "Runtime/Plugins/macOS/libaifront_process.dylib").is_file():
    raise SystemExit("Build the full package on macOS to include its native transport; Mono source imports can stage managed libraries separately.")
subprocess.run([str(root / "scripts/stage-unity-libraries.sh")], cwd=root, check=True)
plugins = package / "Runtime/Plugins"
plugins.mkdir(exist_ok=True)
shutil.copy2(root / ".local/unity-aifront-libraries/manifest.json", plugins / "manifest.json")
shutil.copytree(root / ".local/unity-aifront-libraries/Notices", plugins / "Notices", dirs_exist_ok=True)
for source in (root / ".local/unity-aifront-libraries").glob("*.dll"):
    (plugins / source.name).write_bytes(source.read_bytes())
output = root / ".local/unity-package/aifront-unity.tgz"
output.parent.mkdir(parents=True, exist_ok=True)
with tarfile.open(output, "w:gz") as archive:
    for path in sorted(package.rglob("*")):
        if path.is_file() and path.name != ".gitignore":
            archive.add(path, arcname="package/" + str(path.relative_to(package)))
print(output)
