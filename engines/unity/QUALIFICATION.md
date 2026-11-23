# Native Unity qualification

2026-11-11, macOS arm64, Unity 6000.6.8f1. This is local technical evidence, not distribution approval. The exported package executes its shared managed libraries inside Unity; the macOS IL2CPP process transport is a normal native dynamic library, with no AI-front helper executable or separately installed runtime.

## Evidence

- EditMode: 16 passed, including native UTF-8/quoted arguments, private stdin/stdout/stderr, concurrent drains, input EOF, pending-read disposal, group cancellation after the root exits, NUL rejection, and actual shell execution of a quoted custom-client login command. Native C ABI: four focused tests passed, including early-exit SIGPIPE protection and explicit environment noninheritance.
- PlayMode: native provider/setup/chat/settings flow passed, including fresh context, recognized response wrapper → shared plain fallback, preserved draft, disable/cancellation and stale callback rejection.
- Windowed Mono and IL2CPP: offline native provider/account/model flows passed at 1280×800 and 320×720. Native captures cover chat, complete inline error/retry, Settings, saved simulated accounts and searchable model metadata. Narrow host overlap and button contrast were corrected after image review. Search and executable inputs use full-width fields.
- Both scripting backends: actual installed-client protocol fixtures passed readiness, exact argument transport, prompt input, normalized reply, Stop and component-disable cancellation. No fixture/sleep children remained. Mono uses the managed process backend; macOS IL2CPP uses the injected native process backend while retaining the common provider parser and isolation policy.
- Exactly **two live Codex requests** were made using the test user's existing ChatGPT login: one Mono and one IL2CPP. Each replied `Area: Harbor` / `Checkpoint: 2` after the host changed checkpoint 1→2 following open. No inference retries, API-key fallback, other-provider requests, purchases or account changes occurred. The earlier discovery-only setup attempt sent no request; shared official-bundle discovery subsequently resolved that gap.

Local evidence: `.local/test-results/unity-native-editmode.xml`, `unity-native-playmode.xml`, `unity-native-mono-final/`, `unity-native-il2cpp-final/`, `unity-native-cli-mono-final/`, `unity-native-cli-il2cpp-final/`, `unity-native-codex-live-final/`, and `unity-native-codex-il2cpp-live/`. Live evidence preceded the final presentation/queue-coalescing adjustments; those adjustments receive offline regression, without repeating inference. Native screenshots and synthetic reply text contain no authentication dumps.

## Reproduce offline

```sh
scripts/stage-unity-libraries.sh engines/unity/com.ithinker.gamechat/Runtime/Plugins
engines/unity/native/build.sh
python3 engines/unity/native/test_process.py
```

Run Unity with `TMPDIR=/tmp`, `-projectPath engines/unity/example`, `-runTests`, and `-testPlatform EditMode` or `PlayMode`, writing separate results/logs under `.local/test-results`. Build the existing scene through `BuildDemo.Run` with `GAMECHAT_BUILD_TARGET=StandaloneOSX`, `GAMECHAT_BACKEND=Mono` or `IL2CPP`, and an absolute `GAMECHAT_BUILD_PATH`.

Launch a windowed player with `--aifront-qa <absolute-results-directory>` for the offline native screen journey. Add `--aifront-cli-fixture <absolute-path-to-engines/unity/example/Tools/codex-offline-fixture.sh>` for the installed-client protocol journey. It creates disposable settings and never contacts a provider. The test driver uses real UI Toolkit command events; CUA also exercised native keyboard setup access. Physical mouse/accessibility qualification remains separate.

`python3 engines/unity/export-package.py` builds the normal macOS native plugin and stages the managed assemblies before producing `.local/unity-package/aifront-unity.tgz`. Generated binaries stay outside version control; native sources, dependency licenses and import metadata are retained.

## Remaining limits

macOS arm64 is the tested native architecture. The native library also builds x86_64, but that slice is untested. Windows IL2CPP needs its own native process implementation and shows unavailable; Windows/Linux Unity players are not qualified by these Mac results. Copilot is offered only on the managed Mono route and has no new live Unity evidence. Direct ChatGPT/Poe account adapters are not shipped in this Unity integration.

Clean-machine setup, signing/notarization, public distribution/provider eligibility, native OS IME, controller and screen-reader behavior remain unqualified. Runtime-created panels currently use Unity's basic international text segmentation. The historical companion launcher is retained for compatibility and is not the native AI-front path.
