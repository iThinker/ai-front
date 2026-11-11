#!/usr/bin/env python3
"""Exercise the macOS native process ABI without provider requests."""
import ctypes
from concurrent.futures import ThreadPoolExecutor
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import unittest
from unittest.mock import patch

library = ctypes.CDLL(str(Path(__file__).resolve().parents[1] / "com.ithinker.gamechat/Runtime/Plugins/macOS/libaifront_process.dylib"))
library.af_spawn.argtypes = [ctypes.c_char_p, ctypes.POINTER(ctypes.c_char_p), ctypes.POINTER(ctypes.c_char_p), ctypes.c_char_p, ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int), ctypes.POINTER(ctypes.c_int)]
library.af_read.argtypes = [ctypes.c_int, ctypes.c_void_p, ctypes.c_int, ctypes.c_int]
library.af_write.argtypes = library.af_read.argtypes


def start(executable, arguments, directory, environment=None):
    arguments = [executable, *arguments]
    argv = (ctypes.c_char_p * (len(arguments) + 1))(*[a.encode() for a in arguments], None)
    entries = [f"{key}={value}".encode() for key, value in (environment or {"PATH": "/usr/bin:/bin"}).items()]
    env = (ctypes.c_char_p * (len(entries) + 1))(*entries, None)
    input_fd, output_fd, error_fd = ctypes.c_int(), ctypes.c_int(), ctypes.c_int()
    pid = library.af_spawn(executable.encode(), argv, env, str(directory).encode(), ctypes.byref(input_fd), ctypes.byref(output_fd), ctypes.byref(error_fd))
    if pid <= 1:
        raise OSError(-pid, "native spawn failed")
    return pid, input_fd.value, output_fd.value, error_fd.value


def read_all(descriptor):
    result = bytearray()
    buffer = ctypes.create_string_buffer(4096)
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        count = library.af_read(descriptor, buffer, 0, len(buffer))
        if count in (-35, -4):
            continue
        if count < 0:
            raise OSError(-count, "native read failed")
        if count == 0:
            return bytes(result)
        result.extend(buffer.raw[:count])
    raise TimeoutError("native output did not close")


def wait(pid):
    deadline = time.monotonic() + 10
    code = ctypes.c_int()
    while time.monotonic() < deadline:
        result = library.af_poll(pid, ctypes.byref(code))
        if result == 1:
            return code.value
        if result < 0:
            raise OSError(-result, "native wait failed")
        time.sleep(.01)
    raise TimeoutError("native child did not exit")


class NativeProcessTests(unittest.TestCase):
    def test_argv_environment_cwd_and_concurrent_pipes(self):
        with tempfile.TemporaryDirectory(prefix="AI front café '") as directory:
            text = "space ' quoted \" café 雪"
            code = "import os,sys; print(sys.argv[1]); print(os.getcwd()); print(os.getenv('ONLY')); print(os.getenv('AIFRONT_UNSHARED')); os.write(1,b'o'*131072); os.write(2,b'e'*131072); print(sys.stdin.read())"
            with patch.dict(os.environ, {"AIFRONT_UNSHARED": "must-not-leak"}):
                pid, input_fd, output_fd, error_fd = start(sys.executable, ["-c", code, text], directory, {"PATH": "/usr/bin:/bin", "ONLY": text})
            try:
                with ThreadPoolExecutor() as pool:
                    output = pool.submit(read_all, output_fd)
                    error = pool.submit(read_all, error_fd)
                    payload = ctypes.create_string_buffer("fresh host snapshot 雪".encode())
                    self.assertGreater(library.af_write(input_fd, payload, 0, len(payload.value)), 0)
                    library.af_close(input_fd)
                    input_fd = -1
                    self.assertEqual(wait(pid), 0)
                    content = output.result().decode()
                    self.assertTrue(text + "\n" + str(Path(directory).resolve()) + "\n" + text + "\nNone\n" in content, "argv, environment or working directory changed")
                    self.assertTrue(content.endswith("fresh host snapshot 雪\n"))
                    self.assertEqual(error.result(), b"e" * 131072)
            finally:
                library.af_kill_group(pid)
                for descriptor in (input_fd, output_fd, error_fd):
                    if descriptor >= 0:
                        library.af_close(descriptor)

    def test_early_exit_writing_is_sigpipe_safe(self):
        pid, input_fd, output_fd, error_fd = start("/bin/sh", ["-c", "exit 7"], "/tmp")
        try:
            self.assertEqual(wait(pid), 7)
            payload = ctypes.create_string_buffer(b"late input")
            self.assertEqual(library.af_write(input_fd, payload, 0, 10), -32)
        finally:
            library.af_kill_group(pid)
            for descriptor in (input_fd, output_fd, error_fd):
                library.af_close(descriptor)

    def test_group_kill_closes_pipes_after_root_exit(self):
        pid, input_fd, output_fd, error_fd = start("/bin/sh", ["-c", "sleep 30 & printf '%s' $!; exit 0"], "/tmp")
        try:
            self.assertEqual(wait(pid), 0)
            self.assertEqual(library.af_kill_group(pid), 0)
            child = read_all(output_fd).decode()
            self.assertTrue(child.isdigit())
            time.sleep(.05)
            state = subprocess.run(["/bin/ps", "-p", child, "-o", "stat="], capture_output=True, text=True).stdout.strip()
            self.assertTrue(not state or state.startswith("Z"), state)
        finally:
            library.af_kill_group(pid)
            for descriptor in (input_fd, output_fd, error_fd):
                library.af_close(descriptor)

    def test_failed_spawn_and_invalid_group_do_not_touch_parent(self):
        self.assertLess(library.af_kill_group(0), 0)
        with self.assertRaises(OSError):
            start("/does-not-exist", [], "/tmp")


if __name__ == "__main__":
    unittest.main()
