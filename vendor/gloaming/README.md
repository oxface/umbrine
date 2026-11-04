# Retained Gloaming delivery

The active versioned directory contains the exact upstream NuGet archives and delivery manifest for
`1.0.0-local.1793799717115.g3b793e78`. Earlier deliveries remain retained. Local and CI locked
restores do not depend on a sibling checkout, an unpublished Git commit or repacking.

Run `pnpm prepare:gloaming` to verify the pinned manifest and all 29 archive SHA256 hashes.
`NuGet.Config` maps `Gloaming.*` to this feed; nuget.org supplies third-party dependencies.
Never normalize, overwrite or repack these archives under the same version.

This 4 November delivery supports native relational complex values under the existing tenant
ownership guards. Its package-time source baseline is
`0a48dc9b2bafb16e229cf6912f40681ebd682ab9` plus the retained `source.patch`, with source fingerprint
`d6803acd91d75d868ccd292b5e93c53ef5d5d877c06e1935c0036794ea8c38e6`.
The change was subsequently committed as `f7a998ae352542b8cddb858e7a167178e0e4acd2`;
the retained patch passes reverse application checks against that merged source. The package
version predates that commit and must not be repacked to change its provenance.

The bundle retains upstream `manifest.json`, `proof-results.json`, `source.patch` and `audit.md`.
Absolute paths in upstream metadata identify original evidence locations, not runtime requirements.
The audit separates supported value shapes, native EF limits and deliberately excluded entity graphs.
Umbrine's verification and cleanup dispositions belong to the
[relational implementation](../../docs/hiring/03-relational-business-state.md).

See [package distribution](../../docs/architecture/implementation/03-foundation-implementation.md#package-distribution-and-ci)
and the [delivery review](../../docs/handoffs/2026-10-29-gloaming-delivery-review.md).
