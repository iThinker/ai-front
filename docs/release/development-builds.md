# Terraria development builds

Export a previously built Terraria `.tmod` offline. Supply its independently recorded SHA-256; this command verifies the artifact and its expected inventory, then writes the mod, checksum and manifest to `.local/development-builds/terraria/`:

```sh
python3 scripts/package_showcase.py --artifact .local/showcase-artifacts/GameChatTerraria.tmod --expected-sha256 <recorded-sha256>
cd .local/development-builds/terraria
shasum -a 256 -c SHA256SUMS
```

The export refuses to overwrite an existing directory. It does not rebuild the artifact or establish its source provenance. If the build's full source revision was verified, pass it with `--source-revision`; otherwise the manifest records it as unknown. The export records this value but cannot verify the claim. The supplied checksum identifies the file; it does not establish that its contents are safe or distributable.

This is a local development artifact, not an approved public distribution. Licensing, provider permission, isolation and player-funded billing remain unqualified. The exporter does not include the game, loader, provider executable, profiles, credentials or logs.

For a test, use an owned Terraria installation and the matching tModLoader version recorded in the manifest. Create a separate empty save directory and follow the [Terraria showcase instructions](../../mods/terraria/README.md), starting with the offline fixture and a new single-player world. Check panel operation, consent, context updates, revoke and cancellation using the [manual checklist](../showcase/manual-testing.md). Exporting does not establish game loading or UI behavior. Provider login or live inference requires explicit owner action and separate qualification.
