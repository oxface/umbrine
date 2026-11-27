# Personal work, notifications and reminders

Employee presents the personal inbox; the responsible business module owns every action's meaning, eligibility and outcome. Exact inbox/notification module packaging is undecided.

## Product-defined actions

Start the personal assigned-work experience with actions arising only from product-defined business processes, such as completing a self-assessment, submitting interview feedback or approving a result. Each action has one named assignee. Several people contributing to the same performance review or interview can have separate individual actions. Group-owned actions, shared queues and claiming are deferred until a concrete process requires them. Arbitrary user-created tasks are outside this initial scope. The Employee application presents a personal inbox aggregating module-owned actions.

Product-defined processes need not force every organization to follow an identical fixed sequence. The responsible backend module implements their business meaning and rules, with focused configuration presented through the relevant application. [Hiring pipelines](../hiring/02-assessment.md#pipeline-and-decisions) allow organization presets, stages, participants and progression approval within product-defined capabilities. This is distinct from letting customers define arbitrary operations, branching, parallel steps and cross-application orchestration through a general process builder.

Inbox actions need domain-specific user experiences. Self-assessment and assessor contributions use assessment screens; leave approval and accepting responsibility coverage use their own relevant views. The inbox provides a common summary/navigation experience while the owning feature supplies the action UI, validation and business outcome. A personal portal may present these experiences without owning all their business logic. Shared UI components are possible; a generic form renderer, runtime plugin system and universal completion operation are not selected. Entry visibility does not replace authorization and current-state checks when opening or acting on the underlying process.

Assignment identifies responsibility; it neither completes the work nor grants authorization. Customer-defined workflows remain a possible later expansion, to revisit only when concrete Umbrine use cases justify it. No graph engine, runtime plugin system or general builder is selected.

## Responsibility readiness

Pending responsibilities can be manually reassigned by authorized coordinators. Surface a clear warning when a process lacks the people needed to perform its remaining required actions, including after membership suspension. The responsible module defines required responsibilities and applicable eligibility; a shared application presentation can mark affected records as needing attention. Apply the [shared draft/validation rule](02-shared-conventions.md#drafts-and-validation): permit incomplete drafts with warnings and block only transitions whose required responsibilities cannot be fulfilled. Do not freeze unrelated work or infer replacement people automatically. Completed contributions retain their provenance and are not invalidated merely because their author later loses access.

Definition validation and live-process validation are distinct. A template may legitimately name a responsibility resolved only when work starts. A Personnel record without an account is also valid unless the particular responsibility requires authenticated action in Umbrine. Evaluate the actual remaining business obligation rather than treating every absent account or suspended historical contributor as a process defect. Membership suspension may proceed before pending responsibilities are reassigned; surface the resulting issues for authorized resolution. Detailed rules, issue-refresh mechanisms and any organization-configurable policy await module design; no general policy or workflow engine is selected.

## Notifications and reminders

The Employee Inbox represents pending work. In-app notifications call attention to new work,
deadlines, decisions and relevant changes. Marking a notification read leaves the business action
pending. Email is appropriate when someone needs to act, a deadline is approaching, or a decision
changes what they can do. A single Notifications list shows the newest activity first across
workflows, with the source on each item. The relevant business record keeps the details.

The responsible module decides when work is actionable and who may see it. An active notice clears
and further reminders stop on submission, cancellation, reassignment or loss of access. A newly
assigned recipient can receive their own notice. Use a single email for each assignment or return,
with separate reminder timing where the owning workflow needs it. Distinct decision notices may
remain available after a task has cleared. Email links recheck current access, and message bodies
omit assessment feedback, reasons for sickness and other restricted detail.

Account invitations already use managed email. Performance review notifications cover preparation
deadlines, new and returned assessments, consolidation and approval handoffs, review requests and
their decisions, and released results. They use **Employee → Notifications** and managed email. Read state belongs to the
recipient and the specific occurrence. Review preparation uses the assigned HR member's live
schedule. Assessment work becomes eligible as its stage opens. [Growth review rules](../growth/02-reviews.md#assessment-stages)

Growth objective notices cover agreement requests, submitted completion claims, and agreements or
claims returned for revision. Eligibility follows the current objective and assessor assignment.
[Objective handoffs](../growth/02-development.md#inbox-handoffs)

Planned leave uses **Employee → Notifications** and managed email for approval and
coverage assignments, requester decisions, coverage declines and participant cancellation notices.
[Personnel owns the recipients and relevance rules](../personnel/02-absence.md#planned-leave-notifications).

Probation sends assigned HR follow-up and decision-ready notices, and tells the employee when
an extension, cancellation or outcome is recorded. [Probation rules](../personnel/02-probation.md#notifications)

Starting onboarding or offboarding notifies the assignee of each pending checklist activity.
[Checklist notification rules](../personnel/02-onboarding-and-offboarding.md#assigned-activity-notifications)

Expert invitations notify the selected employee. Accepting or declining notifies the coordinator.
The employee opens the invitation in **Inbox** and the coordinator opens their request in **Projects**.
[Expert engagement rules](../projects/02-behavior.md#subject-matter-expert-engagement)

Project assignment managers receive pending occasional-work requests. The requester receives the
approval or decline. Withdrawal clears the queue notice. [Assignment request rules](../projects/02-behavior.md#assignment-requests-for-occasional-work)

Time Reporting notifies designated project reviewers and overtime approvers of pending reviews,
and the reporter of their decisions. Work entered in one submission is grouped per project and
reporting month. The same flow covers hours adjustments and linked reallocations. Personnel
absence corrections notify authorized coordinators while pending and the affected reporter after
application. [Submission and review](../time-reporting/02-behavior.md#submission-and-review)

Handbook publication notifies organization members who can read the published page. Draft saves
do not publish a notice. A newly published revision replaces the notice for the previous one.

Hiring notifies assigned opening coordinators and reviewers, shared interviewers who have work
left, and assigned decision-makers when the current stage or corrected evidence needs a decision.
Links open the relevant Hiring workspace. Candidate details and feedback remain inside Hiring.

Each member can turn off workflow email for the selected organization under **Employee → Notifications**.
The in-app feed and business tasks remain available, and organization invitations use their separate
delivery channel. Email is enabled by default.

### V1 rollout

| Wave | Notification coverage |
| --- | --- |
| Performance reviews | Preparation due, open or returned assessment work, consolidation and approval assignments, review requests and decisions, and released results. |
| Growth development and Personnel | Objective agreement, claims and revisions. Leave approval and coverage requests, leave decisions, probation and assigned onboarding or offboarding activities. |
| Projects and Time Reporting | Expert invitations and responses, assignment requests and decisions, time and overtime reviews, corrections, reporting deadlines and closure changes. |
| Hiring and organization | Assigned opening or interview work, feedback or decision handoffs, and Handbook publication for the appropriate readership. Account invitations use the existing managed email path. |
| Delivery controls | Follow-up timing, channel preferences, and the operational evidence needed to verify delivery and resolve failures. |

Send from an Umbrine-owned domain, identify the relevant organization, and use the existing managed
relay. The owning workflow controls timing, grouping and relevance. [Delivery operations](../architecture/03-operations.md#notification-delivery)

## External reference context

The following findings were recorded on 15 October 2026 from official product documentation. They are supporting examples, not additional Umbrine requirements or a workflow-engine selection; they have not been freshly verified during cleanup.

- **Human work can be a waiting point in a process.** Camunda describes a user task as software-assisted human work: the process waits for the task to complete before continuing. Tasks can direct a person to an application rather than requiring a centrally hosted form. [Camunda: user tasks](https://docs.camunda.io/docs/components/modeler/bpmn/user-tasks/)
- **Assignment and completion are distinct.** Camunda separates the person assigned to a task from its work state; an assigned task may remain open. Its documentation also requires applications to define validation and access control appropriate to their use case. [Camunda 8.9: user task lifecycle](https://docs.camunda.io/docs/8.9/apis-tools/frontend-development/task-applications/user-task-lifecycle/)
- **Multiple participants do not imply one universal approval rule.** Power Automate documents different policies, including collecting every approver's response, accepting the first response, and requesting approvals sequentially. The policy determines when the approval request completes. [Microsoft: get started with approvals](https://learn.microsoft.com/en-us/power-automate/get-started-approvals)

The approval-policy examples remain future reference. Current leave behavior is specified in [Personnel absence](../personnel/02-absence.md), and Hiring configuration in [Hiring assessment](../hiring/02-assessment.md).

## Open questions

Concrete inbox lifecycle/presentation, issue-refresh mechanisms, module-specific eligibility and any configurable assignment policy await design. More granular per-workflow preferences and escalation rules remain open. Shared queues, group claiming, ad hoc tasks, escalation processes and reminder-rule builders are deferred.
