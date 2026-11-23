# Native protected credentials

The macOS GDExtension exposes `AIFrontCredentialStore` inside standard Godot. It stores one per-host JSON vault in Keychain and uses a private, nonblocking OS file lock to serialize updates across processes. The lock contains no credentials. No helper process or additional runtime is used.

Call `set_namespace(stable_application_id)` before use. Acquire a lease with `acquire()` before `read()`, `write(value)` or `delete()`; always call `release()`. Methods return Godot `Error` values except `read()`, which returns `{ok, value, error}`. A missing item is a successful empty value; an inaccessible vault is an error. Destruction releases the lease. The provider keeps identity/profile separation and token rotation inside the protected vault; this store does not interpret OAuth.

Build with Xcode Command Line Tools and the Godot 4.7+ editor:

```sh
GODOT=/absolute/path/to/Godot bash engines/godot/native/build.sh
scripts/run-godot-quiet.sh /absolute/path/to/Godot --headless --editor --path engines/godot --import --quit
scripts/run-godot-quiet.sh /absolute/path/to/Godot --headless --path engines/godot --script res://native/store_test.gd
```

Exported templates do not run the editor's `--script` override. The QA example dispatches the same Node journey before normal setup:

```sh
AIFRONT_CHATGPT_QA=store scripts/run-godot-quiet.sh /absolute/QA.app/Contents/MacOS/QA --headless
```

Its child lock probe inherits that QA dispatch and the crash guard. Production exports exclude this runner.

The builder obtains the interface header from the selected editor, produces a universal arm64/x86_64 dylib and applies an ad-hoc signature. Package the entire addon `native/` directory. Only macOS ARM64 runtime behavior is qualified; the x86_64 slice is compiled but untested. Other platforms need their own protected-storage implementation and target qualification. Distribution signing/notarization remains the host's responsibility.

The native test creates only a randomly named synthetic vault, verifies a UTF-8 value over 16 KiB, atomic replacement/deletion, and instance/process lease exclusion, then deletes that vault. It does not read existing accounts. Exclude this source/testing directory from production exports; the addon library and descriptor must remain included.

The backend remains internal to ClassDB rather than appearing in editor class browsing. Fresh macOS Godot 4.7.2 imports crashed when it was exposed; isolated exposed/no-method and hidden-class probes localized the failure to the editor class/documentation path, without establishing the exact engine defect. Hiding the backend preserves reflective construction and runtime methods. Clean imports and actual vault checks must be repeated against the packaged binary, not inferred from a cached editor import. The test runner catches fatal signals as logged failures without macOS crash dialogs; it does not change production binaries or system crash settings.

Bindings use the public [GDExtension C ABI](https://docs.godotengine.org/en/4.6/tutorials/scripting/gdextension/gdextension_c_example.html), with no godot-cpp runtime dependency. The generated Godot interface header retains its MIT notice during the temporary build and is not bundled.
