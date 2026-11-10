# Qualification

Current frontend verification is documented in [AI-front testing](aifront.md): pure core tests, offline browser acceptance and a separate opt-in live path. The platform/game evidence below predates the AI-front pivot and does not qualify the new reference app.

Use [platform qualification](platform-qualification.md) for build/device evidence and [account flows](account-flows.md) for manual provider tests. A successful build, fixture test and live account test are different results; record each separately.

- Automated tests use fake providers and credentials. They can validate request construction, UI behavior, cancellation, consent and local credential handling without spending AI usage.
- Manual provider tests need the owner's account, supported region/plan and explicit usage authorization. Test only the modes documented for that [provider](../providers/README.md).
- Real-device qualification is required for every advertised platform. A cross-compiled player alone is insufficient.
- GitHub cross-OS tests are prepared for manual dispatch only; they have not run. Confirm Actions permissions and included-minute/billing limits first.

Release approval is tracked in the [Asset Store acceptance plan](../release/asset-store.md).
