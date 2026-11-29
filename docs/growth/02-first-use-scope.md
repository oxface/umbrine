# First-use scope: development, reviews and probation

The framework, roadmap/mentoring/objective loop, assisted planning, native PPR and practical
experience/XP are implemented, including independent historical starting-level confirmation.
Supporting interfaces and remaining release questions are recorded below. Acceptance is deferred
until a suitable real-life case is available,
such as a representative employee roadmap. Automated regression and bounded evaluations do not establish
business acceptance. This page owns first-use scope and the DEV acceptance examples.

## Agreed immediate-use goals

Growth requires complete, directly usable workflows. Company-side Hiring now precedes Growth in the overall [v1 priority sequence](../release-scope.md#v1-priorities-and-scope-definition); the goals below remain required:

- The [employee–mentor objective/completion loop](#employee-and-mentor-development-journey).
- An end-to-end [performance review](02-reviews.md), including its approved result and application of explicit full-level confirmations in Personnel.
- [Probation](../personnel/02-probation.md), including a representative employee and mentor walkthrough. Its supporting assessment uses the ordinary Growth review workflow; Personnel records the separate probation outcome.

These priorities are also [required first-release journeys](../release-scope.md#agreed-core-workflows). The broader release baseline includes administration and [AI assistance](../platform/02-ai-assistance.md#product-role). Design these journeys for expected routine AI use through the [required Growth AI workflows](../release-scope.md#required-ai-workflows). Additional AI use cases require separate scope decisions. The smaller objective loop establishes business actions within these goals.

## Delivered and remaining

The development-to-review loop includes published job profiles, dated Personnel
assignments, provisional starting levels, gap planning, shared roadmaps, objective agreement and
assessment, advisory coverage checks, private assistant drafts, and full/partial PPR through
released results and explicit confirmed skill levels. The implementation guides linked below own
the exact boundaries and verification evidence.

[Practical experience and XP](03-practical-experience-implementation.md) now records reusable
active-use periods/evidence, applies organization conversion policies, avoids same-skill overlap
credit and confirms selected experience through final PPR approval. Numeric thresholds remain
separate from human rubric-point judgments. Personnel technology-experience entries support
Projects expert discovery. Broader technology profiles, CV authoring and integration of project/time
records into Growth retain their separate scope.
[Historical starting ratings](02-development.md#starting-from-previous-assessments) can receive
independent confirmation in a separate workflow. [Joint cancellation](02-development.md#objective-cancellation)
lets employees and assigned assessors close an agreed objective together.

[Employee review requests](02-reviews.md#requests-preparation-and-initiation) lead to assigned HR
preparation. [Review recurrence](02-reviews.md#regular-review-recurrence) adds the Growth schedule
and due preparation reminders in the Employee Inbox. [Advisory assessor capabilities](02-development.md#classification-and-assessment-capabilities)
support review preparation. The [Employee Inbox](02-development.md#inbox-handoffs) also includes
authorized Growth actions such as objective cancellation. In-app and managed-email notifications
cover current review preparation/contributions/decisions and objective handoffs. Durable read and
delivery receipts, live eligibility checks and organization email preferences support delivery; the
[shared notification rules](../platform/02-personal-work.md#notifications-and-reminders) own its
current coverage and remaining policy.
[Personnel probation](../personnel/03-probation-implementation.md) supports presets, employee
participation, extensions, cancellation and a separate outcome informed by an ordinary Growth
review. Probation business acceptance is pending.
[Job profile drafting](03-assistance-implementation.md#job-profile-drafts) and
[skill tag suggestions](03-assistance-implementation.md#skill-tag-suggestions) support framework
maintainers alongside manual authoring. Framework spreadsheet imports remain outside v1.

The delivered development-to-review loop is available for real-life use. Its acceptance remains
deferred until that use occurs. Desktop/mobile regression covers recorded-work preparation, bulk XP
proposals, optional self/consolidation coverage checks, final approval and subsequent review reuse.
Bounded live coverage evaluations and judge calibration provide model-quality evidence for those
checks. Practical-experience acceptance, usefulness across all assistant workflows and an end-to-end
real-company scenario remain open; automated checks do not replace that acceptance or complete the
broader v1 scope.

## Supporting interfaces and remaining scope

- Employee personal work aggregates current responsibilities and routes people to permitted domain
  actions. Growth owns the authority to complete its actions.
- In-app notifications and optional email scanning use current domain projections, durable receipts,
  delivery leases and recipient checks. Completed, reassigned or revoked work stops appearing as
  actionable work. More granular workflow preferences, escalation and additional timing rules remain
  focused design; production delivery needs environment verification.
- Evidence currently uses supplied text and unfetched HTTP/HTTPS references. File formats, limits,
  storage interfaces and source-specific retrieval require separate design.
- Reopening accepted work and deliberate reuse against
  changed requirements remain design work. Broader technology profiles and project/time integration
  retain their separate scope.

[Personal work](../platform/02-personal-work.md), [AI rules](../platform/02-ai-assistance.md) and
[identity evidence limits](../architecture/03-identity-and-isolation.md#evidence-and-open-questions)
own the shared contracts. New consumer interfaces still need authorization/revocation and atomicity
evidence; local identity does not establish production federation readiness.

## V1 feature boundary

The agreed journeys require the following depth. This synthesis brings together the existing decisions; it adds no further feature selection.

| Area | Required business scope | Owning rules |
| --- | --- | --- |
| Framework and mentoring | Organization-owned skills, cumulative proficiency expectations, target profiles and optional grouped tags; manual/copy-paste setup; mentoring, roadmap assessors with any-one objective decisions, specialist feedback and handover. | [Framework](02-development.md#framework-and-roadmaps), [publication](02-development.md#framework-publication), [assignments and readership](02-development.md#mentoring-and-approver-assignments) |
| Roadmaps and objectives | Ongoing personal roadmap, optional planning periods/deadlines, per-skill progress views and self-tracked completion; rubric-linked/custom objectives, agreement for human acceptance, evidence-backed claims, retained partial findings, return/resubmission and cancellation. | [Planning/agreement](02-development.md#roadmap-planning-and-agreement), [rubric coverage](02-development.md#rubric-coverage), [claims](02-development.md#completion-claims), [cancellation](02-development.md#objective-cancellation) |
| Starting baseline and experience | Manually entered prior ratings with dates, source mappings and independent confirmation; practical-experience evidence with optional organization-defined XP thresholds. | [Starting baseline](02-development.md#starting-from-previous-assessments), [experience](02-development.md#practical-experience) |
| Performance reviews | Full/partial reviews; employee requests and assigned-HR preparation/initiation; adjustable scope/participants and advisory assessment capabilities; recurrence indications; independent overlapping contributions, combined coverage checks, focused returns, explicit deferrals, consolidation, cancellation and final approval/closure. | [Review behavior](02-reviews.md) |
| Reuse and official results | Assemble permitted prior results, experience and Growth work; carry forward matching unchanged accepted findings; explicitly include later completed work; apply approved full-level confirmations in Personnel and preserve closed results. | [Review inputs](02-reviews.md#review-input-assembly), [closure/reassessment](02-reviews.md#closure-and-subsequent-assessments), [Personnel confirmations](../personnel/02-people-and-relationships.md#confirmed-skill-levels) |
| Probation | Reusable organization presets and ordinary supporting reviews, employee participation, and separate Personnel outcomes, extensions and cancellation. | [Probation](../personnel/02-probation.md) |
| AI assistance | Roadmap/objective drafting, completion-claim review, assessment contributions, consolidation and HR review preparation including probation, using the shared manual/AI authoring workflow. | [Required workflows](../release-scope.md#required-ai-workflows), [shared authoring](../platform/02-ai-assistance.md#one-authoring-workflow) |
| Employee Portal | Assigned actions, objective/review progress, permitted results and employee probation participation. | [Employee behavior](../employee/02-behavior.md), [Growth handoffs](02-development.md#inbox-handoffs), [review visibility](02-reviews.md#employee-visibility-and-progress) |

Personnel's technology-experience entries support expert discovery; broader technology profiles
and CV workflows retain their [non-core deferred status](02-development.md#technology-knowledge-and-experience). Growth framework file/spreadsheet imports are not required for v1; manual entry and copy-paste follow the [wording-preservation rules](02-development.md#framework-publication). Historical-review and in-flight-workflow imports retain the [existing import boundary](../platform/02-data-and-content.md#import-and-onboarding); manually recording a sourced starting baseline does not reconstruct those workflows. Further AI use cases require a separate scope decision.

## Supporting setup

The following dependencies support the selected workflows. Owning documents distinguish current
configuration from the remaining release work. The [supporting foundation](../release-scope.md#foundation-for-the-first-useful-workflows)
supplies organization/access and basic Personnel capabilities.

| Area | Supporting setup or result path |
| --- | --- |
| [Organization and access](../platform/02-organizations-and-access.md) | An organization; invitations/acceptance and active memberships for participants; applicable capability configuration; explicit grants for their business responsibilities. Technical organization administration remains separate from private HR/Growth authority. |
| [Personnel](../personnel/02-people-and-relationships.md) | Authoritative person/company records; trusted person/account links where person-specific actions require them; assigned responsible HR with the relevant permissions; current confirmed skill levels from independently confirmed starting baselines or approved reviews, with source/history. |
| [Growth](02-development.md) | Published definitions sufficient for the selected assessment; mentoring/objective-approver assignments; objectives and evidence; configured review scope, stages, assessors, consolidator and final business approver. HR explicitly initiates the review. |
| [Probation in Personnel](../personnel/02-probation.md) | Dates, expectations and responsible people; a configurable preset preparing the ordinary Growth review; an authorized, separate Personnel outcome and extensions if exercised. |
| [Employee Portal](../employee/02-behavior.md) | Organization context and navigation; personal inbox and action screens; objective/review progress and permitted results; employee probation visibility and contributions. |
| [Shared conventions](../platform/02-shared-conventions.md) | Resumable drafts/autosave, scoped source access, evidence, attributable history/audit, and the agreed inbox/notification/reminder behavior. |
| [AI availability](../platform/02-ai-assistance.md#privacy-and-funding) | Explicit Operator-granted inference allowance and applicable capability availability so the required assistance can be exercised. |

Personnel preparation and account/admission work can proceed in parallel. Check a person/account link or membership when an action needs it, under the [onboarding rules](../personnel/02-onboarding-and-offboarding.md#onboarding).

Project-owned history becomes a dependency when the selected work uses it. Custom objectives and directly described evidence can support the initial development loop. The agreed administration baseline is required for deployment even when this simulation uses less. [Release scope also requires Time Reporting and Handbook](../release-scope.md#agreed-additional-workflows). Hiring is now included in the [v1 scope pass](../release-scope.md#v1-priorities-and-scope-definition); [PIPs remain deferred from the first release](../release-scope.md#deferred-from-the-first-release), along with broader staffing.

## Proposed actors and walkthrough

The simplest proposed simulation uses two application users:

| Participant | Proposed responsibilities |
| --- | --- |
| Mentor / coordinator | Mentor/objective approver; organization setup and framework maintenance; assigned HR; review consolidator and final business approver; probation decision. Each responsibility needs its applicable assignment and permission. |
| Employee | Prepare development work and evidence, submit completion claims and self-assessment, contribute to probation and read permitted progress/results. |

Combined responsibilities do not create automatic authority. Configure the current assignments and
business permissions explicitly and retain attribution for each action. An independent approver
confirms formal review levels. Assigned HR with a separate permission can confirm shared historical
baselines. Additional assessors can be included in the configured review stages when needed.

1. Establish the organization and participant memberships. Prepare Personnel records in parallel, link the intended users through the trusted flow, and assign business permissions and employee-specific HR responsibility.
2. Prepare/publish the relevant framework, assign the mentor/objective approver, and configure probation dates, expectations, responsible people and its review preset. AI helps draft the supporting review setup; HR checks and adjusts the configuration, people and timing.
3. Exercise objective agreement, completion claims, returns/resubmission and acceptance with evidence. Retain the resulting judgments for review input assembly.
4. Assigned, authorized HR explicitly initiates the review at the appropriate point. Run the configured assessment stages, consolidation and business approval. The approved review releases feedback under its normal rules and applies explicitly confirmed full skill levels in Personnel.
5. Record the separate, authorized Personnel probation outcome, using the assessment. Preserve the case, supporting review and attributable history.

The [release baseline](../release-scope.md) owns inclusion. Current authorization and source mechanisms
are documented in [roadmaps](03-roadmaps-implementation.md), [mentoring](03-mentoring-implementation.md)
and [native PPR](03-performance-reviews-implementation.md). Remaining behavior choices stay below.

## Remaining focused design

The owning [development](02-development.md#open-questions), [review](02-reviews.md#open-questions) and
[probation](../personnel/02-probation.md#evidence-and-open-questions) documents retain unresolved policy,
more granular notification policy, source ingestion and probation/review coordination. The two-user simulation remains a proposed way to exercise the selected behavior; its combined responsibilities are not a mandatory organization model.

## Business acceptance examples

The following working acceptance cases make the agreed outcomes concrete, with stable DEV, REV and PRB identifiers, preconditions/actions and observable outcomes. They are not executed checks or an exhaustive acceptance specification. Each owning document links the rules it applies.

The main sequences use the relevant preceding state. Handover, cancellation, stage-return and probation extension are explicitly identified branches rather than actions to perform after a process has already closed. The [foundation criteria](../platform/02-foundation-acceptance.md) supply admission and permission prerequisites.

The illustrative participants are Alex, the employee; Morgan, Alex's mentor and assigned roadmap assessor; Riley, another assessor; Jordan, the configured consolidator; and Casey, Alex's assigned HR. Morgan also assesses the later review. Casey has the separate permissions for review initiation, final business approval and probation decisions. Every participant has the applicable membership, person/account link, assignment and scoped permission. The separate names exercise readership and handoffs; permitted responsibilities can be combined as in the two-user simulation above.

The sample skill is **Deployment rollback**. Its published Level 2 rubric has two points: **T**, explain rollback preparation and verification; and **P**, demonstrate a tested rollback. Alex's current Level 1 comes from an earlier approved and closed review. These names, levels and rubric points are illustrative organization content. The examples retain the same rubric revision and assume no conflicting newer evidence.

| Cases | Concrete outcome |
| --- | --- |
| DEV: [Employee–mentor loop](02-first-use-scope.md#business-completion-walkthrough) | Accept T and P through returned and resubmitted work; retain Level 1 until a separate review confirms a full level. Exercise independent agreement, handover and cancellation branches. |
| REV: [Performance review](02-reviews.md#business-completion-walkthrough) | Reuse T/P, collect staged contributions, consolidate and explicitly confirm Level 2. Exercise stage returns, later-work inclusion, partial findings and cancellation without rewriting closed reviews. |
| PRB: [Probation](../personnel/02-probation.md#business-completion-walkthrough) | Use the ordinary review to inform a separately authorized Personnel outcome, extension or cancellation. |

Repeat selected assisted-authoring cases with complete manual input while inference is available and again when unavailable, under the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow). Generation, explicit application and the feature's normal business transition remain separate actions.

Dated recurrence cases use the agreed [approval/closure anchor](02-reviews.md#regular-review-recurrence), including early partial reviews. Initial HR-set targets, cancellation behavior and shared full/partial recurrence remain part of the same bounded acceptance pass.

## Employee and mentor development journey

Agree planned work and evidence with an assigned roadmap assessor, submit a completion claim,
then accept or return it for revision. Saving never makes the next business transition. Solo
self-tracking remains available independently of agreement or the next review date. Required
assistance supports the same human actions under the [shared authoring rules](../platform/02-ai-assistance.md#one-authoring-workflow).

### Business completion walkthrough

This business acceptance example uses [Alex, Morgan and the sample rollback rubric](02-first-use-scope.md#business-acceptance-examples). Morgan is both Alex's mentor and an assessor assigned to this roadmap. The agreed objective will require explaining rollback preparation/verification (T) and demonstrating a tested rollback (P), with a written explanation and test results as evidence. The linked behavior documents remain authoritative.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| DEV-01: prepare and refine | Alex requests an objective addressing T/P, reviews and applies the first AI proposal to the draft, then edits the explanation activity and requests refinement of the practical activity. | The refinement arrives as a proposal. Alex's explanation edit survives applying the selected practical refinement. The result stays an editable, unagreed draft; generation does not make an agreement decision. | [Drafting](02-development.md#ai-assistance), [shared authoring](../platform/02-ai-assistance.md#one-authoring-workflow), [refinement](../platform/02-ai-assistance.md#iterative-drafting-and-refinement) |
| DEV-02: resume | Alex leaves and later returns to the saved objective draft and conversation. Morgan reads the objective with the appropriate permission. | Alex can continue from the saved draft and earlier feedback. Morgan's objective readership does not reveal Alex's private drafting dialogue. | [Resumption](../platform/02-ai-assistance.md#iterative-drafting-and-refinement), [conversation visibility](../platform/02-ai-assistance.md#conversation-visibility) |
| DEV-03: request and record agreement | Alex saves the draft, then explicitly requests Morgan's agreement on T/P work and evidence expectations. | Saving alone creates no agreement request. The explicit request creates Morgan's inbox work and notification. Morgan records agreement for this objective; other draft objectives do not hold it up. | [Agreement](02-development.md#roadmap-planning-and-agreement), [handoffs](02-development.md#inbox-handoffs) |
| DEV-04: submit theory evidence | After agreement, Alex submits the written explanation without practical test results. Morgan uses AI review assistance, then judges the evidence. | Morgan receives the review work. AI highlights missing practical evidence and suggests verification questions. Morgan retains a positive T judgment and returns the claim for P. The objective remains open and Alex's confirmed level remains Level 1. | [Claim review](02-development.md#ai-assistance), [partial judgments](02-development.md#completion-claims) |
| DEV-05: revise and resubmit | Alex adds practical test results to the returned claim, saves unfinished changes, then explicitly submits the revised claim. | Saving alone does not resubmit. Morgan reviews the latest submitted revision. The earlier submission, T judgment and return explanation preserve their evidence and attribution. | [Claim revisions](02-development.md#completion-claims), [handoffs](02-development.md#inbox-handoffs), [history](../platform/02-shared-conventions.md#business-audit) |
| DEV-06: accept and retain | Morgan records the P judgment and accepts the agreed objective's completion. | T and P retain their respective evidence and assessment context. The objective is completed; Alex's confirmed level stays at Level 1. | [Completion meaning](02-development.md#completion-claims), [Personnel levels](../personnel/02-people-and-relationships.md#confirmed-skill-levels) |
| DEV-07: reuse in a later review | Casey initiates an authorized review including the accepted T/P judgments against matching unchanged requirements. | T/P satisfy those points without Alex retyping evidence or assessors approving them again. A new full-level confirmation still needs that review's explicit business approval. | [Reuse](02-development.md#assessment-reuse), [review inputs](02-reviews.md#review-input-assembly), [review case](02-reviews.md#business-completion-walkthrough) |
| DEV-08: hand over unchanged pending work | Before completion, an authorized Growth coordinator assigns an eligible, permitted replacement roadmap assessor. The agreement and pending claim are unchanged. | The replacement can review the pending claim without renewed agreement or employee resubmission. Mentoring and objective-approval responsibilities retain their separate assignments and readership. | [Approver handover](02-development.md#mentoring-and-approver-assignments) |
| DEV-09: cancel unfinished work | Instead of completing the objective after DEV-04, Alex and an assigned assessor agree to cancel it with a reason. | Retain the T judgment, submitted evidence and history. Record cancellation rather than completion, and end obsolete objective actions/reminders. Cancellation supplies no full-level confirmation. | [Cancellation](02-development.md#objective-cancellation) |
| DEV-10: track work without an approver | Before a mentor or approver is assigned, Alex records an objective, notes and evidence, then marks the work self-completed. | Planning and self-tracking work without an agreement request. The result remains visibly self-reported and creates no accepted rubric findings or confirmed level. Existing work can later be assessed without recreation. | [Planning/self-tracking](02-development.md#roadmap-planning-and-agreement) |
| DEV-11: change reviewed source material | Alex requests an AI coverage check, then edits its notes before submitting a completion claim. Later, Alex edits notes used by an accepted claim. | The earlier AI check becomes outdated. The accepted judgment retains its exact submitted descriptions and evidence versions; later edits do not silently rewrite what Morgan assessed. | [AI review](02-development.md#ai-assistance), [evidence history](02-development.md#completion-claims) |

The [inbox handoffs](02-development.md#inbox-handoffs) let each participant find their next action. [Participant access](02-development.md#mentoring-and-approver-assignments) and [shared AI rules](../platform/02-ai-assistance.md) govern the records and evidence available throughout. Remaining behavior choices stay in their owning documents below.

DEV-08 and DEV-09 are alternative branches before DEV-06. Repeat the ordinary authoring and review actions with complete manual input while inference is available, and again when it is unavailable. The same explicit agreement, submission and completion decisions remain available under the [manual/AI authoring rules](../platform/02-ai-assistance.md#one-authoring-workflow).
