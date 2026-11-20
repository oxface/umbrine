# First Hiring workflow slice

This specification defines the next Hiring increment. The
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
| Technical and PM assessment | Run one joint interview or separate meetings. Developer and PM each assess their assigned criteria and publish independent reports. In the company template both reports feed the same progression decision. | Assigned Developer, PM and progression approvers |
| Management interview | Gather evidence for the remaining agreed role criteria and decide whether to advance to Offer. Include this stage in the company template and allow a template variant to omit it. | Assigned management interviewer and progression approvers |
| Offer | Record the offer as sent and then accepted, declined or withdrawn. Include dates, actor and an external reference where available. Offer terms, approval of terms and communication can stay in the team's existing system. | Assigned recruiter with offer-recording authority |
| Confirmed hire | Verify the accepted offer and agreed employment start date. Explicitly confirm the hire and make the reviewed handoff available to Personnel. | Assigned hire confirmer with Hiring authority |
| Employment and probation | Review the handoff, create or explicitly link a Personnel record, record the new dated employment period, and launch Personnel's existing probation setup for that period. | Authorized Personnel staff for the handoff, then assigned HR with probation permission |

The company template includes approval after screening, Technical/PM and management. Application
review is recruiter-owned without a separate approval gate. The first version supports a bounded
set of manually added or linked applications, external scheduling and offer administration, and
manual recording of external milestones. SmartRecruiters can supply real pilot data under the
team's agreed operating split.

## Opening requirements and reuse of interview blueprints

The [Opening type](03-opening-types-implementation.md) supplies reusable criteria. The
[Opening](03-openings-implementation.md#manual-authoring-and-sources) resolves included criteria,
rubric revisions, targets and Opening-specific additions or exclusions. A workflow template supplies
ordered stages, interview activities, responsibility slots, optional progression approvals, and
default blueprint sections for each interview activity. The **Opening interview plan** combines
those inputs into the plan that candidate preparation uses.

An authorized Hiring maintainer can draft and publish a workflow template revision with an
ordered stage list, one or more activities where needed, assessor roles, and required approval
roles where applicable. Use the company template as the initial example and allow maintainers to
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

Use the shared meeting with two sections as the first company configuration. A template variant
can demonstrate separate rounds. The shared-section and separate-meetings options use the same
activity and assignment model.

## Recruiter queue and progression rules

Use the existing Candidate profile and Opening consideration. Register an application by creating
a consideration, with an explicit profile match or reuse where appropriate. Retain decisions on
that consideration. Show the current stage, waiting reason and responsible person in the Opening's
queue and candidate timeline. Assign roles to named people with current same-organization
permissions. Give assignees a Hiring view of their outstanding reports or approvals.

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
assigned person to approve the current evidence first. Approvers can read the published
recommendations and criterion findings after collection closes. Allow **Request clarification**, **Hold**, **Decline** and **Withdrawn** with attributable
history. Reassignment preserves the original history and still requires the replacement's report
or approval. Apply the existing [feedback revision and material correction rules](02-assessment.md#feedback-edits-and-decision-history).
Review decisions refer to the exact report revisions. Pending material correction review blocks
later progression, including hire confirmation. Recheck stage, permissions, assignments and
evidence versions on state-changing actions.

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
surface changes for authorized Personnel review and preserve the recorded history.

- **Hiring owns confirmation and its source.** An explicit transition creates one handoff for the
  confirmed consideration. Expose the reviewed candidate identity/contact fields needed for
  matching or creation, Opening reference and confirmed start date to the authorized recipient.
  Keep CVs, interview evidence, briefs, assessment reports and assistant content in Hiring. Any
  future sharing of assessment conclusions follows a separate reviewed field-selection decision.
- **Personnel owns the person and the employment period.** An authorized recipient reviews the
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
| HIRE-03: Reuse the interview loop | Run the company example with Developer and PM in one meeting. Exercise a shared section, separate sections, independent meetings in one stage, and separate rounds with a decision in between. Verify each activity keeps its own saved preparation and each assessor's report stays independent. |
| HIRE-04: Enforce progression and visibility | Try to advance with missing feedback, an absent approver, a pending correction or stale evidence. Exercise clarification and reassignment. Verify peer and approver disclosure, cross-tenant and cross-consideration denial, and revocation of an assignee's permission. |
| HIRE-05: Confirm a hire | Advance to Offer and separately record sending and acceptance. An offer awaiting a reply or a declined/withdrawn offer cannot become a confirmed hire. Verify explicit confirmation and same-result retry under concurrent or stale requests. |
| HIRE-06: Apply the Personnel handoff | Verify a first hire and rehire with minimal reviewed fields, same-organization checks and explicit create/link. Verify an unauthorized recipient is refused, and a retry following partial completion produces one person link and one employment period. |
| HIRE-07: Begin probation | Assigned HR applies a preset to the new period and the linked employee sees the case. A continuing employee without a qualifying new employment period cannot start a fresh probation. A retry cannot create a second case for the same period. Use the existing PRB cases for the supporting Growth review, authorized Personnel outcome, extension and cancellation. |

The first pilot still needs the recruiter and hiring manager to confirm the actual approvers,
what management assesses, how offers and candidate communications are tracked externally, who can
verify a start date, and which identity/contact fields Personnel needs. Candidate-facing forms,
automated imports/scheduling, offer-term approval inside Umbrine, and branching workflow automation
are later scope. [Existing probation acceptance](../personnel/02-probation.md#business-completion-walkthrough)

## Research basis

- Greenhouse organizes a job's interview plan into stages and allows multiple interviews within a
  stage. Each interview kit can focus on selected attributes from the job scorecard. This supports
  deriving interview coverage from the Opening's requirements. [Greenhouse interview plan](https://support.greenhouse.io/hc/en-us/articles/115002194903-Interview-plan-overview) ·
  [Greenhouse interview kit](https://support.greenhouse.io/hc/en-us/articles/115002226746-Interview-kit-overview)
- Ashby assigns shared or custom interview plans to jobs. Its interview scheduling supports
  multiple interview events and several interviewer slots on a panel. This supports giving
  meetings and panel assignments a place within the progression stage. [Ashby interview plans](https://docs.ashbyhq.com/interview-plans) ·
  [Ashby interview activities](https://docs.ashbyhq.com/setting-up-schedule-interview-activities)
- SmartRecruiters uses broad recruitment stages with configurable steps. Organizations can define a
  default process and variants for different jobs, and mark individual steps required to prevent
  candidates from skipping them. Examples include application review, recruiter screening and
  multiple interview rounds. [SAP SmartRecruiters hiring process configuration](https://learning.sap.com/courses/smartrecruiters-for-sap-successfactors-project-team-orientation/configuring-stages-steps-and-hiring-processes-in-smartrecruiters_adac414f-ef88-4049-b4ec-5a9024d4b026)
- SmartRecruiters scopes hiring team permissions to a job and can assign different scorecards to
  specific hiring steps. Its default Interviewer can review and rate candidates, while its default
  Recruiter can advance them. Stage-specific participant assignments and decisions on published
  reports are proposed Umbrine rules. [SAP hiring team roles](https://learning.sap.com/courses/smartrecruiters-for-sap-successfactors-academy/creating-hiring-team-roles_a5c66b1f-de91-4045-b417-03744ad14e41), [SAP interview scorecards](https://learning.sap.com/courses/smartrecruiters-for-sap-successfactors-administration/creating-interview-scorecards_a5a55074-ccef-4af4-b367-f4f7ed6dd88a)
- The U.S. Office of Personnel Management recommends asking candidates the same job-related core
  questions in the same order and using common scoring standards. Its panel guidance recommends
  recording evidence and rating independently before comparing evaluations. This supports a
  structured recruiter interview and independent technical feedback before a panel debrief.
  [OPM structured interviews](https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/), [OPM practical guide, Appendix D](https://www.opm.gov/policy-data-oversight/assessment-and-selection/structured-interviews/guide.pdf#page=27)
- SmartRecruiters can require an approval chain for offer terms and blocks sending until required
  approvals are complete. Edits to configured fields can reopen the approval chain. This supports
  giving the interview progression decision and the approval to send an offer separate records.
  [SAP offer approval chains](https://learning.sap.com/courses/smartrecruiters-for-sap-successfactors-project-team-orientation/configuring-offer-approval-chains_abf91046-0148-40ee-bc25-85489eaaf723)
- In SAP's integrated workflow, marking a candidate hired in SmartRecruiters can create a pending
  hire that a People administrator validates and completes. This provides a precedent for placing
  the Personnel handoff after a confirmed hire. [SAP SmartRecruiters hire sync](https://learning.sap.com/courses/smartrecruiters-for-sap-successfactors-academy/integrating-smartrecruiters-with-the-sap-successfactors-ecosystem_f7f971a4-4d53-bf7c-29245db8dc5c)
