# Roadmaps and objective review implementation

Growth owns personal roadmaps, self-tracking, objective agreement and human completion review.
[Development rules](02-development.md) own their business meanings; [first-use scope](02-first-use-scope.md)
retains the acceptance cases and remaining release dependencies. [Mentoring](03-mentoring-implementation.md)
owns person-wide readership; roadmap assessor assignments below grant authority only within one plan.
Self-completion and objective acceptance create no confirmed Personnel skill level; that requires
the separate [native PPR workflow](03-performance-reviews-implementation.md).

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
of the per-record audit trail labeled Change history. Change history pages carry only action,
actor and time; each roadmap or objective snapshot is read on expand from
`.../history/{entryId}` behind the same own, shared or assigned-reviewer admission as its page.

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

A baseline copied from approved standing carries server-owned attribution: its review, approval
date, fixed source label and notes. A save accepts such an entry only when it exactly equals an
entry already stored on the roadmap or one in the current approved standing, so the owner can keep
or remove it, or replace it with a provisional entry, but cannot change its attribution. Assistant
applies use the same save rule. Views render approved entries from the review reference and date
rather than stored text, and label owner-written sources as self-reported.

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
pasted evidence remains available with its saved version. File attachments require separate storage, format and limit design.

The self-tracking states are Planned, In progress, Self-completed and Cancelled. Self-completion
requires a title, activities and an explicit description of the claimed result. It freezes the
current objective content until explicit reopening. Cancellation records a reason without claiming
completion. Reopening retains the earlier outcome, notes and evidence in immutable audit history.
These operations act only on self-tracked work; the human-agreement and completion-claim workflow uses the contracts below. Accepted work has a separate Accepted state and cannot use the self-tracking reopen operation. Agreed work also cannot use unilateral self-tracking cancellation.

Accepted writes commit their business change and full audit snapshot in one transaction. Tenant
filters and save guards cover both roots; runtime history privileges remain append-only. Native
EF complex JSON mapping owns the structured plan and objective content. Optimistic conflicts and
validation failures leave earlier saved work intact. The portal uses the shared record editor to
preserve newer edits during autosave, with explicit retry/reload and unsaved-navigation protection.

## Roadmap workspace and verification

Growth opens **My roadmap**, with framework maintenance available through the same navigation
menu. Organization/account loading stays in the shared portal shell; Growth's shared access client
is consumed by both framework and roadmap views. Business forms use TanStack Form; objective
collections use TanStack Table with server-side paging and skill/state filtering. Historical
snapshots load one entry at a time when expanded and render retained business text and reference
context rather than arbitrary JSON.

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
Provisional starting levels (the stored baseline mappings) use a compact table with add/edit in a side panel; self-reported source text is labelled as such. Replacing an approved row opens an empty date, source and notes, so the provisional entry never inherits the approval date or text. Shared dismissal and native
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
admission. Browser journeys cover
personal planning, closing/starting roadmaps, retained history and existing framework navigation. These are verification paths; real-world
acceptance and the full employee–mentor/PPR journeys remain outstanding.

[Planning assistance](03-assistance-implementation.md#planning-and-skill-drafts) supplies provisional baseline and selected-gap objective drafts. New roadmaps copy current approved standing with provenance.

## Roadmap assessor authority

`growth.mentoring.coordinate` manages roadmap assessors. Coordination responses contain roadmap dates/state, assessor count, pending-review count, assignment-set version and assessor identity/readiness. They exclude roadmap titles, objectives, claims, notes and evidence. The employee and admitted assessors use objective titles directly; no technical-reference exchange is required.

Each independent assessor needs an active organization account linked to an applied Personnel person, an explicit assignment to the particular roadmap and `growth.objective.approve-assigned`. The coordinator can add only ready assessors. Live account/person identities remain part of every admission; relinking does not transfer authority. Being a mentor is optional. Mentoring and reader relationships remain person-wide and require `growth.roadmap.view-assigned`.

`IBusinessResponsibilityReadiness` supplies the Access-owned live recipient-capability lookup. An unavailable assessor remains visible as not ready; permission or membership revocation removes their authority immediately. Removal/replacement retains existing agreements and submissions. A new roadmap starts without assessors; older objective-only designations are never promoted to whole-roadmap authority.

Assessor reads expose the assigned roadmap's ordinary saved content, objective/review history and current or retained referenced definitions. Shared roadmap discovery, history counts and definition references are filtered to admitted roadmaps. Mentors/readers retain person-wide history access through their separate relationship. Neither route exposes private assistant dialogue, external historical assessment documents or HR/formal-review feedback.

The shared workspace reads (`ISharedRoadmaps.GetAsync` and `GetRoadmapAsync`) attach the person-wide mentor/reader roster only when the caller currently holds a person-wide relationship: a matching mentor/reader assignment plus `growth.roadmap.view-assigned`. A caller admitted only through a roadmap assessor assignment receives an empty roster and sees the plan's participants through `IRoadmapAssessorReadership`; holding both relationships keeps the roster. The shared view omits the empty roster rather than reporting that no mentors or readers exist.

## Persistence and concurrent changes

Growth owns these tenant-scoped tables:

| Table | Meaning |
| --- | --- |
| `objective_reviews` | Agreement/submission references and review state; prior designation columns remain retained metadata with no live authority. |
| `roadmap_assessor_sets` | Independently versioned assessor set for one roadmap. |
| `roadmap_assessors` | Explicit account/person identities admitted to that roadmap. |
| `objective_claim_drafts` | Independently versioned completion description and selected saved progress keys. |
| `objective_review_records` | Append-only typed agreement requests/decisions and completion submissions/decisions with immutable JSON inputs and attribution. |

Records are domain sources rather than reconstructions from audit history. EF guards reject
changes/deletions to submitted records, and the customer database role receives only SELECT
and INSERT on their table. Accepted changes and audit commit in the same transaction.

Objective writes and review transitions acquire a tenant-qualified PostgreSQL objective row
lock and materialize the objective afresh before checking observed versions. Ordinary draft
autosave and roadmap assignment use their own versions. Assignment changes acquire the same roadmap lock as objective writes and closure; objective locks always follow the roadmap lock. Review transitions carry the review version; decisions additionally carry the observed roadmap-assessor-set version and exact submitted source.
Competing resubmission, decision, scope change and handover cannot silently overwrite one
another. Expected versions are checked even for assignment no-ops. Rejected changes append
no accepted-change audit.

Changing activities, evidence expectations or explicit requirements invalidates the current
agreement/completion review and retains earlier records. Title/deadline updates remain
metadata edits. Progress and evidence edits prepare future submissions while leaving submitted
snapshots intact. Adopting another rubric revision therefore requires renewed agreement.

## Agreement, claims and findings

An explicit agreement request snapshots the planned work and published requirement references.
Any eligible assigned assessor agrees or returns that request with an explanation. Saving an objective never
requests agreement. Existing self-completed work can be agreed and assessed using its retained
material; no historical agreement date is invented.

The completion editor independently autosaves a description and selected progress entries.
**Use recorded progress** can seed it from saved work and a self-reported completion description.
Explicit Submit snapshots the description, notes and supplied evidence under the current
agreement. A revised draft leaves the pending submission reviewable; explicit resubmission
replaces the pending revision while retaining earlier submissions.

The autosaved completion draft is private to the employee until submitted. Review reads
(`ISharedObjectiveReviews` and the assigned-reviewer workspace) return an empty draft with version
`0` to everyone but the roadmap's owner, even when an assessor or reader sees the rest of the
review; the owner's own read and a submitted claim, which is an immutable submission visible to
assessors and readers, are unchanged. The draft version is hidden too, so the review read does not
reveal whether the employee is editing. One disclosure remains by the employee's own choice:
`ResultsAsync` recomputes `IsOutdated` against the live draft for every reader, so an
explicitly attached Completion coverage report shows the draft description it analyzed and turns
outdated when the employee changes that draft. Reports that are not attached stay author-private.

Any eligible assigned assessor accepts or returns the exact latest submission with an explanation. Findings
independently identify a rubric point or stated custom requirement, Demonstrated/Gap/Not
assessed, explanation and evidence within that immutable submission. Whole-level links do
not manufacture point findings or confirm proficiency. Unconditional cumulative levels expose
their lower-level points for explicit findings; exceptions require explicit point links rather
than inferred equivalence. Earlier demonstrated findings can
be explicitly retained under the same agreement, preserving their original source and actor.
Earlier findings remain historical after scope changes.

Acceptance gives the objective an explicit Accepted state and freezes its content. It does
not change provisional starting levels, create a formal review or update Personnel levels.
Self-completion remains separately labeled and creates no human finding. Agreed work cannot
be unilaterally cancelled through the self-tracking endpoint.

An employee can request cancellation of previously agreed work while its roadmap is active.
The objective keeps the current request ID. Request and decision records keep the reason,
actor and timestamp in the append-only review history. The current agreement and claim remain
intact while cancellation is pending and other decisions pause. The assigned assessor acts on
the observed request and assessment and assignment versions. Reassignment gives an eligible
replacement the same request. Confirmation closes the objective and removes its pending Inbox work.
Decline or withdrawal removes the cancellation task and resumes the same prior review. A jointly
cancelled objective cannot be reopened through self-tracking.

Evidence uses the existing supplied text and optional HTTP/HTTPS references. Umbrine never
fetches those URLs or claims their content has been inspected. A finding identifies evidence
within its submitted snapshot; later entry edits cannot alter that source.

## Review contracts and workspace

| Contract | Boundary |
| --- | --- |
| `IRoadmapAssessors` | Roadmap coordination metadata and assessor assignment/removal. |
| `IRoadmapAssessorReadership` | Assessor identities through specific own/shared roadmap admission. |
| `IMyObjectiveReviews` | Current employee's review reads, agreement request, claim draft and submission. |
| `IAssignedObjectiveReviews` | Roadmap-assigned objective/context/history reads and agreement/completion decisions. |
| `ISharedObjectiveReviews` | Applied review reads through existing whole-roadmap participant admission. |
| `IMyObjectiveReviewWork` | Current assigned reviews and the employee's returned work, filtered before search/count/paging. |

Thin organization/CSRF-protected endpoints compose those contracts. **Mentoring → Manage → Roadmap
assessors** manages responsibilities in the existing side panel. **My reviews** links to an
objective detail page for assigned decisions or the employee's returned work. Child work within
an opened roadmap continues to use an overlay panel. This Growth collection derives
current work from business state; it is not a second mutable task engine or the Employee inbox.

`ObjectiveWorkspace` supplies the same details, requirements, progress, Assessment and history
tabs for employees, readers and approvers. Source-specific transport and cache keys preserve
their authorization boundaries. Employee mutations mount only in the owner adapter, while
assessor decisions use the same review form from either the shared roadmap or My reviews. Self-tracking commands stay in Progress;
Assessment contains the distinctly labeled completion claim and human review commands.
Assessment distinguishes current draft work from submitted
snapshots; stale reviewer text is preserved and requires deliberate reload. Refused scoped
reads hide content and cancel/remove cached sources, including when an assignment or permission is removed.
Refreshing an assessment also refreshes its objective state and backlog counts. If acceptance
wins while the employee has unsent edits or an in-flight draft save, those edits remain visible
for deliberate reload/discard without changing the accepted submission.

Roadmap closure requires pending agreement/completion requests to be resolved first. Closed plans
retain submissions, findings and assignment history for authorized readers, but accept no new
objective or assessment writes. Closed returned work no longer signals an action to complete;
assignment coordination lists active/closed roadmap metadata and permits changes only on active plans. Review links pin their original roadmap.

Business forms use TanStack Form and shared autosave, Combobox, Checkbox, collection, command,
feedback and unsaved-navigation components. Backlog cards/table distinguish self-tracking and
review status; Accepted has its own count/filter. No Growth workflow behavior enters the
generic shared UI package.

`GrowthObjectiveReviewTests` exercises retained evidence/findings, scope invalidation,
handover, capability readiness/revocation, independent authority, tenant/CSRF boundaries,
concurrent resubmission/decision and audit rollback. The browser journey covers coordinator,
employee and specialist operation of the shared desktop/mobile panels. Complete DEV journey
acceptance includes the [objective assistant](03-assistance-implementation.md#objective-drafting-and-claim-coverage). Native PPR
reuses permitted accepted findings; complete real-company acceptance remains open.

Module migrations own assessor tables and runtime grants. Assessor authority requires an explicit
assignment to the roadmap; retained objective-only designation metadata grants none. The first decision resolves
the pending revision for everyone; another assessor may decide a later step. Integration coverage includes
two-assessor races, cross-roadmap/tenant isolation, live revocation/relinking, assignment version conflicts,
unchanged handover sources and absence of automatic authority on a new roadmap. Real-life acceptance remains deferred until a suitable development case is available.
