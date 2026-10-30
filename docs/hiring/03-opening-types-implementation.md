# Opening type library and revision authoring

Implementation record, 30 October 2026. This delivers reusable assessment scopes from the
[definition rules](02-definitions.md#opening-type-revision-and-changing-inputs), after
[workforce allowance administration](../operator/03-first-administration-slice.md). Openings,
candidates, questions, interview plans and Opening type AI suggestions remain subsequent slices.
The [agreed assistant behavior](02-definitions.md#opening-type-assistance) selects the next
increment. Founder manual testing of the combined authoring flow follows that implementation.

## Ownership and publication

Hiring owns Opening type identities, slugs, optimistic versions, revisions and an ordered
association table referencing exact criterion revisions. Tenant-inclusive foreign keys connect
both revisions; a criterion appears at most once per type revision. Rubrics are resolved from
the criterion library rather than copied into type content. Association changes do not edit
criteria, and Opening-specific targets remain outside this increment.

A type has at most one current draft. Autosave accepts an incomplete description or empty scope;
publication requires a name, description, at least one criterion and published dependencies.
A linked draft remains live until its criterion is published. Publication stabilizes that same
reference; publishing a newer criterion revision does not move existing links. Maintainers
explicitly select another revision when desired. Starting a new type revision copies the fields
and associations while preserving the exact references.

Aggregate operations enforce transitions. Both EF save paths reject changes to already published
type revisions, and insertion/modification/deletion of their associations, including when the
parent is not tracked. Association removals are allowed only for drafts through normal operations.
The module's additive migration and runtime grants require no new host or database login.
No developer records are reset or backfilled.

Version checks protect draft saves, publication and revision creation. Business changes and
versioned semantic audit snapshots commit together; failed or conflicting changes append no
accepted-change history. Snapshots retain the resolved rubric content at the time of each action,
including its draft/published state, separately from the live reference. Criterion Background
notes and private conversations are not copied or exposed.

## Authority and HTTP

Hiring registers `hiring.opening-types.view` and `hiring.opening-types.maintain` with Access;
organization roles can bundle these with criterion permissions. Maintain includes type viewing
and publication, not criterion mutation. The directory needs type authority. Reading linked
rubrics, changing a linked scope and reading history additionally require criterion-view authority
(or criterion-maintain, which includes viewing). An empty type can be drafted without criterion
access, but its picker explains the missing authority. Technical administration implies none of
these business grants.

`IOpeningTypesService` owns the operations. Its queries/filters implement server-side name search,
draft/published filtering, whitelisted sorting and stable paged ordering. HTTP endpoints live under
`/api/organizations/{organizationSlug}/hiring/opening-types`; writes require the existing CSRF
boundary. Public record paths use type slugs and revision numbers. Generated OpenAPI/client types
come from the existing generation command.

## Editor and history

Opening types appear in Hiring navigation, retaining that section when switching organizations.
The library shares its table/mobile-card composition, columns/preferences and row links with
criteria. The editor uses shared Base UI fields, debounced autosave, shell feedback and the global
unsaved-change guard. Definition, History and Published revisions are separate tabs.

The criterion picker searches authorized server results with debounce, requires explicit revision
selection and excludes already selected criteria. It returns up to 25 matches and prompts the
author to refine searches with more matches. Scope rows expose draft/publication status, exact
revision, rubric preview, revision selection, removal and move-up/down commands on desktop/mobile.
Linked draft previews refresh periodically; publication rechecks their actual state server-side.
The type displays dependency blockers and links back to the relevant criterion editors.

Conflicting edits remain local until the author chooses to reload the saved version through a
confirmation dialog. History uses the shared audit renderer and paged events with attributed
snapshots. Published revisions use the shared revision table/mobile cards with publication dates,
row navigation and read-only rubric content.

## Verification and manual review

The isolated browser journey covers manual creation, shared criterion references, draft dependency
blocking, publication, ordering/removal, mobile picking, stale saves/reload, history and immutable
published revision navigation. Tests use real OIDC, CSRF, authorization and PostgreSQL; no paid
inference is needed for this slice.

Verification passed 127 PostgreSQL/HTTP integration checks (including 13 Opening type checks),
three architecture checks and all 18 browser journeys. The first browser run passed the 17 existing
journeys; the new journey passed its focused rerun after correcting a test navigation wait. Desktop
and mobile screenshots were inspected. Solution/four-portal builds, frontend/browser type checks,
generated-client drift, formatting and lint passed. Founder manual acceptance is deferred until
the Opening type assistant is implemented, as requested on 30 October.

The attempted local refresh found an older Umbrine local host occupying resource-service port
22018 while native CLI discovery/stop reported no running local host. That process and its volumes
were left untouched. Restart it through its original terminal/editor before reviewing this increment;
the new migration has been verified in disposable stacks, not yet on that existing local database.

For manual review, start the local AppHost with `pnpm dev` and add **Maintain Hiring opening types**
to your organization role alongside **View Hiring criteria** or its maintain permission. In Hiring,
open navigation → Opening types → New opening type. Select existing criteria and their revisions,
inspect/reorder their rubrics, and try publishing with a linked draft. Publish that criterion in
its own editor, then publish the type and start a new revision. Earlier published scopes should
retain their original references. Check the picker and commands at mobile width as well.
