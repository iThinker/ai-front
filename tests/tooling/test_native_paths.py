"""Exercise native-runner executable selection without launching engines."""
import os
from pathlib import Path
import shlex
import subprocess
import sys
import tempfile
import unittest


RUNNER = Path(__file__).resolve().parents[2] / "scripts/qa_native_engines.py"


@unittest.skipUnless(os.name == "posix", "Native runner requires POSIX")
class NativePathTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory(prefix="aifront-paths-")
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.bin = self.root / "bin"
        self.bin.mkdir()
        self.output = self.root / "results"
        self.launched = self.root / "launched"
        self.local_client = self.make_executable(self.root / "engine-client")
        self.path_client = self.make_executable(self.bin / "engine-client")

    def make_executable(self, path):
        path.write_text(f"#!/bin/sh\nprintf launched > {shlex.quote(str(self.launched))}\nexit 99\n")
        path.chmod(0o700)
        return path

    def run_cli(self, engine, value):
        option = "--godot" if engine == "godot" else "--unity-player"
        result = subprocess.run(
            [sys.executable, str(RUNNER), "--engine", engine, option, value,
             "--output-dir", str(self.output), "--dry-run"],
            cwd=self.root, env={**os.environ, "PATH": str(self.bin)},
            capture_output=True, text=True, timeout=10,
        )
        self.assertFalse(self.output.exists(), "Dry run created output")
        self.assertFalse(self.launched.exists(), "Dry run launched an executable")
        return result

    def assert_selected(self, result, expected):
        self.assertEqual(result.returncode, 0, result.stderr)
        commands = result.stdout.splitlines()
        self.assertTrue(commands, result.stderr)
        for command in commands:
            self.assertEqual(shlex.split(command.split(": ", 1)[1])[0], str(expected.resolve()))

    def test_explicit_relative_path_wins_over_path(self):
        for engine in ("godot", "unity"):
            with self.subTest(engine=engine):
                self.assert_selected(self.run_cli(engine, "./engine-client"), self.local_client)

    def test_bare_command_uses_path(self):
        for engine in ("godot", "unity"):
            with self.subTest(engine=engine):
                self.assert_selected(self.run_cli(engine, "engine-client"), self.path_client)

    def test_missing_explicit_path_does_not_fall_back_to_path(self):
        self.make_executable(self.bin / "missing-client")
        for engine in ("godot", "unity"):
            with self.subTest(engine=engine):
                result = self.run_cli(engine, "./missing-client")
                self.assertEqual(result.returncode, 2, result.stdout)
                self.assertIn("Executable not found or not executable:", result.stderr)


if __name__ == "__main__":
    unittest.main()
