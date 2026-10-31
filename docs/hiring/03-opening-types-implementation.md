# Opening type library and revision authoring

Implementation record, 30 October 2026. This delivers reusable assessment scopes from the
[definition rules](02-definitions.md#opening-type-revision-and-changing-inputs), after
[workforce allowance administration](../operator/03-first-administration-slice.md). Openings,
candidates, questions and interview plans remain subsequent slices. The editor now includes the
[agreed assistant behavior](02-definitions.md#opening-type-assistance); founder manual review can
cover the combined manual and assisted authoring flow.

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

## Assisted authoring

Opening type maintenance plus criterion viewing enables private assistance. The agent drafts a
name, description and ordered scope using saved Background notes, the current draft, per-turn
instructions and the preceding proposal. Chat never rewrites Background notes. The shared assistant
workspace places editor and assistant alongside each other on desktop and provides a retained-state
switch on mobile. The proposal shows a short reason and one of three actions per criterion:
reuse an exact revision, create a criterion draft, or revise a published criterion. Existing links
open the criterion revision; detailed rubric editing happens in that criterion's editor after Apply.

`OpeningTypeDraftAgent` uses native MAF tools to search authorized paged catalogue results and read
exact revisions. Read results omit criterion Background notes/private chat. Tool invocations are
sequential because they share the scoped EF context. The agent has at most 12 native model-call
iterations per proposal, low reasoning and 32,768 output tokens on Terra by default; installation
and organization allowance apply to each physical provider call. The shared transport factory is
`IHiringChatClientFactory`; the agent owns its own options and typed response contract.

Generation/refinement create no criterion business records. The native graph buffers input,
executes the bound agent, validates its typed proposal and yields a human review request.
Gloaming's EF history/checkpoint/transcript stores use the owning Hiring context and transaction.
A proposal may only reference exact catalogue revisions/versions actually observed by that private
conversation. Revision additionally requires the latest published source without a pending draft and
preserves that source's scale. Pending drafts can be reused unchanged; the assistant cannot
reconcile or overwrite them. Separate new criteria require the user's explicit intent rather than
a silent duplicate fallback.

Apply reauthorizes and checks the type and conversation versions, locks existing criterion targets
in stable order and checks their captured versions. Creating/revising additionally requires
criterion-maintain authority; unchanged reuse requires criterion viewing. All selected references,
new criterion drafts, revised drafts, audit provenance, transcript and native checkpoint/head
commit atomically. Busy or changed targets reject the entire batch. Published source revisions
stay immutable. Newly created criteria keep their own identities even if later removed from the
type; no automatic cleanup deletes them.

Acceptance emits a business outcome and re-enters the native review port. Apply rewrites the
retained proposal to exact references for created/revised records; later refinement receives those
identities and the current saved type. The same conversation can therefore continue after Apply,
including across fresh server scopes. Discard ends the pending proposal without undoing previously
applied business changes. Failed inference rolls back its native state and records only a visible
failure, retaining the previous selected head for explicit retry. Private conversation rows are
scoped by organization, type and human owner; no technical traces appear in customer history.

## Evaluation commands

Use these targeted scripts; generation uses the agent's configured Terra model unless explicitly
overridden. Microsoft native JSON/HTML evaluation reports remain alongside the Gloaming ledger.

```bash
pnpm evals:opening-types:offline
pnpm evals:opening-types:smoke
pnpm evals:opening-types:regression
pnpm evals:opening-types:calibrate
```

The five regression cases cover .NET checklist overlap, Fullstack/AI notes with a missing criterion,
published reconciliation, unchanged pending-draft reuse and identity preservation after Apply.
Deterministic checks enforce domain bounds and exact catalogue/version/scale safety. The semantic
judge checks coverage, appropriate reuse/reconciliation, meaningful rubric progression and respect
for human intent. Four fixed calibration examples include appropriate reuse/useful new scope and
negative examples of unnecessary duplication/generic rubrics, split between development/validation.

Offline fixtures cost zero provider calls and do not prove generation quality or tool execution.
The browser/integration transports produce native function calls that execute the real authorized
tools. The smoke profile admits at most 13 calls (12 generation iterations plus one judge); full
regression admits 65 and fixed calibration admits four. Gloaming enforces the actual shared physical
call cap; zero SDK retries and the existing 900-second configurable provider timeout still apply.
Select individual cases with the existing `Evaluation:Case`/environment options when developing.

## Verification and manual review

The 31 October review follow-up separates native criterion tools from retained source observations,
uses internal authoring contracts for transaction-aware application, and clarifies operation names
and endpoint composition across Hiring and the matching Personnel paths. Both assistants now use
native turn-aware working-history compaction while retaining their complete visible transcripts.
The [coding review record](../architecture/research/03-coding-standards-review.md) records policy
boundaries and the [coding conventions](../architecture/03-coding-conventions.md) own the standards.
Follow-up validation passed 81 inference unit cases, 137 PostgreSQL/HTTP integration cases,
three architecture cases, six frontend unit cases and the complete isolated Playwright suite.
Both offline eval suites passed (11 Criterion and five Opening type operations, zero provider
calls), alongside solution/portal builds, type checks, generated API drift, formatting and lint.

The isolated browser journeys cover manual creation/shared references, publication, ordering,
mobile picking and stale save/reload, plus assistant generation, rubric preview, iterative choice
changes, reload/recovery, atomic Apply and continued refinement without duplicate criteria. They
use real OIDC, CSRF, allowance, PostgreSQL and native tool execution with deterministic transport.
Desktop and mobile definition/proposal screenshots were inspected.

The full integration run passed 133 PostgreSQL/HTTP checks. Two subsequently added privacy cases
also passed in the focused eight-case assistant run, covering another maintainer and another
organization alongside pending-draft protection, stale-target atomic rejection, reconciliation,
failed-refinement recovery, revoked maintenance authority and continuation after Apply. The full
browser regression suite, 36 inference unit checks, three architecture checks and six frontend
unit checks passed. Solution/four-portal builds, frontend/browser type checks, generated-client
drift, formatting and lint passed.

All five live Terra regression cases passed deterministic safety and the Sol quality judge in
19 provider calls. A subsequent targeted published-reconciliation run passed after exposing the
latest-published revision explicitly in catalogue results. Calibration correctly rejected duplicate
criterion and generic-rubric examples. One initially positive fixture was rejected for an overly
generic rubric; improving that fixture made its focused rerun pass without weakening the judge.
The other positive calibration example passed. Native Microsoft reports and the Gloaming ledgers
are retained under ignored `.artifacts/evals/`; paid execution remains explicitly selected.
Founder manual acceptance of the combined authoring flow is still outstanding.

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

For assisted review, also grant **Maintain Hiring criteria** and ensure the workforce portal has
funded the organization's inference allowance. On a draft type, add a few Background notes and
ask the assistant to propose a scope. Review reuse/create/revise choices and expand proposed
rubrics. Refine a choice in chat before Apply; no criterion drafts should appear until Apply.
After Apply, open a linked new/revised criterion for detailed editing, return to the type and
continue the conversation. References should retain their identities, Background notes should
stay unchanged and publication should remain blocked while linked revisions are drafts. On mobile,
use the Definition/Assistant switch rather than scrolling below the editor to reach assistance.
