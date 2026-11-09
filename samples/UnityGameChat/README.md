# Unity in-game chat sample

Open this project in Unity 6000.6 or later and run the demo scene. The in-game panel uses an **offline fixture**, not a real AI provider. Advance the checkpoint and opt in to share the current JSON snapshot and guidance. No inference or sign-in occurs.

For an integration, add `InGameChatPanel`, inject an `IProviderSession`, and supply bounded JSON on `Chat.SnapshotRequested` (opening, review, and before consented sends) and when state changes while consent is active. Value-only updates retain consent; field/type or guidance changes require renewed consent. Consent defaults off; the panel passes context and guidance only after opt-in. A production provider session and its authorized personal-account flow must be supplied separately. No provider implementation or commercial entitlement is included.

The older companion launcher remains a prototype and is not required for this sample.
