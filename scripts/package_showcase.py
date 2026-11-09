#!/usr/bin/env python3
"""Export a Terraria development artifact without rebuilding it."""
import argparse
import hashlib
import io
import json
import re
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
NAME = "GameChatTerraria.tmod"
OUTPUT = ROOT / ".local/development-builds/terraria"
EXPECTED_FILES = {
    "GameChatTerraria.dll", "GameChatTerraria.pdb", "Info", "description.txt",
    "Localization/en-US.hjson", "lib/GameChat.Cli.dll",
}


def read_string(stream):
    length = 0
    for shift in range(0, 35, 7):
        byte = stream.read(1)
        if not byte:
            raise ValueError("Truncated string length")
        value = byte[0]
        length |= (value & 0x7f) << shift
        if not value & 0x80:
            raw = stream.read(length)
            if len(raw) != length:
                raise ValueError("Truncated string")
            return raw.decode("utf-8")
    raise ValueError("Invalid string length")


def inventory(data):
    stream = io.BytesIO(data)
    if stream.read(4) != b"TMOD":
        raise ValueError("Invalid tModLoader header")
    loader_version = read_string(stream)
    internal_hash = stream.read(20)
    if len(stream.read(256)) != 256:
        raise ValueError("Truncated signature")
    data_length = struct.unpack("<i", stream.read(4))[0]
    payload = data[stream.tell():]
    if data_length != len(payload) or hashlib.sha1(payload).digest() != internal_hash:
        raise ValueError("Invalid tModLoader payload length or hash")
    name, version = read_string(stream), read_string(stream)
    count = struct.unpack("<i", stream.read(4))[0]
    if count != len(EXPECTED_FILES):
        raise ValueError("Unexpected file count")
    files = []
    for _ in range(count):
        filename = read_string(stream)
        size, stored_size = struct.unpack("<ii", stream.read(8))
        if size < 0 or stored_size < 0:
            raise ValueError("Invalid file size")
        files.append({"path": filename, "size": size, "stored_size": stored_size})
    if {entry["path"] for entry in files} != EXPECTED_FILES or name != "GameChatTerraria":
        raise ValueError("Unexpected mod name or internal inventory")
    if sum(entry["stored_size"] for entry in files) != len(data) - stream.tell():
        raise ValueError("Invalid internal file lengths")
    return loader_version, version, files


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--artifact", type=Path, required=True)
    parser.add_argument("--expected-sha256", required=True)
    parser.add_argument("--source-revision", help="Verified build source revision, if known")
    args = parser.parse_args()
    if not re.fullmatch(r"[0-9a-fA-F]{64}", args.expected_sha256):
        parser.error("--expected-sha256 must be 64 hexadecimal characters")
    if args.source_revision and not re.fullmatch(r"[0-9a-fA-F]{40}|[0-9a-fA-F]{64}", args.source_revision):
        parser.error("--source-revision must be a full hexadecimal Git object ID")
    try:
        data = args.artifact.read_bytes()
        digest = hashlib.sha256(data).hexdigest()
        if digest != args.expected_sha256.lower():
            raise ValueError("Artifact SHA-256 does not match")
        loader, version, files = inventory(data)
    except (OSError, ValueError, UnicodeError, struct.error) as exc:
        raise SystemExit(f"Cannot export artifact: {exc}")
    manifest = {
        "status": "development build; not approved for public distribution",
        "source_revision": args.source_revision.lower() if args.source_revision else None,
        "provenance": "Caller-supplied source revision, if present; not verified or rebuilt by this export.",
        "artifact": NAME,
        "sha256": digest,
        "tmodloader_version": loader,
        "mod_version": version,
        "internal_files": files,
    }
    try:
        OUTPUT.mkdir(parents=True, exist_ok=False)
    except FileExistsError:
        raise SystemExit(f"Export already exists: {OUTPUT}")
    (OUTPUT / NAME).write_bytes(data)
    (OUTPUT / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    (OUTPUT / "SHA256SUMS").write_text(f"{digest}  {NAME}\n")
    print(f"Development build exported to {OUTPUT}")


if __name__ == "__main__":
    main()
