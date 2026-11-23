# Unreal native candidate

The source plugin in [GameChat](GameChat/) predates the [AI-front specification](../../docs/spec/README.md). Its consent/schema-review UI is legacy and has not been compiled or runtime-qualified here. Unreal investigation is now active; no current frontend or provider support is claimed.

Use the [macOS preflight runner](preflight-macos.sh) with an explicitly supplied engine root. It checks prerequisites or invokes Epic's BuildPlugin into fresh isolated output; it never reuses existing output. See the [native decision, evidence and import guide](../../docs/engines/unreal.md) for exact gaps and the owner-controlled engine prerequisite. Compilation/package generation does not qualify native UI or provider integration.
