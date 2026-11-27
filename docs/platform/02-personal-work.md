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

Start with in-app notifications and email. The inbox represents pending work; notifications draw attention to events and actions, and marking a notification read does not complete its business action. Relevant initial scenarios include invitations and newly assigned actions; exact event coverage and delivery preferences remain to be designed. Teams and other external channels are deferred.

Include reminders for pending work in the initial direction. The responsible module determines whether the underlying action is still relevant. Reminders must stop when it is completed, cancelled or no longer assigned to that recipient. Performance review preparation uses the assigned HR member's live Growth schedule. The Employee
Notifications page shows due or overdue work and retains read state for each recipient, employee and
review target date while the reminder is active. Managed email sends once per target and recipient
during normal delivery. A draft, a disabled cadence or loss of eligibility hides the reminder and
stops new attempts. Timing and frequency for other events remain open.

Send notifications from an Umbrine-owned domain, clearly identifying Umbrine as the sender and the relevant organization in the message. This is preferred over a customer-domain sender that may still appear external to recipients. Customer-specific SMTP, sender domains and From-address configuration are outside the planned scope; revisit only if a concrete customer requirement justifies it. See [notification delivery](../architecture/03-operations.md#notification-delivery) for supporting evidence and technical constraints.

## External reference context

The following findings were recorded on 15 October 2026 from official product documentation. They are supporting examples, not additional Umbrine requirements or a workflow-engine selection; they have not been freshly verified during cleanup.

- **Human work can be a waiting point in a process.** Camunda describes a user task as software-assisted human work: the process waits for the task to complete before continuing. Tasks can direct a person to an application rather than requiring a centrally hosted form. [Camunda: user tasks](https://docs.camunda.io/docs/components/modeler/bpmn/user-tasks/)
- **Assignment and completion are distinct.** Camunda separates the person assigned to a task from its work state; an assigned task may remain open. Its documentation also requires applications to define validation and access control appropriate to their use case. [Camunda 8.9: user task lifecycle](https://docs.camunda.io/docs/8.9/apis-tools/frontend-development/task-applications/user-task-lifecycle/)
- **Multiple participants do not imply one universal approval rule.** Power Automate documents different policies, including collecting every approver's response, accepting the first response, and requesting approvals sequentially. The policy determines when the approval request completes. [Microsoft: get started with approvals](https://learn.microsoft.com/en-us/power-automate/get-started-approvals)

The approval-policy examples remain future reference. Current leave behavior is specified in [Personnel absence](../personnel/02-absence.md), and Hiring configuration in [Hiring assessment](../hiring/02-assessment.md).

## Open questions

Concrete inbox lifecycle/presentation, issue-refresh mechanisms, module-specific eligibility and any configurable assignment policy await design. Notification event coverage, preferences, reminder timing/frequency/limits and configuration ownership remain open. Shared queues, group claiming, ad hoc tasks, escalation processes and reminder-rule builders are deferred.
