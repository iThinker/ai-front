# Platform and execution environment

AI-front is independent of its host, rendering toolkit and provider. Portability is a contract to implement and qualify; a successful reference-app build does not establish support on every platform. See [architecture](architecture.md), [contracts](contracts.md) and [qualification](../testing/platform-qualification.md).

## Execution target

Provider setup describes the environment where the provider client or approved authentication flow executes. For a local CLI adapter, this is the machine running that adapter. A Windows browser connected to a macOS test host still needs macOS client instructions. Browser user-agent strings are not platform authority.

The adapter may resolve its own environment internally. A host may instead inject an explicit target when the adapter cannot detect it reliably. The target must distinguish operating-system family, operating-system architecture and command shell. Windows ARM64 remains ARM64 when an individual x64 program runs under emulation. A Linux process inside WSL has a Linux execution target; it does not qualify native Windows discovery or PowerShell commands.

The current CLI reference resolves its local runtime internally. Host injection is an implementation choice for other adapters/frontends, not a browser setting that can make a local process run on another OS. A host supplying a target must also supply the matching execution environment; documentation preview alone must not report that target as ready.

Installation links, executable discovery, suggested paths, quoting, sign-in commands and unavailable reasons must agree with that execution target. Shell-specific syntax is part of the setup contract. A custom executable path may change where a client is found, but cannot establish that its architecture, operating system or authentication mode is supported.

## Unsupported and unknown targets

An unknown target must not silently receive Linux, macOS or Windows instructions. Mobile, browser-only, console and restricted environments require an approved adapter and authentication path appropriate to that environment. If the adapter cannot execute there, present an honest unavailable state with its reason. A fixture may demonstrate the UI without qualifying installed-client support.

No frontend or host developer is required to operate a billable relay to fill a platform gap. Preserve the user's own entitlement, approved authentication, automatic bounded host context and credential boundary. Do not substitute an API key, introduce JSON review or ask users to share credentials with the host.

A browser-account adapter removes the executable-installation dependency, but does not establish universal OS support. Qualify the system-browser handoff, supported callback mechanism, credential protection, process lifecycle and provider eligibility separately. A desktop loopback callback cannot simply be assumed to work in a mobile app, console or browser-only frontend. The [ChatGPT sign-in guide](../providers/chatgpt-sign-in.md) records the direct-account reference route and its current evidence.

Default-browser launch belongs on the user's client device. The desktop reference uses native OS dispatch even when its view is embedded in VS Code. For remote VS Code/SSH/WSL or a remotely hosted website, process-local browser launching is not automatically client-local: provide the appropriate extension/native bridge or manual recovery. Browser popups cannot guarantee an external system browser or shared login cookies. macOS launch was observed in Firefox; Windows launch plus a local HTTP visit was verified, while an OS-update screen prevented visual confirmation. Linux dispatch is implemented but not natively qualified.

## Qualification evidence

The [native engine evidence](../testing/engine-e2e.md) now covers Unity macOS ARM64 Mono/IL2CPP and standard Godot macOS ARM64, plus headless Godot Windows ARM64. Unity's shared libraries execute in the engine; macOS IL2CPP uses an in-process native process library. Godot uses GDScript and OS facilities. No additional AI-front runtime or test-app server is required. Native account adapters, Windows Unity players/IL2CPP, Linux and other targets still need independent qualification.

Record each tested OS/version, OS architecture, adapter/client version and shell. Distinguish native ARM64 clients, x64 clients under Windows emulation and native Windows x64 systems. Windows ARM64 VM evidence does not qualify Windows x64, Linux, a mobile device or engine integrations.

Qualify first use, installation, owner sign-in, rediscovery after terminal restart, quoted custom paths, missing/deleted executables, conversation/draft preservation, cancellation, recovery and keyboard access in the actual execution environment. Review desktop and narrow layouts. Keep build results, offline acceptance, native setup checks, live account inference and distribution approval separate.

The [Windows VM guide](../testing/windows-vm.md) prepares a local ARM64 qualification environment. It is test infrastructure, not a production dependency.
