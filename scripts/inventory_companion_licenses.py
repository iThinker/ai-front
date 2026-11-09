#!/usr/bin/env python3
"""Collect installed locked dependency and bundler license material for a development build."""
import importlib.metadata
import json
from pathlib import Path
import shutil
import sys
import sysconfig

from packaging.requirements import Requirement

root = Path(__file__).resolve().parents[1]
out = root / ".local/companion-package/licenses"
if out.exists():
    shutil.rmtree(out)
out.mkdir(parents=True)
requirements = [Requirement(line) for line in (root / "companion/requirements-lock.txt").read_text().splitlines() if line.strip() and not line.startswith("#")]
requirements.append(Requirement("pyinstaller==6.17.0"))
entries = []
for requirement in requirements:
    if requirement.marker and not requirement.marker.evaluate():
        continue
    dist = importlib.metadata.distribution(requirement.name)
    if dist.version not in requirement.specifier:
        raise SystemExit("Installed version differs from lock: " + requirement.name)
    name = dist.metadata["Name"]
    directory = out / (name.lower().replace("_", "-") + "-" + dist.version)
    collected = []
    for item in sorted(dist.files or [], key=str):
        text = str(item)
        if ".dist-info/" not in text or not ("/licenses/" in text.lower() or Path(text).name.lower().startswith(("license", "licence", "copying", "notice"))):
            continue
        source = Path(dist.locate_file(item))
        if not source.is_file():
            continue
        relative = Path(text.split(".dist-info/", 1)[1])
        target = directory / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
        collected.append(str(target.relative_to(out)))
    entries.append({"name": name, "version": dist.version,
                    "license_expression": dist.metadata.get("License-Expression"),
                    "license_metadata": dist.metadata.get("License"),
                    "files": collected})
python_license = Path(sysconfig.get_path("stdlib")) / "LICENSE.txt"
if python_license.is_file():
    (out / "python").mkdir()
    shutil.copyfile(python_license, out / "python/LICENSE.txt")
report = {"python_version": sys.version.split()[0],
          "python_license_collected": python_license.is_file(),
          "packages": entries,
          "review": "Installed-wheel metadata inventory only. Review missing license files, embedded Python/native libraries, build artifacts, redistribution terms and all applicable notices before release."}
(out / "inventory.json").write_text(json.dumps(report, indent=2, sort_keys=True) + "\n")
missing = [entry["name"] for entry in entries if not entry["files"]]
print("Collected licenses for %d distributions; no license file found for: %s" % (len(entries), ", ".join(missing) or "none"))
print("Inventory:", out / "inventory.json")
