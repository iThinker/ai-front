#!/usr/bin/env python3
"""Create and validate a source-only UPM package candidate."""
import gzip
import io
import hashlib
import json
import re
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
package = root / "engines/unity/com.ithinker.gamechat"
out = root / ".local/unity-package/game-chat-source.tgz"
out.parent.mkdir(parents=True, exist_ok=True)
required = {"THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES.md.meta", "package.json"}
if any(not (package / name).is_file() for name in required):
    raise SystemExit("Required package notice or metadata is missing")
allowed = {".cs", ".meta", ".json", ".asmdef", ".md"}
files = sorted(path for path in package.rglob("*") if path.is_file())
if not files or any(path.is_symlink() or path.suffix not in allowed for path in files):
    raise SystemExit("Unexpected file or symlink in source package")
with out.open("wb") as raw, gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as compressed, tarfile.open(fileobj=compressed, mode="w") as archive:
    for path in files:
        data = path.read_bytes()
        try:
            data.decode("utf-8")
        except UnicodeDecodeError:
            raise SystemExit("Non-text file in source package: " + str(path))
        if re.search(rb"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----|\bsk-[A-Za-z0-9_-]{20,}|Bearer [A-Za-z0-9._~-]{20,}", data):
            raise SystemExit("Private key material in source package: " + str(path))
        if data.startswith((b"MZ", b"\x7fELF", b"#!")) or b"\x00" in data:
            raise SystemExit("Executable or binary content in source package: " + str(path))
        info = tarfile.TarInfo("package/" + path.relative_to(package).as_posix())
        info.size = len(data)
        info.mode = 0o644
        info.mtime = 0
        archive.addfile(info, io.BytesIO(data))
with tarfile.open(out, "r:gz") as archive:
    entries = archive.getmembers()
    if not {"package/" + name for name in required}.issubset({entry.name for entry in entries}):
        raise SystemExit("Required package notice or metadata absent from archive")
    if len(entries) != len(files) or any(not entry.isfile() or Path(entry.name).suffix not in allowed or entry.mode & 0o111 for entry in entries):
        raise SystemExit("Source package validation failed")
metadata = json.loads((package / "package.json").read_text())
notices = [str(path.relative_to(package)) for path in files if path.name.lower().startswith(("license", "notice", "third-party"))]
report = {
    "artifact": out.name,
    "sha256": hashlib.sha256(out.read_bytes()).hexdigest(),
    "file_count": len(files),
    "executable_files": 0,
    "license_field": metadata.get("license"),
    "license_notice_files": notices,
    "unity_dependencies": metadata.get("dependencies", {}),
    "status": "Development candidate only; license and Asset Store acceptance require review; the legacy companion is a separate prototype.",
}
(out.parent / "manifest.json").write_text(json.dumps(report, indent=2) + "\n")
print("Validated source-only UPM candidate:", out)
print("License and dependency inventory:", out.parent / "manifest.json")
