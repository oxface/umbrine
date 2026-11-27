# Probation

## Purpose and ownership

Personnel tracks probation dates, status, responsible people and an explicit human decision about continuing or ending the person's relationship with the company. Growth owns any supporting framework, objectives, mentoring and performance review. Organizations decide which Growth activities their probation policy requires. Hiring can supply selected context through an explicit handoff.

A performance review result does not automatically change employment status. The [first target review date](../growth/02-reviews.md#regular-review-recurrence) can be aligned with probation while HR retains formal review initiation.

## Eligibility direction

The agreed direction scopes probation to a new employment period. A rehire can be eligible on the
same Personnel record through a new dated relationship. Routine development, reassessment during
an ongoing employment period and formal performance improvement retain their own workflows.
The [confirmed-hire handoff](../hiring/02-recruiting-workflow-proposal.md#confirmed-hire-employment-and-probation)
supplies a dated employment period to probation setup. Assigned HR applies a preset to the
person's open period using its recorded start date. Reapplying from the same period opens its
existing probation case. The existing [standalone setup](03-probation-implementation.md#setup-and-authority)
also supports people whose employment history is outside Umbrine, subject to the same HR assignment,
permissions and one-active-case rule.

## Founder company example

The founder's company uses a three-month probation period for new employees at every seniority, including entry level. The employee and mentor fill a full skill assessment at its conclusion, covering all skills in the applicable framework rather than only selected gaps. An initial internal checklist, evidence of existing proficiency and mentored work on gaps support the assessment.

Unsuccessful probation normally leads to ending the company relationship in that company. Personnel records the explicit relationship decision. The duration, all-level applicability, full-assessment scope and outcome policy describe this company; they are not universal Umbrine constants.

## Delivered workflow

Open **Probation** from the Personnel navigation. Employees see cases for their current linked
person record. Assigned HR see the cases for which they hold a probation permission. The
[implementation guide](03-probation-implementation.md) describes the permission and review handoff
details. The founder and mentee walkthrough remains open for business acceptance.

## Reusable setup

Use a reusable, organization-configured probation preset that prepares an ordinary Growth performance review. Keep the probation case and relationship decision in Personnel.

The preset supplies defaults for:

- The probation duration or target end date and preparation lead time.
- The review scope/framework, including a full skill assessment where required.
- Assessment stages and participant responsibilities, such as employee self-assessment followed by mentor assessment.
- Relevant support/check-ins and the review timeline relative to probation end.

Applying the preset prepares the case's dates and review configuration so HR does not recreate them for every hire. Authorized HR verifies the people and timing, adjusts the individual case where needed and explicitly initiates the review. Preserve the configuration and case changes under the [shared history](../platform/02-data-and-content.md#historical-definitions-and-removal) and [audit rules](../platform/02-shared-conventions.md#business-audit).

Growth provides the required [AI-assisted preparation of the supporting review](../growth/02-reviews.md#ai-and-historical-inputs), using applicable defaults and permitted records. Personnel retains the probation case and its separate outcome authority.

The assessment uses ordinary Growth submissions, stages, [authorized stage returns](../growth/02-reviews.md#returning-to-an-earlier-stage), consolidation and approval. Personnel then records the separate probation decision. Existing PIPs remain their own [improvement process](02-performance-improvement.md); shared review capabilities do not merge the two business purposes. The setup uses focused process configuration; a general workflow builder or a separate probation assessment engine is not selected.

## Employee participation and visibility

The employee can see their probation expectations, dates, check-ins, extensions and final outcome, and contribute comments or evidence. Confidential HR preparation remains restricted and does not become employee-visible merely because it concerns their probation.

Linked Growth records retain their own permissions and [assessment feedback-release rules](../growth/02-reviews.md#employee-visibility-and-progress). Access to the probation case does not release otherwise hidden assessment feedback. These Personnel rules apply wherever Employee Portal presents probation information.

## Decision authority

A person with probation-decision permission who is also [assigned HR responsibility](02-people-and-relationships.md#hr-responsibility) for the employee records the probation outcome directly, informed by the responsible mentor or manager's assessment. The initial flow has no mandatory second approver.

Approval of a supporting Growth performance review does not itself grant authority to decide the Personnel probation outcome. The assessment and probation decision retain their separate ownership and permissions.

If Growth cancels a supporting review while the probation case is active, assigned HR can
prepare a replacement. The cancelled review and its history remain in Growth. This first workflow
uses an approved supporting review before HR records the probation outcome.

## Extensions

Authorized HR assigned to the employee can extend an active probation with a recorded reason and revised end date. Continue the same probation case, preserving the original dates and subsequent changes in its history.

Supporting assessments follow the ordinary Growth lifecycle. Extending probation does not reopen an approved and closed review; further assessment follows the [normal new-assessment rules](../growth/02-reviews.md#closure-and-subsequent-assessments).

## Cancellation

Assigned HR authorized to cancel probation can end an unfinished case with a recorded reason, for example when a hire withdraws or the company relationship ends for reasons unrelated to probation performance. Cancellation is distinct from an unsuccessful probation outcome. Preserve the case, completed work and attributable history, and stop its obsolete probation actions and reminders under the [shared relevance rules](../platform/02-personal-work.md#notifications-and-reminders).

Any linked Growth review receives a separate authorized decision under the [Growth lifecycle rules](../growth/02-reviews.md#review-cancellation). Cancelling probation does not cancel that review or change an approved assessment result. The related company relationship, access and onboarding/offboarding records retain their own business rules.

## Notifications

Assigned HR with probation preparation or decision permission receives a notice when the case
reaches its preparation lead time, calculated from the current target end date in the
organization's time zone. Moving the target end date reschedules that reminder. Once the
supporting Growth review is approved, assigned HR with probation decision permission receives a
decision-ready notice. Recording a decision or cancelling the case clears pending HR notices.

The linked employee receives a notice for each new extension, cancellation or recorded outcome.
Notices appear in **Employee → Notifications** and by managed email. Each links to the authorized
Personnel case. Reasons, notes and the outcome itself stay in that case.

## Business completion walkthrough

This business acceptance example uses [Alex, Morgan and Casey](../growth/02-first-use-scope.md#business-acceptance-examples). The illustrative organization preset gives Alex a probation from 1 September to 30 November 2026 and prepares the ordinary Growth review described in the [review example](../growth/02-reviews.md#business-completion-walkthrough). Duration and assessment scope follow organization policy; these example dates and the selected sample skill are not fixed requirements. Extension and cancellation below are alternative branches of the active case.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| PRB-01: prepare the case | Casey applies the organization preset, verifies Alex/Morgan's responsibilities, expectations and dates, and adjusts the review timing. | The Personnel probation case and prepared Growth review remain separate records with their own decisions. Example duration and assessment scope do not become fixed product policy. | [Reusable setup](#reusable-setup) |
| PRB-02: follow and contribute | Alex opens the probation case and contributes comments/evidence. | Alex can read the 30 November target, expectations and check-ins. Confidential HR preparation stays restricted. Case readership does not expose Morgan/Riley's hidden Growth feedback. | [Participation](#employee-participation-and-visibility) |
| PRB-03: run the supporting review | Casey checks/applies the AI-prepared setup and explicitly starts the ordinary Growth review, which reuses rollback findings and proceeds through its stages and approval. | Growth approval confirms its explicit skill-level result. Probation still requires its separate Personnel outcome decision. | [AI preparation](../growth/02-reviews.md#ai-and-historical-inputs), [Review cases](../growth/02-reviews.md#business-completion-walkthrough) |
| PRB-04: record the outcome | Casey, with assigned-HR responsibility and probation-decision permission, records successful probation informed by Morgan's assessment. | Alex can read the recorded outcome. Growth approval alone does not grant this authority or decide probation. | [Decision authority](#decision-authority), [Participation](#employee-participation-and-visibility) |
| PRB-05: extend when needed | In an alternative active-case branch, Casey uses extension permission to record a reason and move the end date to 31 December. | Alex can see the extension; the original 30 November date remains in history. A supporting closed review stays closed; further assessment uses a new ordinary review. | [Extensions](#extensions) |
| PRB-06: cancel when appropriate | Before case completion, Alex leaves for reasons unrelated to probation performance. Assigned HR Casey uses cancellation permission and records the reason. | Preserve completed work/history and stop obsolete case reminders. Cancellation is distinct from unsuccessful probation. A linked unfinished review continues unless separately cancelled by an authorized person; a closed review remains intact. | [Cancellation](#cancellation) |

## Evidence and open questions

Research checked 16 October 2026 supports dated probation reviews and reuse of configurable performance-review templates. It does not establish exhaustive all-skills assessment at every seniority as a universal practice.

The walkthrough still needs the founder's actual preset, published job profile and check-in plan,
current employee account link, mentor and HR assignments, and the corresponding Growth and Personnel
permissions. Use real permitted rollback evidence, review the suggestions produced with the
organization's provider, and confirm that the shared dates, outcome and extension or cancellation
reasons are appropriate for the mentee. Use disposable parallel cases for destructive walkthrough
branches. Probation is a [required first-release journey](../release-scope.md#agreed-core-workflows).
The Hiring handoff has its own
[acceptance cases](../hiring/02-recruiting-workflow-proposal.md#acceptance-for-this-slice).

## External references

Reference examples inform the model; they do not add requirements or universal employment rules.

- [UCL Probation and Induction Policy, §§1–2, 9, 16, 20–25, 29–35](https://www.ucl.ac.uk/human-resources/hr-policies-procedures-and-advice/z-policies/ucl-probation-and-induction-policy)
- [UKRI Probation Policy, §§1–5, 7–9](https://www.ukri.org/wp-content/uploads/2020/10/UKRI-081020-ProbationPolicyV2.0.pdf)
- [SAP KBA 2076115](https://userapps.support.sap.com/sap/support/knowledge/en/2076115)
- [Review Automations in Workflows](https://help.leapsome.com/hc/en-us/articles/35223169732509-Review-Automations-in-Workflows)
- [How to use Review templates](https://help.leapsome.com/hc/en-us/articles/360024273253-How-to-use-Review-templates)
