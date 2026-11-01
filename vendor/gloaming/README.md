# Retained Gloaming delivery

The active versioned directory contains the exact upstream NuGet archives and delivery manifest for
`1.0.0-local.1793486474919.gc4525b63`. The previous delivery remains retained too. Local and CI
locked restores do not depend on a sibling checkout, an unpublished Git commit or repacking.

Run `pnpm prepare:gloaming` to verify the pinned manifest and all 29 archive SHA256 hashes.
`NuGet.Config` maps `Gloaming.*` to this feed; nuget.org supplies third-party dependencies.
Never normalize, overwrite or repack these archives under the same version.

The current source baseline is `9ea41deb47abe5baba17a45df1a69a70877eaf9d` plus the uncommitted
tenant/JSON fix; that commit alone does not contain the fix. Retained `source.json` records the
exact package-time fingerprint and per-file hashes. The delivery's `HANDOFF.md` describes its
verification and EF collection/materialization limits. Absolute paths in upstream metadata identify
original evidence locations, not runtime requirements. Source snapshots remain in the original
delivery artifact; they are not compiled by Umbrine.

See [package distribution](../../docs/architecture/implementation/03-foundation-implementation.md#package-distribution-and-ci)
and the [delivery review](../../docs/handoffs/2026-10-29-gloaming-delivery-review.md).
