# Companion development packaging

Unity Asset Store submission guidelines [section 1.5.a](https://assetstore.unity.com/publishing/submission-guidelines) prohibit embedded executables and dependencies downloaded as executables. This development build is not an approved Asset Store distribution path. A source-only Unity artifact that requires this companion may also violate the rule; written Unity acceptance or an architecture change is required before submission.

Build on each target OS and architecture: PyInstaller is not a cross compiler. This produces a local, unsigned development executable, not a distributable release. Its contents and checksums are not guaranteed byte-for-byte reproducible. Build with a maintained Python interpreter and record its exact version, OS, architecture, dependency lock, source revision and artifact hash for qualification.

```sh
python3.13 -m venv .local/packaging
.local/packaging/bin/python -m pip install -r companion/requirements-lock.txt -r companion/requirements-build.txt -e companion
.local/packaging/bin/python scripts/package_companion.py
.local/packaging/bin/python scripts/qa_companion_bundle.py
```

On Windows use `.local\packaging\Scripts\python.exe` in place of the interpreter above. Output is in `.local/companion-package/dist/`; pass the binary path to the smoke script to test another artifact. The build also collects installed runtime-wheel and PyInstaller license material, plus the Python license when present, in `.local/companion-package/licenses/`. The inventory lists missing wheel notices and does not establish the licenses of every bundled native library. Review those and all redistribution rights before release. The smoke test starts a loopback-only process with provider sign-in disabled and checks health and bundled web assets. It does not establish provider functionality, Unity integration, release suitability, or behavior on other systems. Runtime and build dependency versions are pinned separately; audit and update both locks before release.

Before shipping, qualify each platform and architecture using the [platform matrix](../testing/platform-qualification.md), inventory third-party licenses and distribution rights, establish a trusted build and update process, and obtain the required platform signing/notarization credentials. Verify the signed final artifact on clean machines, including OS security prompts, upgrades and uninstall. No code-signing identity or notarization was used for the local build; macOS may apply an ad hoc signature to bundled native code. Provider permissions and actual account-flow qualification remain separate owner gates.

References: [PyInstaller runtime data placement](https://pyinstaller.org/en/stable/runtime-information.html) and [platform-specific build usage](https://pyinstaller.org/en/stable/usage.html).
