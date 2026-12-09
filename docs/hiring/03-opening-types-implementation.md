# Opening type library and revision authoring

Reusable Opening types select criterion revisions, including draft dependencies, with explicit
publication and assisted authoring. [Definitions](02-definitions.md) own their business meaning.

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
selection and excludes already selected criteria. It pages through 25 matches at a time, supports
loading more and skips pages containing only selected entries. Empty results distinguish no
matches from matching criteria already included; a library link leads to ordinary criterion
creation/editing. Scope rows expose draft/publication status, exact
revision, rubric preview, revision selection, removal and move-up/down commands on desktop/mobile.
The ordered scope is a shared table with selected-reference detail; adding opens a bounded panel.
These surfaces retain the same owning draft and exact reference commands. Record sections use
controlled URL state, with stable record keys across section changes.
Linked draft previews refresh periodically; publication rechecks their actual state server-side.
The type displays dependency blockers and links back to the relevant criterion editors.
Draft links open the main criterion editor; published links retain their exact revision page.
Direct draft-revision URLs also lead to the current editor after checking publication state.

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
reuse an exact revision, create a criterion draft, or revise an existing criterion. Pending draft
links open the current editor and published links open their exact revision. Detailed rubric editing
happens in the individual criterion editor.
`ChangeIntent` separately identifies Extend or broader Reconcile. Extension preserves compatible
existing expectations and level meanings and names the additions in its reason. Equivalent
coverage uses plain Reuse; Create has no change intent. Both published extension and pending-draft
extension use Revise with complete proposed content. Apply creates a new revision from a published
source or saves the exact pending revision in place, retaining its Background notes. Completed
intents clear after application. Only conflicting pending-draft reconciliation retains an unchanged
Reuse action and editing-required handoff.

The conversation's server-generated `Changes` projection provides the exact observed "before"
content for the current proposal. Shared shadcn collapsibles show before/after rubrics, and a
count warns when a pending source is also referenced by other Opening types. The count is current
read-time usage; it is not a lock on future links. Historical transcript proposals retain their
original content; only the active proposal receives current usage metadata.

`OpeningTypeDraftAgent` uses native MAF tools to search authorized paged catalogue results and read
exact revisions. Read results omit criterion Background notes/private chat. Tool invocations are
sequential because they share the scoped EF context. The agent has at most 12 native model-call
iterations per proposal, then the shared graph runs at most 20 specialist Criterion drafts, so one
request makes at most 32 provider calls. The agent uses low reasoning and 32,768 output tokens on Terra by default; installation
and organization allowance apply to each physical provider call. The shared transport factory is
`IInferenceChatClients` (`CreateMetered` for feature code); the agent owns its own options and typed response contract.

Generation/refinement create no criterion business records. The native graph buffers input,
executes the planner and shared Criterion graph steps, assembles its typed proposal and yields a human review request.
Gloaming's EF history/checkpoint/transcript stores use the owning Hiring context and transaction.
A proposal may only reference exact catalogue revisions/versions actually observed by that private
conversation. Revision requires either the latest published source without a pending draft, or
an observed pending source with Extend intent. Both preserve the source scale. Pending drafts can
be extended on explicit Apply; conflicting reconciliation remains in the individual editor. Separate new criteria require the user's explicit intent rather than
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
pnpm exec nx run repository:evals-offline:opening-types
pnpm exec nx run repository:evals-smoke:opening-types
pnpm exec nx run repository:evals-regression:opening-types
pnpm exec nx run repository:evals-calibrate:opening-types
```

The nine regression cases cover overlap between backend rubric topics, notes for AI-assisted
engineering with a missing criterion,
published reconciliation, unchanged pending-draft reuse, identity preservation after Apply and
preservation of detailed supplied rubric descriptions.
They also cover extension of shortened source descriptions when published or pending, and
ordinary reuse when the complete source is already represented.
Deterministic checks enforce domain bounds and exact catalogue/version/scale safety. The semantic
judge checks coverage, appropriate reuse/reconciliation, meaningful rubric progression, retention
of substantive source details and respect for human intent. Eleven fixed calibration examples include appropriate reuse/useful new scope and
negative examples of unnecessary duplication/generic rubrics, preserved versus silently summarized
source descriptions, and an explicitly requested summary, split between development/validation.
Additional controls check published extension, pending-draft extension, obsolete editing handoff and false full-match reuse.

Offline fixtures cost zero provider calls and do not prove generation quality or tool execution.
The browser/integration transports produce native function calls that execute the real authorized
tools. The smoke profile admits at most 13 calls (12 generation iterations plus one judge); full
regression admits 117 and fixed calibration admits eleven. Gloaming enforces the actual shared physical
call cap; zero SDK retries and the existing 900-second configurable provider timeout still apply.
Select individual cases with the existing `Evaluation:Case`/environment options when developing.
