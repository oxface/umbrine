# Time Reporting behavior and discussion context

## Existing direction

Time Reporting records project work, including work tracked outside Umbrine. It is separate from project task tracking and from operational reporting views in other applications. Reported work is not restricted to Umbrine-generated assigned actions.

[Projects](../projects/02-behavior.md) owns its project/customer and participation records; [Personnel](../personnel/02-absence.md) owns absence requests and records. Their definitions and source history remain authoritative wherever Time Reporting uses them.

## Purpose, coverage and users

People report their work time; both the person reporting and responsible managers can view it within their permitted scope. Internal meetings and training remain examples of reportable work, using the same project/article attribution as other work.

Reporting coordinators [monitor incomplete reporting and follow up with people](#reporting-deadlines) within their authorized scope. Additional coordination responsibilities and detailed visibility remain open. Viewing reported time is separate from responsibility for reviewing a submission.

Organization reporting coordinators can monitor project review exceptions across reporting periods. Surface projects with pending submissions or without an active, account-linked primary or substitute reviewer. Also flag projects whose only available reviewer reported pending work, as awaiting reviewer designation. Show the number of entries awaiting approval and how long the oldest current submission has been waiting. Returned entries leave the backlog until the reporter resubmits. Oversight supports follow-up, and designated project reviewers continue to handle approval decisions.

For a selected week or month, show project review status grouped by customer account, with a
group for internal projects. Reviewers see all their designated projects together and can open
the existing review queue for any row in the same period. Organization coordinators can see the
same overview across the organization and filter by either designated reviewer.

Include projects with no submissions alongside those with approved, pending, or returned time.
Show work awaiting approval and work awaiting resubmission separately. Account totals aggregate
project review status within the viewer's selected scope. Employee capacity and monthly
finalization continue to cover the person's work and absence across projects.

## Reporting coverage and completeness

To regard a week or month as fully reported, account for all applicable expected capacity through work and categorized absence. Sickness, paid vacation and unpaid vacation/days off are included in reporting coverage. Clearly distinguish unpaid absence; it still accounts for the person's time even though it is unpaid.

Keep work and absence distinguishable within reporting totals. Recording an absence category or paid/unpaid designation does not calculate entitlement or pay. [Personnel](../personnel/02-absence.md) remains authoritative for absence records; [corresponding reporting entries are generated automatically](#absence-derived-reporting).

Shared holidays and holidays for the person's dated work location reduce expected reporting hours
when they fall on a normal working day. An observed holiday reduces expected hours on its
configured working day. The same calendar supplies full-day absence hours. Organization-wide
submission deadlines follow the [shared working calendar](../platform/02-shared-conventions.md#dates-business-time-and-calendars).

For initial expected-total calculations, spread each person's weekly target evenly across the organization's normal working days. Use those daily shares to derive monthly expectations from the working days in that month and to deduct applicable holidays. For example, a 20-hour target across five working days gives a four-hour share per working day.

Those shares are a calculation aid. Reporting coverage is checked by week and month; a person can vary the hours actually worked from day to day without a requirement to match the daily share.

When Personnel has recorded employment, count working days within those periods, including both the first and last day. This applies to expected hours, full-day absence hours and the weekly regular-work allowance. Dates between employment periods contribute zero capacity. A linked profile awaiting its first recorded period uses the normal calendar and weekly target. Reporting coordinators can see a departed person's reporting period when recorded employment overlaps it, including after the person's workspace access is suspended. [Month closure](#closed-periods-and-later-adjustments) requires approvals and overtime decisions in addition to full reporting coverage.

## Project and article attribution

Every time entry must identify one specific project and one reporting article configured for that project. This applies to both regular time and overtime. Internal work uses the organization's internal projects, which are ordinary [Projects-owned records](../projects/02-behavior.md#project-context-and-assignments).

Project selection follows [Projects' assigned-project visibility rule for employees](../projects/02-behavior.md#responsibilities-and-permissions). For occasional work outside existing assignments, employees use [Projects' assignment-request flow](../projects/02-behavior.md#assignment-requests-for-occasional-work). The resulting assignment makes the project available for reporting that work; ordinary time review and overtime authorization still apply separately.

The project supplies the work/cost-bearing context; the article classifies the reported time. Each project defines its own articles to suit its purpose. An Internal work or Mentoring project can have a different set from a development project, where Management, Development and Testing are examples.

Suggested default values or templates when creating a project are a possible setup aid. Their scope and behavior, along with article administration responsibilities, remain open.

## AI-assisted time-entry drafting

AI-assisted time-entry drafting from employee notes is required for the [first deployed release](../release-scope.md#required-ai-workflows). Prepare editable entries with proposed work dates, durations, projects and reporting articles. The employee verifies and edits the draft, then explicitly submits it through the [normal reporting process](#submission-and-review).

The employee drafts additional entries for the selected open reporting month. The assistant uses
the employee's notes and their dated project assignments with each project's own reporting
articles. It asks for missing or ambiguous details. The employee can reopen their private
conversation, refine a proposal, and select which entries to save as drafts. Changes to eligible
assignments or articles require a fresh proposal. Notes and proposal history stay private when
the employee submits a draft for review. The [shared AI rules](../platform/02-ai-assistance.md)
govern source access and human adoption. Manual draft entry remains available during inference
outages, and all adopted entries use the regular review, overtime and closed-period rules.

## Submission and review

A [readmitted member](../platform/02-organizations-and-access.md#membership-readmission) can
report their own eligible work. A project reviewer or overtime approver designation from a
prior admission remains in Projects for review and confers no approval authority. The same
applies when the designated person's Personnel record is linked to a different account: the
designation is bound to the admission of the account Projects confirmed, so the new account gains
no review data or decision authority from it. Relinking the same account keeps the designation. A
Projects catalogue manager can explicitly reapprove the affected designation in its project
settings. Changing another designation leaves this decision outstanding.

People explicitly submit their reported time for review by a designated responsible person. Saving a draft records work; submission declares it ready for review, following the [shared draft conventions](../platform/02-shared-conventions.md#drafts-and-validation). [Absence-derived entries](#absence-derived-reporting) are accepted automatically from their authoritative Personnel source and do not require a second employee submission or reporting approval.

An ordinary work draft can include an optional work note of up to 500 characters. The reporter can
change or clear it before the first submission. Submission records the note with that project's
revision for its designated reviewers. Earlier submitted notes remain in the project's decision
history, and a reviewer for a different project cannot see them if the entry is reattributed.

People can submit individual selections or select all submittable entries in the filtered view. The employee and project reviewer can see the selected hours before submitting or approving them. Reviewers can review those entries without waiting for the whole week to be submitted. Submitting additional entries does not require submitting earlier entries again or withdraw their existing approvals; corrections to approved entries follow their own rules. Reporting deadlines still require the person's complete applicable capacity to be covered by submitted entries or automatically accepted absence. Draft work alone does not meet that submission requirement.

The project catalogue manager designates a primary time-report reviewer and can add a substitute.
Either can approve or return a submission attributed to that project. A reviewer cannot
approve their own time, including hours corrections and reallocations. If the primary
reviewer reported the work, the designated substitute can approve it. One decision applies to the
submitted revision, and history names the person who made it. A new configuration applies
immediately, including to submissions already waiting for review. A catalogue manager can change
the designation that decides their own pending time, because Projects history records each
designation and the entry history names the person who decided it. When a person reports work
across several projects, each project handles its own attributed time. The same person can review
several projects. Automatically accepted absence entries do not require another project review.
When a dated project assignment permits reporting the work, the reporter can see the project's
available primary and substitute reviewers by name in My time. A substitute can review even if
the primary is unavailable. The entry shows whether the reporter should submit, await review or
make a correction and resubmit. If the reporter is the project's only available reviewer,
no one else can approve the submission. It is still accepted and flagged as awaiting reviewer
designation in My time and in approval oversight, and project catalogue managers are notified
until another reviewer is designated. The reporter's month cannot close until the entry is
approved.

The reviewer can approve the submitted time or return it to the reporter with a reason for correction and resubmission. The reporter can change the entry's values, save a clarification with the original values intact, or do both. The reporter explicitly submits the entry for review again. The submission shares the latest clarification saved for the returned entry's selected project with that project's designated reviewers. Entry history retains the employee's clarification and prior review decisions. The [shared business audit rules](../platform/02-shared-conventions.md#business-audit) apply throughout.

Project reviewers can work from a single queue across their designated projects, filter for entries awaiting approval, and approve selected submissions together. Every selected revision must still be awaiting approval and within the reviewer's scope. If any revision fails that check, the batch leaves all entries unchanged. Each approval is recorded on its entry.

Project coverage shows the people assigned during a selected week or month and anyone with submitted work for that project in that period. It separates hours awaiting approval from approved hours and shows hours submitted after the applicable cutoff. Dated assignments establish participation. They carry no allocation of expected reporting hours, so a project row with no submitted hours only shows that the reviewer has received no current submission for that person. The person's expected capacity and accepted absences are assessed across projects.

Editing while review is pending remains open. Submission and approval of reported time are separate from overtime authorization; project review responsibility does not establish overtime approval authority.

### Corrections to approved time

While the reporting period remains open, use the same Return for correction flow for already approved time. Returning it requires a reason and withdraws its current approval. The reporter corrects the returned time and explicitly resubmits it through the usual review flow. Source-driven changes to [automatically accepted absence entries](#absence-derived-reporting) follow their owning automatic-update rules.

The reporter can request a correction. The project's designated reviewer decides whether to return the approved time, either following that request or after spotting an issue themselves.

Preserve the previously approved content and approval decision in history, along with the return reason, revisions and subsequent review decisions. A [closed period](#closed-periods-and-later-adjustments) uses the later-adjustment rule below. Overtime requests for the corrected work follow the [rule for resubmitted work](#overtime-after-resubmitted-work).

### Closed periods and later adjustments

Close each person's reporting month independently, covering their work and absence across all projects. One person's unfinished reporting does not prevent closing another person's month. An authorized reporting coordinator explicitly performs closure once the required checks pass. The organization chooses who has this authority and for which people.

Closure is a separate manual action that can happen after the reporting deadline. Reaching or missing the deadline does not lock the month.

Closing a reporting period protects its approved reports from ordinary edits and returns. Handle corrections to a closed month through adjustments in a later open period, retaining a reference to the original work. The closed month's approved reports remain intact. Exceptional reopening is deferred beyond v1, as confirmed on 21 October 2026 under the [release boundary](../release-scope.md#deferred-from-the-first-release).

Closure requires:

- Full expected capacity accounted for through work and categorized absence.
- Every included report and correction to have its required reporting approvals.
- Each relevant overtime request to have an explicit approval or refusal.

An overtime refusal remains visible with the worked hours and does not authorize them. Meeting the required checks permits the coordinator's explicit closure action; it does not close the month automatically.

A month can close with approved provisional hours when its other required checks pass. An
authorized reporting coordinator can explicitly count submitted, pending leave as provisional
hours for closure, but not for their own month. A coordinator may close their own month only
if all normal checks pass without counting pending leave. Otherwise a different authorized
coordinator must close it, subject to the same readiness checks. The closure review offers
counting pending leave only for other people's months. Personnel approval and
coverage continue independently. After closing,
a matching confirmation resolves the pending source in history. Rejection or a changed quantity
uses the later-adjustment workflow. Closure does not confirm that the expected work has happened; retain that distinction and reconcile with actual work afterward. Handle later differences through the agreed adjustment flow.

Keep prior-period adjustments separately identifiable from current-period work and absence. They do not change whether the current week or month is fully reported: additions do not satisfy its expected capacity, and reductions do not create a current-period reporting shortfall.

Distinguish the actual work date from the later open reporting period in which its adjustment is recorded. Retain the original date even when the adjustment is included in a later month. The correction's submission date remains part of its attributable history.

For an hours correction, the employee opens an original approved work entry in the closed month,
enters a signed change and a reason, and saves a draft in a later open month through the current
month. The correction retains its original project, article and work date. The current project
reviewer can return it for revision or approve it. Once approved, it takes effect. Another correction
references the same original entry, and the running total for that entry must stay between zero
and 24 hours. Limit each original entry to one adjustment in progress at a time. When a positive
correction adds excess hours to the original week, project approval creates a separate pending
overtime request for the added excess. An overtime decision is required before the adjustment
month can close.

Detailed readiness rules and administration of closure authority remain open. Reassessment of the original period's completeness and effects on existing overtime approvals also require decisions. Any future exceptional reopening process needs its own authority and audit design. The [shared business audit rules](../platform/02-shared-conventions.md#business-audit) apply to adjustments; invoicing and accounting remain outside the initial scope.

### Reallocation corrections

Support linked reductions and increases to correct the allocation of reported time between projects or articles. Each part retains its own project and applicable article. A reallocation preserves the total worked hours and does not itself create additional overtime.

For example, eight hours pre-reported for Project A on the 31st may actually have been six hours for A and two for B. After the month closes, record a linked correction of minus two hours for A and plus two for B in a later open period, retaining the original work date. The closed report and current-period completeness follow the [existing adjustment rules](#closed-periods-and-later-adjustments).

The employee selects an eligible destination project and reporting article for the original work
date. Moving hours between articles within one project requires one project decision. Moving
hours between projects requires a decision for each project. A reviewer sees the adjustment
entries within their project scope.

Every affected project's designated reviewer must approve their portion before the reallocation takes effect. Apply all linked parts together once every required approval is present; individual approvals do not apply one side on its own.

If any reviewer returns a pending reallocation, send the whole correction back to the reporter for revision and resubmission. Every affected reviewer must approve the revised allocation again; earlier approvals remain in history and do not carry forward. Preserve previous decisions and return reasons.

Withdrawal of a pending correction and changes to an already effective correction remain focused design. Invoicing and accounting consequences remain outside the current scope.

## Weekly expectation and overtime

The organization sets a default weekly reporting target, with a different target configurable for an individual, such as someone working part-time. Each person has one overall weekly expectation across all projects. Apply the [applicable holiday adjustment](#reporting-coverage-and-completeness), compare the person's reported total with their weekly expectation and show any unreported balance.

These targets describe reporting expectations independently of project allocation. A different weekly total does not itself select individual working-day schedules; the [shared organization-calendar scope](../platform/02-shared-conventions.md#dates-business-time-and-calendars) still applies. Configuration authority and the timing of target changes remain open.

Categorized absence, including sickness and paid/unpaid leave, counts toward the applicable weekly target when determining the remaining regular-work allowance. Worked hours beyond that allowance require explicit overtime approval. For example, a 40-hour target with eight hours of absence leaves 32 hours of regular work; working 34 hours requires approval for two hours of overtime. The absence retains its category and is not itself worked time or overtime. These cases may be straightforward to approve, but they still follow the overtime authorization process without automatic approval.

Each project designates its overtime approver separately from its time-report reviewer. The same person can hold both responsibilities. The overtime approver authorizes extra work attributed to that project; ordinary time-report review does not itself grant that authority.
An approver cannot decide their own overtime request. When the requester is the project's
approver, or the project has no available approver because the designated one has left or been
suspended, an authorized project catalogue manager designates another eligible person before the
request can be decided. Until then, the requester sees that the
request awaits reassignment, and project catalogue managers are notified about the project.
The requester's month cannot close while the request is undecided.
A catalogue manager can designate who decides their own pending overtime; project history
records the designation and the request records its decision.

The reporter identifies which project's worked hours are overtime; the person's weekly total across all projects determines whether overtime authorization is required. For example, against a 40-hour target, 24 hours on Project A and 20 on Project B give four hours of overtime. If those four extra hours were work for A, A's overtime approver handles them. Identifying the project does not itself authorize the extra hours or change the person-wide threshold.

People can record all hours actually worked while overtime approval is pending. They can also explicitly submit the time and receive ordinary time-report approval while overtime authorization remains pending. Keep the reporting approval and overtime authorization clearly distinguishable, with the extra hours still identified as awaiting authorization. Recording, submitting or approving the report does not itself authorize the overtime.

If overtime authorization is refused after the work has happened, retain the hours actually worked in the report and clearly show the refusal and its reason. Refusal does not erase or reclassify those hours as authorized work.

Each planned overtime request covers up to 24 hours for one assigned project on a current or future date. A person can hold at most a configured number (by default 10) of undecided planned requests across all projects; an approval or refusal frees a slot. The project's designated overtime approver decides both advance and actual requests. An advance request and its decision leave reported hours unchanged. When the work happens, the employee reports actual time and can apply an approved request to eligible overtime on the same project and date, up to the approved hours still available. That keeps the original authorization and leaves the ordinary project review in place. Any additional overtime can be sent for a separate decision. [Period closure](#closed-periods-and-later-adjustments) considers requests linked to reported work.

When a prior-period adjustment changes worked hours, determine whether overtime approval is needed using the week in which the work actually happened and that week's applicable target. Show the overtime approver the actual work date/original week, the extra hours, the correction reason and the later adjustment period. Recording the correction does not authorize the overtime or reopen the closed report.

Weekly target configuration does not itself select the reporting submission schedule.

### Overtime after resubmitted work

An overtime request stays bound to the reported work it identifies. When returned work is resubmitted on another project, every request for that work is voided, whether it was pending, approved directly, covered by an applied advance approval or refused. The earlier decision no longer applies to the work and stays visible as history with the original project. The original project's approver can no longer decide a voided request, and it no longer counts for [period closure](#closed-periods-and-later-adjustments). Its hours become overtime still to request; the reporter requests them again, and the new project's overtime approver decides. An applied advance approval regains the voided hours for its own project and date.

When resubmitted work stays on the same project, each request keeps its status and decision. A changed date or article, or fewer hours, keeps the approval, and the request follows the work into the week of its new date. More hours than before can add overtime, which needs its own request. Only the resubmitted work counts; private draft changes before the resubmission have no effect. [Reallocation](#reallocation-corrections) of closed-period work is a later adjustment and keeps the open closed-period question below.

## Reporting deadlines

Organizations can configure a recurring weekly deadline for submitting time, plus an additional month-end deadline when needed. Deadlines use the organization's authoritative named time zone under the [shared business-time conventions](../platform/02-shared-conventions.md#dates-business-time-and-calendars).

Set the optional weekly follow-up by weekday and local time in the reporting week or the following week. Enable the month-end cutoff independently and set it before, on or after the final calendar day. An offset can count calendar days or the organization's working days, excluding holidays and observed days off. Both rules can keep a cutoff that falls on a non-working day or move it to the previous or next working day.

An authorized maintainer can set an exact date and local time for one week or month. This overrides the recurring cutoff for that period. Preview the effective date and time for a selected period before saving. The first deadline policy applies to existing reporting periods. Later edits apply to the current and future periods, preserving the configured rules for prior periods. During a clock change, a skipped cutoff time advances to the next valid local time and a repeated cutoff time uses the later occurrence.

Weekly reporting primarily gives the organization a current picture; monthly reporting is the main reporting and finalization period. Weekly and month-end deadlines check the [same entries' submitted coverage](#submission-and-review); entries already submitted for one deadline do not need duplicate submission for another.

Treat deadlines as visibility checkpoints. Show reporting coordinators which people within their authorized scope have not fulfilled their reporting, so they can follow up. Allow late submissions while the person's month remains open and clearly show lateness. For example, missing Friday's deadline does not prevent submitting the missing hours on Monday in an open month. A missed deadline does not automatically lock reporting or withdraw existing approvals. The ordinary review, correction and overtime rules still apply; [manual month closure](#closed-periods-and-later-adjustments) is the separate locking boundary.

Reporting reminders use the same configured deadlines and reach employees who still have
unreported hours. Specify how many hours before the cutoff to send the reminder. The default
is 24 hours, and zero sends at the cutoff. A reminder is dated by the later of its reminder time,
when the deadline rules governing that period were saved and when the person's account was linked;
the [email start rule](../platform/02-personal-work.md#notifications-and-reminders) uses that date.
Complete coverage clears the notice. Closing the
month also sends the employee a separate confirmation linked to the closed reporting month.

### Weeks spanning months

A week retains its normal boundaries for reporting completeness and overtime when it crosses month-end. The month's reporting policy checks the part dated within that month; the remaining days are covered by the usual weekly reporting policy. For example, when a month ends Wednesday, 24 hours from Monday through Wednesday belong to the ending month and 16 hours from Thursday and Friday to the next month, together covering a 40-hour week. These numbers illustrate the period split; daily worked hours can still vary.

Each month can close when its own required checks pass without waiting for reports dated in the next month. Closing the month does not declare the unfinished week complete or reset its overtime threshold. Known relevant overtime requests still need decisions for closure. Later discoveries follow the original-workweek and closed-period correction rules; detailed handling of later overtime decisions affecting already closed entries remains focused design.

### Early submissions

Early submissions can include expected remaining work hours, clearly identified as provisional. [Ongoing sickness can also supply provisional coverage through the reporting period's end](#absence-derived-reporting). Reconcile provisional hours with what actually happened afterward.

After the work happens, the reporter must explicitly confirm or correct provisional work hours, even when the estimate was accurate. Support confirming unchanged hours in bulk without revisiting or re-entering each entry. For example, eight hours estimated for Friday remain provisional until the reporter confirms those hours or identifies a needed correction.

Confirming unchanged work records the later actual confirmation without requiring duplicate submission or changing the previously approved content. Retain the attributable confirmation and history even when the month has already closed. Confirmation does not itself correct inaccurate hours or approve a change. Detailed reconciliation timing and reminders remain focused design; absence-derived entries continue to reconcile through their Personnel source.

Changes to already approved time follow the agreed [Return for correction flow](#corrections-to-approved-time) while the period is open. After closure, use the [later-period adjustment path](#closed-periods-and-later-adjustments) for routine corrections.

## Absence-derived reporting

Submitting a planned leave request creates a stored, read-only Time Reporting entry with pending
status. Personnel confirmation accepts the entry automatically. Personnel rejection marks it
rejected and removes its hours from open reporting totals. Reported sickness generates
automatically accepted hours when recorded. Keep the absence category and paid/unpaid status on
the entry. Personnel owns the absence itself and Time Reporting owns its reporting entry.

For a full day of absence, generate the person's [calculated daily share](#reporting-coverage-and-completeness) on organization working days excluding holidays. For example, a 40-hour weekly target across five working days gives 16 hours of sickness reporting for Thursday and Friday, leaving 24 hours of work to account for that week. This converts absence dates into reporting hours using the existing expectation convention; it does not impose daily work quotas.

For [hour-based sickness or leave](../personnel/02-absence.md#absence-requests-and-coverage), use the explicit quantity recorded in Personnel. A two-hour absence generates two hours of reporting, preserving its category and paid/unpaid status.

While sickness has no known end date, automatically extend its reporting entries through each eligible working day as that day arrives. Generate entries for the reporting periods required by organization policy, such as each weekly reporting period, without waiting for the sickness to end. A reporting cutoff does not end or restart the Personnel sickness record. The reporter or an authorized Personnel coordinator can supply the end date under the source rules; any resulting changes follow the open/closed-month rules below.

When a reporting deadline falls before the reporting period ends, generate clearly provisional sickness entries through the end of that period for the remaining eligible working days. Reconcile them afterward with the Personnel absence record. Their automatic reporting acceptance follows the source rule below; keep their provisional status visible. They can be included in month closure when the other required checks pass. Any later differences follow the open/closed-month correction rules.

Accept these generated entries for reporting automatically, without another employee submission or reporting approval. Keep them visible in the person's report. Their acceptance comes from the authoritative Personnel source, including reported sickness that does not require planned-leave approval. This satisfies their reporting-approval requirement for month closure; the other closure checks still apply.

The organization maps each absence category to a chosen internal project and one of that project's reporting articles. An internal Absence project with Paid leave, Unpaid leave and Sickness articles is an example, rather than a mandatory set of names. Preserve the source category and paid/unpaid status regardless of the chosen reporting destination.

This mapping places absence within the same project/article reporting structure as other time and supports complete reporting with distinguishable absence categories. It does not select payroll treatment, ledger accounts, customer billing or how absence costs are allocated to other projects.

When Personnel permits and records an absence change or cancellation, automatically update the corresponding generated entries in open months. They remain accepted through their Personnel source, with prior states and the source change preserved in history.

For closed months, preserve the closed reports and automatically create proposed adjustments in a later open period, referencing the original absence dates and the Personnel change. A reporting coordinator authorized for the person must explicitly approve the proposed reporting adjustment before it takes effect. This reviews the reporting correction; it does not approve the underlying absence again. A coordinator can approve the adjustment proposed to their own reporting, and that approval satisfies the other required review for closing their own month. The approval has no discretion: the coordinator applies the proposal as recorded and cannot edit or reject it, and a newer Personnel revision supersedes a pending proposal. Personnel's own change permissions and lifecycle restrictions still govern whether a source change can be made.

Detailed source-change handling, reconciliation timing and mapping administration still require decisions. External synchronization and accounting mappings retain their deferred status.

## Business acceptance cases

[V1 business acceptance cases](02-v1-acceptance.md) exercise attribution, manual/AI authoring, incremental review, completeness/overtime, deadlines, provisional confirmation, monthly closure, later adjustments/reallocations and Personnel-derived absence. They specify observable expected outcomes rather than executed tests; the rules above remain authoritative.

## Open product questions

- [Completeness rules](#reporting-coverage-and-completeness) for target changes within a period and work on holidays.
- Authority for configuring weekly targets and when target changes take effect.
- [Overtime](#weekly-expectation-and-overtime) approver assignment, request grouping, detailed advance/retrospective handling and follow-up after refusal; reconciliation of attributed overtime with calculated weekly excess. [Resubmitted work](#overtime-after-resubmitted-work) settles attribution changes in an open period.
- Detailed employee/management/coordinator views, readership and additional coordination responsibilities.
- Timing and reminders for [provisional-work confirmation](#early-submissions) and [Personnel-derived absence reconciliation](#absence-derived-reporting).
- [Closure and adjustments](#closed-periods-and-later-adjustments): detailed readiness rules and authority administration, adjustment review, reassessment of original-period completeness and effects on existing overtime approvals, including a reallocation that moves overtime-bearing work to another project. This includes later overtime decisions affecting already closed entries in a [week spanning months](#weeks-spanning-months). Exceptional reopening is deferred beyond v1.
- Withdrawal of pending [linked reallocations](#reallocation-corrections) and changes to already effective corrections.
- Editing while review is pending.
- Administration of project-specific articles, possible project-creation defaults/templates, and reporting eligibility after project or assignment changes and for absence-derived entries.
- [Automatic absence reporting](#absence-derived-reporting): mapping administration and detailed source-change handling.
- [AI-assisted drafting](#ai-assisted-time-entry-drafting): detailed context selection and handling of ambiguous or incomplete notes.

The [shared draft, history and access conventions](../platform/02-shared-conventions.md) apply throughout.
