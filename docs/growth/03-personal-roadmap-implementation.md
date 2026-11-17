# Personal roadmap implementation

This increment supplies the self-tracked part of [roadmap planning](02-development.md#roadmap-planning-and-agreement).
A linked employee can select a published target profile, record a sourced provisional baseline,
plan objectives and deadlines, and retain dated progress notes and evidence. The separate
[objective-review increment](03-objective-review-implementation.md) adds human agreement and completion acceptance;
independent historical baseline confirmation and experience conversion remain subsequent
work. The [mentoring increment](03-mentoring-implementation.md) adds scoped shared readership. Self-completion does not create accepted coverage or a
confirmed Personnel skill level.

## Ownership and admission

Growth owns `roadmaps` and `roadmap_objectives`, their state transitions, reference validation,
audit snapshots and the `/growth/me/roadmap` shortcut/objective operations plus `/growth/me/roadmaps` collection and identity-based writes. Personnel supplies a minimal current
person/account lookup through `IPersonnelDirectory.FindByUserAsync`; Growth does not read private
Personnel tables or expose contact/HR fields. The roadmap belongs to the Personnel person rather
than to the account that happened to create it.

Every operation requires `growth.roadmap.manage-own`, active organization admission and a current
trusted link to an applied Personnel profile. The API derives the person from the human actor;
it accepts no person or owner override. A changed link or revoked permission affects subsequent
operations immediately. Technical administration and framework permissions grant no personal
roadmap access. Own-roadmap operations supply no other-person reads or assignment authority; those use the
separate [mentoring contracts](03-mentoring-implementation.md).

The scoped framework endpoints expose only published skills/profiles to an admitted roadmap owner.
Employees do not need catalogue-maintenance permission or access to framework drafts to plan their
work. Catalogue publication and private roadmap authority remain independent.

The same admission protects a skill's published-revision-number list. Revision selection uses
that narrow endpoint rather than requiring catalogue access or accepting an arbitrary number.
Draft numbers and other-organization definitions are excluded; exact retained publications remain
readable. Skill/profile lookup windows support server paging, including continued browsing beyond
the first page, with distinct loading/failure/empty presentation.

## Lifecycle and pinned sources

A person can retain several roadmaps within an organization, with at most one active. The root
stores its title, Active/Closed state, creation and closure timestamps; a PostgreSQL partial unique
index enforces the active constraint. Creation is explicit; reads do not create data. `My roadmap`
resolves the active record and then pins its ID in the URL. The ordinary owner/shared workspace
opens any retained roadmap by identity. Roadmap history is a paged list of records, independently
of the per-record audit trail labeled Change history.

Closing retains unfinished objectives and all evidence/review records without copying or moving
them. Closed roadmap, objective and assessment writes conflict. Pending agreement or completion
requests prevent closure, so a submission cannot be stranded while awaiting a decision. Closure,
plan/objective edits and review transitions acquire the roadmap lock before any objective lock.
Fresh state under that lock prevents a competing write from crossing closure. Plan saves and
objective creation explicitly identify their roadmap; a delayed request cannot target a different
active record after a new plan starts. Exact own/shared history reads recheck person ownership or
current assignment. Mentor/reader assignments remain person-scoped across retained plans.

The plan can name an exact target-profile revision and optional focus-period dates,
a planning hint for the next review, and notes. These dates do not initiate or schedule a PPR.
Changing the target profile does not rewrite existing objectives or baseline mappings.

Each baseline identifies a published skill revision and level, previous assessment date, source
and qualifications. It is provisional planning information. Replacing a current entry retains
its earlier source in attributable audit history; no point findings, assessor decisions or native
historical review are invented. Confirmation and Personnel recognition require later independent
business operations.

Objectives have independent versions, so changing the overall plan does not stale an objective.
A custom objective can omit skill links; otherwise it can reference levels or individual points
across several published skill revisions. Several objectives can reference the same point. Explicit
references remain pinned when definitions or classification change. The skill filter gathers
linked objectives without copying their notes into separate boards. The requirement view shows
cumulative lower-level expectations, stated exceptions and optional XP thresholds as definition
context, without calculating earned XP or declaring proficiency.

## Progress and completion

Editable objectives retain planned activities, evidence expectations, an optional deadline and
ordered dated progress entries. Evidence includes supplied text and optional HTTP/HTTPS external
references. Umbrine stores reference URLs without fetching or claiming to have inspected them;
pasted evidence remains available with its saved version. File attachment infrastructure is not
introduced by this increment.

The self-tracking states are Planned, In progress, Self-completed and Cancelled. Self-completion
requires a title, activities and an explicit description of the claimed result. It freezes the
current objective content until explicit reopening. Cancellation records a reason without claiming
completion. Reopening retains the earlier outcome, notes and evidence in immutable audit history.
These operations act only on self-tracked work; the separate human-agreement and completion-claim
workflow now uses the [objective-review contracts](03-objective-review-implementation.md). Accepted work has a separate Accepted state and cannot use the self-tracking reopen operation. Agreed work also cannot use unilateral self-tracking cancellation.

Accepted writes commit their business change and full audit snapshot in one transaction. Tenant
filters and save guards cover both roots; runtime history privileges remain append-only. Native
EF complex JSON mapping owns the structured plan and objective content. Optimistic conflicts and
validation failures leave earlier saved work intact. The portal uses the shared record editor to
preserve newer edits during autosave, with explicit retry/reload and unsaved-navigation protection.

## Portal and verification

Growth opens **My roadmap**, with framework maintenance available through the same navigation
menu. Organization/account loading stays in the shared portal shell; Growth's shared access client
is consumed by both framework and roadmap views. Business forms use TanStack Form; objective
collections use TanStack Table with server-side paging and skill/state filtering. Historical
snapshots render retained business text and reference context rather than arbitrary JSON.

The roadmap uses Overview, Objectives, Starting levels, Plan, Participants and Change history tabs. Mounted tab panels retain in-progress form state. Development focus starts/ends
bound the optional work window; Expected next review is an independent reminder. These labels
and their help text distinguish planning from scheduling a formal PPR.

The selected section is validated URL state. Objective links explicitly retain the Objectives
section, and Back/Forward updates the controlled selection without remounting the plan editor.
Cards/table use the shared exclusive view-mode group.

The overview compares target levels with explicitly mapped provisional baselines. Missing
baselines, changed rubric revisions, unknown level keys and higher levels that exclude lower
expectations remain visible as needing comparison. An ordinal level difference is a planning
indicator, not accepted coverage. Requirement details open over the table in a shared Sheet.
Published-only target selection explains why incomplete draft profiles cannot yet be selected;
framework readers can open the catalogue without exposing drafts to other roadmap owners.

Objectives default to a paged card backlog with a table alternative, server totals by state,
state/skill filters and overdue indicators. Both views open the same contextual editor through
an objective query parameter, preserving reload, direct links and browser navigation. The
editor separates details, linked requirements, progress/evidence and history into tabs.
Provisional starting levels (the stored baseline mappings) use a compact table with add/edit in a side panel. Shared dismissal and native
navigation guards protect unsaved work. Tags use the same panel pattern. Full framework and
Hiring assistant workspaces retain their main-page editors where the surrounding context is
needed.

Shared selection fields across the customer portals use the Base UI Combobox: type directly
into the selection field to narrow choices. Remote record lookups debounce search while typed
text stays immediate, preserve a selected record outside the current result window and only
change business values when an option is chosen. Clearing a query does not reset an enum or
commit a free-text value. The organization switcher follows the same interaction. Collection
search fields remain dedicated filters of their tables.

`GrowthRoadmapTests` exercises admission, missing/changed trusted links, published-only contextual
reads, revision pinning, independent versions, self-completion/reopening/cancellation, private
ownership, stale/invalid operations, JSON-backed skill filtering, audit rollback and HTTP/CSRF
admission. The original `GrowthFrameworkTests` remain regression coverage. Browser journeys cover
personal planning, closing/starting roadmaps, retained history and existing framework navigation. These are verification paths; real-world
acceptance and the full employee–mentor/PPR journeys remain outstanding.

[Planning assistance](03-planning-assistance-implementation.md) now adds provisional baseline and selected-gap objective drafts, and new roadmaps copy current approved standing with provenance. [Native PPR](03-performance-reviews-implementation.md) supplies the separate skill-confirmation workflow.
