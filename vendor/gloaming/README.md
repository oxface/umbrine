# Retained Gloaming delivery

The versioned directory contains the exact upstream NuGet archives and delivery manifest for
`1.0.0-local.1793290091091.g33d5e5a9`. They are retained here so local and CI locked restores do
not depend on a sibling checkout, an unpublished Git commit or reproducible repacking.

Run `pnpm prepare:gloaming` to verify the pinned manifest and all 29 archive SHA256 hashes.
`NuGet.Config` maps `Gloaming.*` to this feed; nuget.org supplies third-party dependencies.
Never normalize, overwrite or repack these archives under the same version.

Reviewed Gloaming checkpoint: `fd32a65e11bc1f4190d6f54d2102a78916ac515d`.
The manifest records earlier package-time inputs; the reviewed source differs only by disclosed
formatting and a test-observation correction. Absolute paths in upstream metadata identify its
original evidence locations, not runtime requirements. Source and review snapshots remain in
the original delivery artifact; they are not compiled by Umbrine.

See [package distribution](../../docs/architecture/implementation/03-foundation-implementation.md#package-distribution-and-ci)
and the [delivery review](../../docs/handoffs/2026-10-29-gloaming-delivery-review.md).
