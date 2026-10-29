---
status: accepted
recorded: 2026-10-27
---
# Use public slugs while retaining stable internal identities

Use readable slugs for public organization addresses and resolve them to immutable internal IDs before establishing tenancy. Technical organization administrators may edit slugs independently of display names. Retain previous slugs as aliases reserved to that organization, including when an old alias becomes current again. Other addressable business objects should follow the same identity/address separation within their owning module's namespace and permissions.

**Rationale: explicitly agreed on 27 October 2026.** The founder prefers readable addresses and editable organization slugs with retained aliases. Stable IDs preserve record relationships, tenant isolation and attributable history through address changes. Permanently reserving old addresses costs namespace availability but prevents an existing link from later identifying another organization. Knowing either a current or historical address grants no authority.

Gloaming's existing resolver accepts this consumer mapping without a library API change. Alias redirects must remain temporary and uncached: permanently caching an old-to-new redirect could create a loop if the organization later restores the old slug. Per-object details beyond organizations remain with their slices. Current [business rules](../../platform/02-organizations-and-access.md#organization-addresses) and [implementation](../implementation/03-foundation-implementation.md#organization-address-resolution) own the operational details.
