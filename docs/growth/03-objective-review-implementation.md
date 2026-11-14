# Objective agreement and completion review

Growth's manual employee–approver loop adds explicit agreement, completion submissions,
partial findings, return/resubmission and acceptance to the existing roadmap. Coordinators
designate an independent approver for each objective. An unchanged pending submission can
be handed over without repeating agreement or employee submission.

This is the manual foundation of the [development journey](02-first-internal-journey.md),
not its complete release boundary. Joint cancellation, reopening accepted work, baseline
confirmation, Personnel current-level projection, PPR, Growth assistants and cross-module
inbox/notification/reminder integration remain subsequent work.

## Responsibility and authorization

`growth.mentoring.coordinate` manages objective approvers. Coordination responses contain
objective references, assignment versions, approver identity/readiness and process status,
without objective titles, notes, claims or evidence. The employee can copy the objective
reference from Assessment to identify the record for a coordinator.

The independent approver needs an active organization account linked to an applied Personnel
person, the exact objective designation and `growth.objective.approve-assigned`. Being a
mentor is optional. Designation retains both account and person identities, so relinking
does not transfer authority. Technical administration, a job title and roadmap readership
do not grant approval authority.

`IBusinessResponsibilityReadiness` is an Access-owned module lookup for the selected
recipient's effective capability in the admitted organization. It checks direct grants and
active role contributions without exposing grant/role details or an HTTP endpoint. Growth
authorizes its business operation before invoking it. An initial assignment can precede its
grant; agreement requests, submissions and pending-work handovers require a ready recipient.
Removal can leave pending work unassigned for explicit coordinator resolution.

Own operations use the existing current-person admission. Assigned reads expose only the
objective, retained inputs/findings, its change history and exact referenced published skill
revisions. They do not query the whole roadmap or expose starting levels, other objectives,
private historical assessment sources, HR data or assistant conversations. Current and
retained references remain readable after framework archival. Saved review records are also
readable through existing mentor/reader admission, without decision commands.

## Persistence and concurrent changes

Growth owns three tenant-scoped tables:

| Table | Meaning |
| --- | --- |
| `objective_reviews` | Current responsibility, independent assignment version, agreement/submission references and review state. |
| `objective_claim_drafts` | Independently versioned completion description and selected saved progress keys. |
| `objective_review_records` | Append-only typed agreement requests/decisions and completion submissions/decisions with immutable JSON inputs and attribution. |

Records are domain sources rather than reconstructions from audit history. EF guards reject
changes/deletions to submitted records, and the customer database role receives only SELECT
and INSERT on their table. Accepted changes and audit commit in the same transaction.

Objective writes and review transitions acquire a tenant-qualified PostgreSQL objective row
lock and materialize the objective afresh before checking observed versions. Ordinary draft
autosave and assignment use their own versions; review transitions also carry the review
version, and decisions carry the observed assignment version and exact submitted source.
Competing resubmission, decision, scope change and handover cannot silently overwrite one
another. Expected versions are checked even for assignment no-ops. Rejected changes append
no accepted-change audit.

Changing activities, evidence expectations or explicit requirements invalidates the current
agreement/completion review and retains earlier records. Title/deadline updates remain
metadata edits. Progress and evidence edits prepare future submissions while leaving submitted
snapshots intact. Adopting another rubric revision therefore requires renewed agreement.

## Agreement, claims and findings

An explicit agreement request snapshots the planned work and published requirement references.
The approver agrees or returns that request with an explanation. Saving an objective never
requests agreement. Existing self-completed work can be agreed and assessed using its retained
material; no historical agreement date is invented.

The completion editor independently autosaves a description and selected progress entries.
**Use recorded progress** can seed it from saved work and a self-reported completion description.
Explicit Submit snapshots the description, notes and supplied evidence under the current
agreement. A revised draft leaves the pending submission reviewable; explicit resubmission
replaces the pending revision while retaining earlier submissions.

The approver accepts or returns the exact latest submission with an explanation. Findings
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
| `IObjectiveApprovers` | Coordination metadata and per-objective designation/handover. |
| `IMyObjectiveReviews` | Current employee's review reads, agreement request, claim draft and submission. |
| `IAssignedObjectiveReviews` | Designated objective/context/history reads and agreement/completion decisions. |
| `ISharedObjectiveReviews` | Applied review reads through existing whole-roadmap participant admission. |
| `IMyObjectiveReviewWork` | Current assigned reviews and the employee's returned work, filtered before search/count/paging. |

Thin organization/CSRF-protected endpoints compose those contracts. **Mentoring → Objective
approvers** manages responsibilities in the existing side panel. **My reviews** links to a
specialist objective panel or the employee's returned work. This Growth collection derives
current work from business state; it is not a second mutable task engine or the Employee inbox.

`ObjectiveWorkspace` supplies the same details, requirements, progress, Assessment and history
tabs for employees, readers and approvers. Source-specific transport and cache keys preserve
their authorization boundaries. Employee mutations mount only in the owner adapter, while
specialist decisions have their own scoped adapter. Self-tracking commands stay in Progress;
Assessment contains the distinctly labeled completion claim and human review commands.
Assessment distinguishes current draft work from submitted
snapshots; stale reviewer text is preserved and requires deliberate reload. Refused scoped
reads hide content and cancel/remove cached sources, including when a designation is removed.
Refreshing an assessment also refreshes its objective state and backlog counts. If acceptance
wins while the employee has unsent edits or an in-flight draft save, those edits remain visible
for deliberate reload/discard without changing the accepted submission.

Roadmap closure requires pending agreement/completion requests to be resolved first. Closed plans
retain submissions, findings and designation history for authorized readers, but accept no new
objective or assessment writes. Closed returned work no longer signals an action to complete;
assignment coordination lists objectives from active plans. Review links pin their original roadmap.

Business forms use TanStack Form and shared autosave, Combobox, Checkbox, collection, command,
feedback and unsaved-navigation components. Backlog cards/table distinguish self-tracking and
review status; Accepted has its own count/filter. No Growth workflow behavior enters the
generic shared UI package.

`GrowthObjectiveReviewTests` exercises retained evidence/findings, scope invalidation,
handover, capability readiness/revocation, independent authority, tenant/CSRF boundaries,
concurrent resubmission/decision and audit rollback. The browser journey covers coordinator,
employee and specialist operation of the shared desktop/mobile panels. Complete DEV journey
acceptance includes the [objective assistant](03-objective-assistance-implementation.md); delivery, later-review integration and browser acceptance remain open.
