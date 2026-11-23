# Native Unity qualification

## Direct ChatGPT — 2026-11-22

Target: macOS arm64, Unity 6000.6.8f1, native UI Toolkit and the existing Unity Mono/IL2CPP runtimes. Outcome: prefer direct ChatGPT for eligible hosts while preserving saved Codex/Copilot setup. Acceptance covers app-specific protected storage, native browser/loopback return, verified synthetic identity, saved-account reuse, fresh bounded context, explicit stream terminal/recovery, cancellation, draft preservation and complete desktop/320px Settings/error screens. No live inference or distribution permission is established.

The existing shared provider/controller interfaces and composite router are simpler than a separate Unity protocol port. Compatible .NET Standard 2.1 assemblies execute within Unity; the DevKit’s Node/Electron runtime and copied upstream source are unnecessary. The actual host name identifies browser registration, and a stable host/application ID namespaces credentials and frontend settings. OAuth credentials and opaque authorization URLs never enter frontend state or logs. Only macOS exposes the new route; other Unity targets remain outside its qualification.

Offline evidence uses injected synthetic HTTP, memory credentials and a unique disposable Keychain namespace. Native browser return targets only the synthetic local loopback callback; its RSA-signed token and JWKS are generated locally. Each direct journey asserts an expired saved-account refresh with signed refreshed identity, exactly five inference requests, two cancellations, zero inference during sign-in/reuse/open, a fresh changed checkpoint, normalization, required completed terminal, interrupted-stream and usage-limit recovery, Stop/close, drafts across navigation and isolated Keychain replacement/deletion. The final IL2CPP journey also exercises the production native credential store’s asynchronous file lease. No real registrations are read. The source and clean-package Editor tests include queued browser main-thread dispatch, close-before-launch and launch-failure recovery.

Validation of the working candidate based on `f835999`: source and clean-tarball EditMode each passed 17 tests; clean-tarball PlayMode passed its native lifecycle journey. Clean-package Mono and IL2CPP players passed the direct journey, and IL2CPP retained its installed-client fixture Send/Stop/disable flow. Reviewed desktop/320px account, chat, full quota-error/Retry, Settings and disconnected screens. Manual native CUA keyboard input reached provider/setup/saved chat, submitted with Enter, verified the cleared composer, inserted a Shift+Enter newline, closed with Escape while editing and retained the draft on reopen. This reproduced and fixed consumed Enter/Escape events, a separate macOS newline event, narrow error-control overlap and clipped account labels.

Local evidence: `.local/direct-chatgpt/unity/qualified-editmode.xml`, `clean-playmode.xml`, `mono-qualified/`, `mono-refresh-qualified/`, `il2cpp-qualified/`, `il2cpp-refresh-qualified/` and `cli-qualified/`. Source/package hashes are recorded in `evidence-manifest.json`. The current package includes compatible ChatGPT/Credentials and IdentityModel/HTTP/JSON dependencies, dependency notices and IL2CPP linker preservation. Clean tarball import and actual exported-player evidence are required; builds alone do not qualify the route. See the package and example guides to reproduce the synthetic journey.

A focused clean-package Mono export also checked declined-grant reconnect requests consent while an ordinary granted reconnect does not, then cancelled both listeners: zero browser launches, token exchanges or inference. The final package was subsequently restaged for the shared adapter's platform-independent distinction between omitted and explicitly empty refresh scopes; all 54 shared cases pass and all 16 packaged DLL hashes match. The complete native journeys were not repeated for that private parsing change or the host-neutral disconnect warning. The manifest records these exact qualification boundaries.

Remaining limits: owner-authorized live direct inference, real consent/account denial and provider-side revocation, clean-user browser/Keychain prompts, signing/notarization, host-specific service eligibility/distribution, non-macOS targets, native cross-process refresh contention and real IME/accessibility/controller behavior. Synthetic signed identity proves this runtime’s protocol/crypto path, not an account’s entitlement. The prior CLI qualification below remains scoped to its earlier revisions.

## Earlier CLI qualification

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

macOS arm64 is the tested native architecture. The native library also builds x86_64, but that slice is untested. Windows IL2CPP needs its own native process implementation and shows unavailable; Windows/Linux Unity players are not qualified by these Mac results. Copilot is offered only on the managed Mono route and has no new live Unity evidence. Direct ChatGPT is now included on macOS under the separate offline qualification above; Poe is not included.

Clean-machine setup, signing/notarization, public distribution/provider eligibility, native OS IME, controller and screen-reader behavior remain unqualified. Runtime-created panels currently use Unity's basic international text segmentation. The historical companion launcher is retained for compatibility and is not the native AI-front path.
