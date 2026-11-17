# Objective agreement and completion review

Growth's manual employee–approver loop adds explicit agreement, completion submissions,
partial findings, return/resubmission and acceptance to the existing roadmap. Coordinators
assign independent assessors once for a particular roadmap. Any one eligible assessor can decide. An unchanged pending submission can
be handed over without repeating agreement or employee submission.

This is the manual foundation of the [development journey](02-first-internal-journey.md),
not its complete release boundary. [Native PPR](03-performance-reviews-implementation.md) supplies
formal review and Personnel current-level projection. Joint cancellation, reopening accepted work,
independent historical baseline confirmation and cross-module inbox/notification/reminder
integration remain subsequent work.

## Responsibility and authorization

`growth.mentoring.coordinate` manages roadmap assessors. Coordination responses contain roadmap dates/state, assessor count, pending-review count, assignment-set version and assessor identity/readiness. They exclude roadmap titles, objectives, claims, notes and evidence. The employee and admitted assessors use objective titles directly; no technical-reference exchange is required.

Each independent assessor needs an active organization account linked to an applied Personnel person, an explicit assignment to the particular roadmap and `growth.objective.approve-assigned`. The coordinator can add only ready assessors. Live account/person identities remain part of every admission; relinking does not transfer authority. Being a mentor is optional. Mentoring and reader relationships remain person-wide and require `growth.roadmap.view-assigned`.

`IBusinessResponsibilityReadiness` supplies the Access-owned live recipient-capability lookup. An unavailable assessor remains visible as not ready; permission or membership revocation removes their authority immediately. Removal/replacement retains existing agreements and submissions. A new roadmap starts without assessors; older objective-only designations are never promoted to whole-roadmap authority.

Assessor reads expose the assigned roadmap's ordinary saved content, objective/review history and current or retained referenced definitions. Shared roadmap discovery, history counts and definition references are filtered to admitted roadmaps. Mentors/readers retain person-wide history access through their separate relationship. Neither route exposes private assistant dialogue, external historical assessment documents or HR/formal-review feedback.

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
be unilaterally cancelled through the older self-tracking endpoint; joint cancellation awaits
its separate initiation/confirmation policy and implementation.

Evidence uses the existing supplied text and optional HTTP/HTTPS references. Umbrine never
fetches those URLs or claims their content has been inspected. A finding identifies evidence
within its submitted snapshot; later entry edits cannot alter that source.

## Contracts and portal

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
acceptance includes the [objective assistant](03-objective-assistance-implementation.md). Native PPR
reuses permitted accepted findings; complete real-company acceptance remains open.

The additive `RoadmapAssessors` migration creates the assignment tables and runtime grants without
rewriting or deleting earlier review records, decisions, prior designation metadata or developer data.
An organization must explicitly assign assessors to its existing roadmaps. The first decision resolves
the pending revision for everyone; another assessor may decide a later step. Integration coverage includes
two-assessor races, cross-roadmap/tenant isolation, live revocation/relinking, assignment version conflicts,
unchanged handover sources and absence of automatic authority on a new roadmap. Hosted browser acceptance
remains pending.
