# Quiet macOS Godot tests

Run editor and exported QA executables through [the launcher](../run-godot-quiet.sh):

```sh
scripts/run-godot-quiet.sh .local/tools/godot/Godot.app/Contents/MacOS/Godot --headless --path engines/godot --script res://tests/contract_test.gd
scripts/run-godot-quiet.sh /absolute/path/QA.app/Contents/MacOS/QA --headless
```

The test-only universal dylib installs fatal-signal handlers using an alternate stack. A fatal signal writes a safe diagnostic and exits with `128 + signal`, preserving failure status instead of invoking crash reporting. Every launch first proves injection with a marker during noncrashing `--version`; failed verification stops before the requested test. Normal arguments, stdout and exit status are preserved. The runner adds `--disable-crash-handler`; Godot children must retain that argument and the inherited guard environment. The native store test does both.

Builds and temporary evidence stay under ignored `.local/godot-test-guard/`. Hardened binaries without suitable injection entitlements are copied and ad-hoc signed there before probing; originals and macOS CrashReporter settings are untouched. The installed Godot 4.7.2 editor accepts injection directly. The isolated-copy fallback is implemented but has not been required for that editor. This guard is test infrastructure, never a distributed game component or a fix for the underlying engine failure.

`bash scripts/godot-test/verify.sh` checks a tiny native fixture: it refuses to raise SIGABRT without observing the installed handler and handshake, then verifies ordinary exit 134 and the safe diagnostic. A separate normal failure preserves stdout and exit 7. No Godot crash is intentionally triggered. `qa_native_engines.py` uses the launcher automatically on macOS; dry runs remain read-only and other POSIX platforms retain their existing commands.

Keep the launcher frozen while tests run. Its body is parsed into `main()` before execution, and any future changes must replace the file atomically so active shells retain their original inode.
