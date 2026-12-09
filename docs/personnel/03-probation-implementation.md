# Personnel probation implementation

[Probation business rules](02-probation.md) own the case and acceptance criteria. The Personnel
portal provides an organization-scoped **Probation** destination with an employee case view and
assigned-HR case actions. Growth owns the linked assessment and its workspace.

## Setup and authority

`personnel.probation.maintain-presets` manages organization defaults. Presets take effect when
saved. HR applies the observed preset revision to an applied person using
`personnel.probation.prepare` and current responsibility for that person. One case can be active
per person. Start dates and durations are inclusive, and check-ins are scheduled by day of
probation. Preparation lead time is advisory. The review due date is an offset from the case
target. Full-profile scope pins a published revision and seeds every skill requirement. Manual
full and partial scope start with skill selection in Growth.

After the reviewed Hiring handoff, Personnel owns the employment-period record. Its unique
source reference lets a retry recover the person and period already recorded. The probation
link identifies the person and employment period. The preset form reads the open period and its
date from the assigned-HR subject list in both entry points. The list distinguishes
a person with only closed periods from a person whose employment is tracked outside Umbrine.
Applying the preset validates the same person's open period under the responsible-HR permission
and person lock.
A unique partial index allows one case per employment period apart from cancelled cases, so a retry
recovers the original active or completed case and a cancelled case no longer blocks a new one.
A joining-date change leaves probation dates alone; the checklist workspace reports an active
case that still starts on the earlier date as a warning for HR who can work probation cases. The
[Hiring journey](../hiring/02-recruiting-workflow-proposal.md#confirmed-hire-employment-and-probation)
defines confirmation and handoff visibility.

Presets can order separate employee self-assessment and mentor stages. Case preparation selects the actual mentor
and can propose a consolidator and final approver. Growth validates live readiness at initiation.
Assigned HR can adjust the case and proposed review before handoff. After handoff, the assessment
setup is edited in Growth. Shared expectations, check-ins and confidential notes remain editable
in the active Personnel case.

Personnel ties every employee read and contribution to the live trusted account link in the
current organization. Employee access exposes shared dates, expectations, check-ins, named
mentor and attributable case history, including the recorded outcome and shared reasons. It
filters out the private setup and all historical copies of it. The case accepts a comment,
an HTTP or HTTPS evidence link, or both during active probation. Personnel stores the link
without fetching it.

The separate `personnel.probation.decide`, `personnel.probation.extend` and
`personnel.probation.cancel` grants each require current responsible-HR assignment. An employee's
own link admits employee actions only. This workflow requires an approved supporting review and
a shared note for the decision. Its two outcomes are successful and unsuccessful. Case cancellation uses a shared
reason, ends contributions and preserves the full record. The case workflow records the HR decision
independently of employment, account and onboarding/offboarding changes.

## Persistence and Growth handoff

The Personnel migration adds tenant-scoped preset and case tables. Editable plans use relational
columns and ordered check-in and stage rows. The initial Personnel case audit entry retains the
exact applied preset. The audit stream retains preset revisions, case setup revisions, assessment
links, contributions, extensions, cancellations and outcomes with their actors.
Case mutations lock the tenant-qualified case and person, check the observed case version and
commit the change and audit together. An extension moves the current date forward, preserving
the original date and the linked review's due date and lifecycle.

Preparing the assessment also requires `growth.review.prepare`. Growth creates and seeds the
ordinary draft in its own transaction using a stable assessment ID and a tenant-qualified advisory
lock. Personnel retains the assessment link and can recover it after a lost response. A repeat
handoff returns the same assessment and preserves Growth edits. Authorized HR can prepare a
replacement after Growth cancellation. Each link and replacement is attributable in Personnel
history. Growth projects the linked assessment's state after the Personnel access check. The case
link and Growth review become visible to the employee after HR initiates the review.

HR uses the existing Growth workspace for manual adjustments, AI preparation and explicit proposal
application, followed by explicit review initiation. Growth applies its usual stages, scoped
returns, release rules, consolidation, approval and confirmed-skill projection. Approval leaves
the case awaiting a Personnel outcome. An extension or cancellation never mutates the linked
review. Further assessment uses a new ordinary Growth review.

## Verification and acceptance

The probation integration scenarios cover preset history, profile scope, retry and stale versions,
account-link and HR-assignment changes, independent grants, tenant and person isolation,
private feedback, approval and skill standing, and the extension and cancellation paths. The
isolated browser journey exercises Personnel and Growth together with disposable data and the
deterministic assistant. The [employee and mentor walkthrough](02-probation.md#evidence-and-open-questions)
remains open for organizational policy and live-provider acceptance. Reminders follow the
[notification rules](02-probation.md#notifications); the employee inbox and the Hiring handoff
retain their own delivery scope.
