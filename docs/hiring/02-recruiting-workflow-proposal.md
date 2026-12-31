# First Hiring workflow slice

This specification defines the implemented first internal Hiring workflow. The
[standalone interviewer loop](02-v1-scope.md#delivered-interviewer-loop) is already available.
Acceptance requires an internal journey from one application through confirmed hire and into
Personnel probation.

## Implementation coverage

The workflow implementation adds template publication and Opening selection, activity-specific
candidate preparation and assistant conversations, the stage timeline, assessment collection and
progression, and the Personnel employment handoff. Standalone interview preparation and
publication retain their existing entry points.

The template editor can seed an activity with the sections in the Opening's saved blueprint.
Review unmatched and uncovered criteria when adopting the template. Opening maintainers can edit
coverage for an activity using the existing section editor. The saved plan applies to future
considerations. A correction holds progression until an authorized reviewer keeps the earlier
decision or records a decline before hire confirmation. Hiring withdrawals after a completed
handoff are shown to Personnel for review.
Employment-linked probation uses the new period and its start date. The existing direct probation
entry remains available for people whose employment history is still outside Umbrine.

Use the acceptance cases below to establish runtime and real-world evidence for this increment.

## Pilot journey

| Step | What happens in Umbrine | Who acts |
| --- | --- | --- |
| Set up the Opening | Select an Opening type and a published workflow template independently. Review the resolved interview plans, assign responsible people and confirm the plan for internal use. | Opening coordinator with Opening authority |
| Application review | Add or link a candidate to the Opening and retain the source application reference when available. Review the CV and permitted application answers in the Opening's recruiter queue. Use the existing Candidate brief for evidence of alignment and questions to verify. Record **Invite to screening**, **Hold** or **Decline**. | Assigned recruiter |
| Recruiter screening | Prepare and run a short call. Verify job-related prerequisites, interest and availability, and publish an individual assessment with evidence and open questions. | Assigned recruiter and configured progression approvers |
| Technical and PM assessment | Run one joint interview or separate meetings. Developer and PM each assess their assigned criteria and publish independent reports. In the example template both reports feed the same progression decision. | Assigned Developer, PM and progression approvers |
| Management interview | Gather evidence for the remaining agreed role criteria and decide whether to advance to Offer. Include this stage in the example template and allow a template variant to omit it. | Assigned management interviewer and progression approvers |
| Offer | Record the offer as sent and then accepted, declined or withdrawn. Include dates, actor and an external reference where available. Offer terms, approval of terms and communication can stay in the team's existing system. | Assigned recruiter with offer-recording authority |
| Confirmed hire | Verify the accepted offer and agreed employment start date. Explicitly confirm the hire and make the reviewed handoff available to Personnel. | Assigned hire confirmer with Hiring authority |
| Employment and probation | Review the handoff, create or explicitly link a Personnel record, record the new dated employment period, and launch Personnel's existing probation setup for that period. | Authorized Personnel staff for the handoff, then assigned HR with probation permission |

The example template includes approval after screening, Technical/PM and management. Application
review is recruiter-owned without a separate approval gate. The first version supports a bounded
set of manually added or linked applications, external scheduling and offer administration, and
manual recording of external milestones.

## Opening requirements and reuse of interview blueprints

The [Opening type](03-opening-types-implementation.md) supplies reusable criteria. The
[Opening](03-openings-implementation.md#manual-authoring-and-sources) resolves included criteria,
rubric revisions, targets and Opening-specific additions or exclusions. A workflow template supplies
ordered stages, interview activities, responsibility slots, optional progression approvals, and
default blueprint sections for each interview activity. The **Opening interview plan** combines
those inputs into the plan that candidate preparation uses.

An authorized Hiring maintainer can draft and publish a workflow template revision with an
ordered stage list, one or more activities where needed, assessor roles, and required approval
roles where applicable. Use the example template as the initial example and allow maintainers to
save variations with the same controls. Resolve roles to named people when setting up the Opening
or assigning work for a consideration.

1. Adopt a published template revision. Use the [existing blueprint editor and structure](03-opening-interview-blueprint-implementation.md)
   for interview activities, including section order, objectives, budgets, criterion links and
   responsibilities. Allow the Opening coordinator to seed one activity from the Opening's saved
   standalone blueprint. Copy its section structure into the activity and recheck its criterion
   links against the Opening's effective scope. The saved source and its history remain available.
2. Use the Opening's exact effective rubric revision and target for each matched criterion. Show
   template suggestions that could not resolve and Opening requirements without planned coverage.
   Review and adjust the plan on the Opening. Derive interview coverage from section criteria
   so the same links are entered once. Non-interview work can have its own scope.
3. From the Opening’s activity blueprint, pin published library question revisions to
   individual sections. Candidate preparation proposes the pinned revisions for qualified
   section participants and shows where selection still needs review. Interviewer registration,
   pool setup and qualification editing are available within preparation.
   Reuse [manual and assisted interview preparation](03-interview-preparation-implementation.md)
   for each candidate and interview activity. Resolve actual people through the existing Opening
   interviewer pool and select eligible content from the shared criterion-linked library. Reuse
   core prompts and scoring standards for candidates in the same round, with candidate-specific
   follow-ups from the reviewed brief. The coordinator can select prompts using existing controls.
4. Reuse the [session workspace](03-interview-session-implementation.md) and
   [assessment drafts and publication](03-interview-assessment-drafts-implementation.md).
   A candidate's preparation and held interview retain their exact activity, blueprint, criteria
   and selected content revisions. The next interview uses its own plan and preparation.

The Opening opens on **Workflow**, with both selectors at the top. Changing the Opening type or
its criterion revisions recalculates coverage against the existing plan. Review unmatched and
uncovered criteria and adjust affected blueprints as needed. This change makes affected saved
preparation stale until someone reviews and saves it. Started interviews keep the sections,
criteria and question revisions retained at start. Choosing another workflow template or revision
replaces Opening-specific blueprint edits for considerations that have yet to start the workflow.
The UI confirms that replacement. Reusing the same revision preserves its Opening-specific edits.
In-flight considerations keep the activity structure and approver roles of their adopted plan.

Each interview activity can require at least one eligible primary library question before the
interview starts. Leave the setting off to make library questions optional. Group reusable
screening, Developer and PM questions by the assessment criteria they cover. Link those criteria
to the relevant blueprint sections, then select published questions for an assigned interviewer in
each section. A question can be available in several activities if their criteria overlap.
Selecting it for one section does not copy it to another. An activity can also set a minimum
number of assessor reports. The joint Developer and PM activity requires two by default.
A joint interview workspace uses the
selected activity's saved agenda and its section-scoped criteria and materials.

### Developer and PM arrangements

A stage owns progression. An interview activity defines a meeting. A section defines a part of
the meeting's agenda. One section can have multiple assessors with distinct criterion
assignments. Each required assessor still supplies their own report.

| Arrangement | Interview plan | Progression |
| --- | --- | --- |
| Shared exercise | One meeting with one section. Developer and PM observe the same answer and assess their own criteria. | One decision after both reports |
| Shared meeting with a handoff | One meeting with two timed sections and distinct lead responsibilities. | One decision after both reports |
| Separate meetings | Two interview activities in one stage, each with its own blueprint and preparation. | One decision after both reports |
| Separate rounds | Technical and PM each have their own stage. | Advance from Technical before inviting the candidate to PM. Each stage can have its own approvers |

Use the shared meeting with two sections as the first example configuration. A template variant
can demonstrate separate rounds. The shared-section and separate-meetings options use the same
activity and assignment model.

## Recruiter queue and progression rules

Use the existing Candidate profile and Opening consideration. Register an application by creating
a consideration, with an explicit profile match or reuse where appropriate. Retain decisions on
that consideration. Show the current stage, waiting reason and responsible person in the Opening's
queue and candidate timeline. Assign roles to named people with current same-organization
permissions. Give assignees a Hiring view of their outstanding reports or approvals.

The Hiring app opens a workspace available under the selected organization's grants. A scoped
approver with candidate access can enter through **Candidates** and reach the exact Workflow
from the decision notification. Workflow presents the published reports available to the approver.
The **Open interview** action follows the interview's separate owner or explicit sharing access.

Reuse the [Candidate brief](02-assessment.md#candidate-brief) with the same human adoption flow.
The initial recruiter view emphasizes Opening must-haves, source claims, uncertainty and questions
to verify. Manual review can proceed without a brief. Save the evidence version and human actor
with each decision. An assistant can propose evidence and follow-ups. Human actors record
recommendations and dispositions.

For stages that collect assessments, close collection when every required assessor has published
their own report. Before closure, each assessor can see their own work. After closure, admit
only separately authorized readers to the permitted reports. Approvers review published reports
and record their own decisions. Keep private drafts, notes, raw sources and assistant conversations
under their existing access rules. Standalone interview sharing retains its existing behavior.

An assigned coordinator explicitly advances the candidate when required activities are complete.
If the stage has an approval gate, configure one or more distinct approver responsibilities and require each
assigned person to approve the current evidence first. The coordinator sees an access warning at
assignment and while a selected approver is waiting without the required Hiring grants. Resolving
the grants preserves the assignment and submitted evidence. Approvers can read the published
recommendations and criterion findings after collection closes. Allow **Request clarification**, **Hold**, **Decline** and **Withdrawn** with attributable
history. Reassignment preserves the original history and still requires the replacement's report
or approval.

Considerations list and search admit the owner, view-all holders and current workflow participants:
the coordinator, the current stage's assigned approvers and its current assessors. A past
approver, meaning a person with a recorded approval decision at any stage of the case, keeps
pipeline-only access after the stage advances or the assignment changes. They can open and read
the Workflow and receive a correction-review notice for evidence they approved, but the
consideration is not listed or searchable for them. An approver who was replaced before approving
keeps no access through that assignment. A coordinator who later loses the view-all grant keeps
the case in their list, the Workflow read and its decision notices: application review reads the
screening basis for the coordinator of the case, even when they neither own the consideration nor
hold view-all. That admission is only the Workflow's internal read; the consideration, brief and
screening reads remain limited to the owner and view-all holders.
Active and held cases can produce decision notices.
Hired cases can produce only a pending correction-review notice for an eligible reviewer.
Declined and withdrawn cases offer no further decision and produce no inbox notices.
Apply the existing [feedback revision and material correction rules](02-assessment.md#feedback-edits-and-decision-history).
Review decisions refer to the exact report revisions. Pending material correction review blocks
later progression, including hire confirmation. Recheck stage, permissions, assignments and
evidence versions on state-changing actions. Keeping or declining after a correction must cite the
exact pending correction the reviewer saw: a newer publication replaces that correction, so either
resolution submitted against the earlier one is refused as stale without changing the pipeline or
recording a decision. The recorded decision stores that validated correction's key and publications.

Starting from workflow preparation attaches one session to the activity and shares it
with the selected assessors after the coordinator confirms. Assessors must have active linked
accounts and meet the activity’s minimum headcount. Retrying the same start returns the
attached session. The Workflow tab shows incomplete activity setup and individual sign-offs.

When advancing, the coordinator can write an explicit handoff with job-related findings and
follow-up questions. Later-stage assignees and the coordinator can read those notes in the
workflow, and assigned interviewers can see them alongside their live interview reference. Earlier reports,
private decision reasons and candidate brief sources follow their separate existing access and
adoption rules.

## Confirmed hire, employment and probation

Keep permission to advance to Offer, external approval of terms, the candidate's acceptance and
Umbrine hire confirmation as distinct facts. The pilot records enough offer history to verify
the accepted offer. By default, an assigned Hiring confirmer can confirm once the accepted offer
and the agreed start date are verified. Personnel can prepare the future-dated employment period
and probation before the first work day. Before Personnel completes the handoff, block completion
if the offer is withdrawn or the confirmed source has changed. Reverify any replacement offer
or corrected start date before making the updated handoff available. Once Personnel completes it,
keep a withdrawn confirmation visible in **Confirmed hires** for authorized Personnel review.
Archiving the consideration does not remove a recorded withdrawal; other archived confirmations
are not listed. A withdrawal before employment is recorded is not listed. Withdrawal never changes
the recorded employment period or probation automatically.

- **Hiring owns confirmation and its source.** An explicit transition creates one handoff for the
  confirmed consideration. Expose the reviewed candidate identity/contact fields needed for
  matching or creation, Opening reference and confirmed start date to the authorized recipient.
  Keep CVs, interview evidence, briefs, assessment reports and assistant content in Hiring. Any
  future sharing of assessment conclusions follows a separate reviewed field-selection decision.
- **Personnel owns the person and the employment period.** The Hiring coordinator can see when
  the transfer awaits Personnel and when employment has been recorded. People managers discover
  confirmed transfers in Personnel's Confirmed hires view without access to the Hiring case. The
  intake exposes the reviewed identity, contact, Opening reference and start date. An authorized recipient reviews the
  source and explicitly creates or links the same-organization person and records the employment
  period. A rehire selects the existing person and records a new period, retaining the earlier
  period. A conflicting existing period requires resolution before creating another. Repeating or
  resuming the handoff returns the same person and period, including after a partial failure.
  Account admission and linking follow the ordinary trusted Personnel/account process.
- **Assigned HR owns probation setup and outcome.** Open the existing probation setup from the
  new employment period. Default the start date from that period, require the usual HR assignment
  and permission, and let HR apply and tailor an organization preset. The case references the
  new employment period. A retry resumes the case already created for that period. The employee
  can participate after trusted account linking. Keep Growth review initiation explicit and the
  final Personnel decision separate from Growth approval.

This slice requires the minimum Personnel employment-period record needed for new hire and rehire
eligibility. Existing probation cases keep their history and can finish. Keep account provisioning,
the broader onboarding/offboarding workflows, contract administration, and synchronization separate.
[Handoff ownership rules](02-assessment.md#successful-hire-personnel-handoff) ·
[Probation eligibility and setup](../personnel/02-probation.md#eligibility-direction)

## Acceptance for this slice

Verify with disposable data first. Carry out the pilot with a recruiter and a real authorized
Opening, then complete the handoff once there is a real confirmed hire.

| Case | Evidence required |
| --- | --- |
| HIRE-01: Configure an Opening | Two Opening types reuse one workflow template. Resolve a changed rubric revision, excluded criterion and added criterion visibly. Seed an interview activity from a saved blueprint. Verify a new template revision leaves an in-flight case and its preparations intact. |
| HIRE-02: Review an application | Link or add a candidate. Show a source-backed brief when assistance is used and complete review manually when it is unavailable. Record progression with actor, time and reviewed evidence. A decline applies only to that Opening. |
| HIRE-03: Reuse the interview loop | Run the example workflow with Developer and PM in one meeting. Exercise a shared section, separate sections, independent meetings in one stage, and separate rounds with a decision in between. Verify each activity keeps its own saved preparation and each assessor's report stays independent. |
| HIRE-04: Enforce progression and visibility | Try to advance with missing feedback, an absent approver, a pending correction or stale evidence. Exercise clarification and reassignment. Verify peer and approver disclosure, cross-tenant and cross-consideration denial, and revocation of an assignee's permission. |
| HIRE-05: Confirm a hire | Advance to Offer and separately record sending and acceptance. An offer awaiting a reply or a declined/withdrawn offer cannot become a confirmed hire. Verify explicit confirmation and same-result retry under concurrent or stale requests. |
| HIRE-06: Apply the Personnel handoff | Verify a first hire and rehire with minimal reviewed fields, same-organization checks and explicit create/link. Verify an unauthorized recipient is refused, and a retry following partial completion produces one person link and one employment period. |
| HIRE-07: Begin probation | Assigned HR applies a preset to the new period and the linked employee sees the case. A continuing employee without a qualifying new employment period cannot start a fresh probation. A retry cannot create a second case for the same period unless the earlier case was cancelled. Use the existing PRB cases for the supporting Growth review, authorized Personnel outcome, extension and cancellation. |

The first pilot still needs the recruiter and hiring manager to confirm the actual approvers,
what management assesses, how offers and candidate communications are tracked externally, who can
verify a start date, and which identity/contact fields Personnel needs. Candidate-facing forms,
automated imports/scheduling, offer-term approval inside Umbrine, and branching workflow automation
are later scope. [Existing probation acceptance](../personnel/02-probation.md#business-completion-walkthrough)
