# Native performance review implementation

Growth owns full and partial PPRs through preparation, independent assessment stages, consolidation,
final approval/closure and explicit recognized-level outcomes. Business behavior is defined in
[performance reviews](02-reviews.md); the public [Help article](../../apps/help/src/features/help/content/en/growth/performance-reviews.md)
records the user workflow. Roadmap archiving and company job assignments retain separate authority and lifecycles.

## Authority and visibility

`IPerformanceReviews` owns the application operations. Preparation and initiation require both
`growth.review.prepare` and Personnel's employee-specific responsible-HR assignment. The narrow
`IPersonnelResponsibilities` contract checks that assignment without private profile access or
requiring HR to have their own linked person. The employee uses their current trusted account link
and own-roadmap permission. Other contributors need `growth.review.contribute` and an explicit
assignment in this review. Roadmap assessor and mentor relationships grant no formal PPR authority.

The subject, identified by the current account link, never holds responsible-HR authority on their
own review, even when assigned as their own responsible HR: creation (including supporting/probation
preparation), preparation, initiation, responsibility changes, participant and scope changes,
cancellation, attendee planning and the HR review list/subject picker all deny them with the
ordinary access-denied result. Another assigned HR person acts. Request, schedule and baseline
handling already excluded the subject.

Consolidation, approval, stage return, source inclusion and cancellation have separate permissions.
Consolidator and final approver can be the same independent person with both assignments and grants.
Assigned HR, designated coordinators and the consolidator can perform scoped stage returns when
separately permitted; cancellation additionally requires current responsible-HR assignment. The
subject, identified by the current account link, never receives return authority on their own review.
Saving preparation rejects the subject as coordinator; initiation and responsibility changes also
reject them as consolidator or approver (`growth.review.independent-reviewers-required`). A subject
left as coordinator by a later relink is ignored for returns.
Membership, account links, assignments and grants are checked on every operation.

Each read assembles a filtered contract. Private drafts are returned only to their author. A stage
retains the exact IDs of submissions it has disclosed: returning it preserves those originals but
new peer revisions remain hidden until collection closes again. An employee sees their own work and
progress metadata before closure; other feedback and consolidation are released only at final
approval. Cancellation does not cross that release boundary. Process reasons are filtered separately
from progress metadata. Assistant inputs use the same admitted contract.

## Persistence and transitions

The Growth schema uses relational review headers, ordered stages, participant assignments, selected
skills, draft findings, consolidated findings and explicit level outcomes. Rubric/classification
snapshots, immutable submissions and source documents retain their versioned content. Submitted
records retain their own scope, so later explicit scope adoption cannot reinterpret earlier feedback.
Source documents, submissions, process records and approved level outcomes are append-only; finished
review business records are guarded against further edits.

A tenant-qualified review row lock serializes mutations. Participant draft versions are independent;
autosaves do not increment the header version. Required submissions close the current stage and
activate the next configured stage, or consolidation. A per-person transaction lock prevents two
reviews from being initiated concurrently. Multiple preparation drafts are allowed.

Review transitions compare observed header and contribution/consolidation versions. Consolidation
records an input stamp over source version and participant submissions. Source inclusion, scoped
returns, participant changes and definition adoption require reconsideration before approval.
Accepted writes and audit commit in one transaction. Approval fixes the exact consolidation,
creates explicit level outcomes, releases feedback and closes in one action.

HR can add, retire or replace assessors and hand over consolidation/approval with reasons. Explicit
scope adoption pins published definitions, retains submitted rubrics and reopens affected work;
unrelated completed work remains. Focused returns retain original submissions and mark revisions
made after disclosure. No-op changes still validate the supplied version.

## Sources and recognized levels

Initiation assembles prior approved standing and matching roadmap material that the initiating
actor is permitted to read. Explicit source inclusion can add later material from an admitted
employee or roadmap participant. It retains original finding, rubric revision, author, date and
only referenced proof. Provisional roadmap starting levels remain labeled as such; importing their
underlying private historical documents is not implicit. Review source inclusion grants no access
to unrelated roadmap history, HR documents or assistant dialogue.

`ReviewSourceSelection.LatestExperience` selects the highest experience-record version independently
of its end date. `ReviewSourceSelection.ForPreparation` preserves distinct point findings from one
objective; self-preparation and coverage share that policy. `Framework.SkillRequirements.ForLevel`
applies cumulative levels and explicit opt-outs to both point coverage and XP thresholds. The
frontend framework `skill-requirements` helper supplies the same selection semantics to planning,
XP gaps, objective choices and roadmap previews.

Matching unchanged demonstrated point findings carry coverage without a new sign-off. Conflicting
findings need current human assessment. Consolidation may explicitly defer unassessed requirements
with reasons; it cannot invent coverage where no admitted observation or carried finding exists.
A below-target assessed level can close normally. Selected-point judgments do not establish a full
level. Full-skill withdrawals require supporting full-skill Not demonstrated assessment.

`IConfirmedSkillLevels` projects Growth's approved explicit confirmations and withdrawals. Personnel
reads it after professional-profile authorization and exposes minimal provenance in **Confirmed
skills**, without copying mutable level state or exposing private feedback. The latest explicit
outcome wins, including withdrawal; omitting/unassessing a skill retains its prior standing. No
cross-module write transaction, publication outbox or second Personnel approval is introduced.

## Profile setup, reuse and self-assessment preparation

Preparation retains canonical published current/target job-profile references and populates full profile scope through the normal preparation save core. Its narrow published-profile directory never exposes draft definitions or private Personnel data. Personnel owns dated profile assignments; a sole currently effective assignment supplies a draft default. Suggested mentors/active-roadmap assessors are explicitly selected and checked for live responsibility permissions. A narrow Personnel lookup adds the
employee's effective direct manager to preparation context. Active, linked managers can be selected
using the same readiness rules. The attendee roster has its own version and audit event. Its
endpoints authorize assigned HR and have no authority over review roles, stage progression or result
release. The roster is intentionally outside the assistant's review preparation contract.

Findings retain New assessment, Carried forward or Reaffirmed basis and the included prior source ID. The same save cores validate source ownership, matching rubric revisions, supported previous levels and the prohibition on confirming carried work. Carrying forward changes no standing/date. Reaffirmation uses normal human assessment and full-level confirmation checks.

**Prepare from recorded work** explicitly includes matching permitted roadmap plans/progress/evidence, then fills missing narratives without assigning outcomes or points. It preserves existing human edits and records source snapshots atomically with the draft. The UI confirms sharing the included material with review participants. Private assistant conversations remain excluded. Scoped revision requests retain recipient IDs and affected skills, so each recipient receives their reason without exposing peer feedback; the active reason is visible outside history.

[Practical experience/XP](03-practical-experience-implementation.md) adds retained experience sources,
policy-pinned calculations and independent consolidated XP confirmations. Final approval persists
those outcomes atomically with the review result; numeric XP thresholds also constrain full-level
confirmation. Applied assistant drafts preserve human XP selections and cannot originate them.
They likewise keep a Reaffirmed finding only when the edited draft (the caller's own unsubmitted
contribution or the consolidation) already holds it for that skill with the same prior source and
level; narrative and assessed points stay editable. A proposal that originates a reaffirmation,
including by copying another participant's submitted one into a contribution or consolidation, is
rejected as invalid output. The preview shows each finding's basis, prior source and rubric level label.

[Review preparation and coverage](03-assistance-implementation.md#ppr-recorded-work-preparation-and-coverage) adds a bulk XP proposal preview and optional, source-pinned self-assessment/consolidation checks. Explicit report attachment follows normal disclosure and never publishes the private conversation.

## Workspace and assistance

The Growth portal provides a collection and one shared tabbed workspace with setup, progress,
assessments, result, sources and history. Tables and overlay skill/coordination panels use shared
Base UI components, TanStack Form, Table and the existing autosave/unsaved-change composition.
Commands use icons, concise labels and primary/overflow placement. Refused reads or mutations
remove protected cached content before retrying the current admission. The coordination panel
binds participant, responsibility and scope actions to the review version it opened. A newer
review replaces untouched assignment and scope fields and keeps the typed reason; edited fields
disable every action behind a notice until the coordinator loads the latest review, which
discards those stale edits. A refused stale save reloads the review detail and keeps the form.

`IPerformanceReviewAssistance` uses the existing native MAF reviewed-draft graph, EF checkpoints,
working history, visible private transcript and inference allowance. Preparation, contribution and
consolidation agents capture current stage-filtered sources. Consolidation requires a complete per-skill draft and specific overall conclusion, with explicit deferrals for unsupported or conflicting results. Explicit adoption rechecks freshness
under the review lock and uses the same draft-writing cores as manual forms; draft, audit and
native decision commit together. Adoption/discard invoke no provider. AI cannot submit, approve,
advance a stage or select an official level confirmation/withdrawal.

`growth-performance-review` selects the native Microsoft evaluation suite for preparation,
source-faithful assessment and consolidation. Deterministic fixture execution and semantic judging
remain separate evidence; no paid run is implicit in the offline checks.

## Verification and remaining boundaries

Disposable PostgreSQL integration cases cover stage privacy, independent drafts/submissions,
returns/disclosure, source reuse, reassignment, partial scope, deferral, tenant/CSRF boundaries,
closure/audit rollback and confirmation–retention–withdrawal–reconfirmation. Native assistant tests
reconstruct persisted conversations between turns, reject stale application and check peer-context
isolation. Desktop/mobile Playwright coverage exercises HR scope selection and initiation,
independent assessments, feedback release at closure and confirmed standing in Personnel. The
connected role walkthrough also exercises source inclusion, consolidation assistance and the next
roadmap. The connected regression also covers profile scope, self-assessment preparation, bulk XP
proposals, coverage report attachment/freshness, approved XP and next-review reuse on desktop/mobile.
Bounded live coverage evaluations and judge calibration exercise written-support quality; they do
not establish the usefulness of every assistant workflow. Real-company acceptance remains pending.

Employee requests are stored as Growth aggregates. Their admission checks the caller's active
linked Personnel profile. The HR queue and its actions use current Personnel HR responsibility and
the existing review preparation permission. Preparing a request links the person's open draft, or
writes the ordinary draft in the same transaction when none exists, so a scheduled or manual draft
is never duplicated. It refuses with `growth.review.already-active` while a review for the person
is in progress, leaving the request awaiting HR (who can decline it). The request tracks the linked review's state, while the note and
decline reason remain available only to the requesting employee and assigned HR with preparation
permission.

Growth persists versioned organization recurrence settings, career-level rules, the first target and
the selected cadence assignment. A tenant-scoped Personnel directory batch returns effective job
assignments for the admitted roster. The schedule projects the latest approved closure in the
organization time zone, including when recurrence is disabled. It derives reminders from current
assignment and preparation permission on Inbox reads. The preparation-due email link names the
employee by the notice's opaque person ID (its subject identifier), matching the leave and probation
emails that link by case ID; the schedule read and action endpoints resolve a person ID as well as a
slug, so Inbox and notification links keep using the slug.

Meeting planning persists calendar dates separately. A batch revalidates working days, versions,
permissions and coordinator capacity at save. Organization and person locks coordinate capacity
and draft or closure changes. Approval retires the meeting plan while preserving audit history.
Email delivery, broader Employee Inbox coverage, project ingestion and independent confirmation of
historical starting levels remain separate.
[Personnel probation](../personnel/03-probation-implementation.md) prepares one ordinary supporting
draft using Growth's preparation validation. Its later actions use the existing workspace and
permissions. Personnel reads the matching review's lifecycle state to admit a separate HR decision.
Approved closure dates are retained as recurrence anchors. Migrations are module-owned; fresh disposable-database checks do not apply them
to a running persistent developer database.
