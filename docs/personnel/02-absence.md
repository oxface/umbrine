# Time off and absence

Personnel owns absence requests and records, including planned leave and reported sickness. Employee Portal provides employee submission, tracking and personal availability using those records and their business rules.

## Employee Leave workspace

In Employee Portal, **Leave** shows the signed-in member's own linked Personnel absences and
pending approval or coverage actions assigned to their organization account. A linked Personnel
profile is required to request leave or report sickness. Approvers and covering colleagues can
act on requests assigned to them with their organization account. The request form lists active
colleagues who can cover and members with effective leave-approval permission. The Employee Inbox lists a separate task for each pending approval and coverage response.
For planned leave, entering the dates reveals eligible project managers and the matching projects. Select a suggestion or use the full approver picker. [Time Reporting reconciles changes to closed months](../time-reporting/03-reported-work-implementation.md#closed-month-absence-reconciliation). Submitted leave
and reported sickness supply [hours in Time Reporting](../time-reporting/03-reported-work-implementation.md#absence-entries-in-open-months).

## Personal availability

Under **Leave → Calendar**, the employee sees pending leave, confirmed leave and reported sickness
against the organization working calendar. Cancelled and rejected requests disappear from the
calendar. An open-ended sickness report is shown through the current organization date, or on its
start date if it starts later, until a recorded end date replaces that display boundary.

An active member with **View coworker availability** can choose an active colleague with a linked
Personnel profile. The coworker view shows date ranges within the selected month, whether the
absence is pending or unavailable, and whether it covers part of the day. It omits the absence
category, hours, pay classification, descriptions and decision details. The permission does not
grant access to absence records or approval actions. Date-only periods stay on the same date for
all viewers.

## Absence requests and coverage

The initial scope is recording absence dates and hour quantities and coordinating requests, without finance, leave balances, entitlement allocation, accrual or carryover calculations. Include paid and unpaid time off, retaining the relevant absence category and paid/unpaid designation for reporting. Different organizations may grant annual allowances, accrue entitlement continuously or use other policies. Revisit balance management when a concrete implementation need justifies it; do not design a policy engine now.

Support full-day and hour-based sickness and leave where the organization allows them. Retain the date and explicit hour quantity for an hour-based absence. A two-hour dentist visit can use the organization's applicable absence category without a dedicated appointment process or special rules. The ordinary planned-leave or sickness lifecycle still applies; specifying hours does not introduce another approval flow. These source quantities supply the corresponding [Time Reporting entries](../time-reporting/02-behavior.md#absence-derived-reporting).

The requester selects eligible approvers and one covering colleague; authorized coordinators can adjust those selections. Planned time off may require several named approvers, and every selected approver must approve. When the requester enters the dates, Leave finds
[designated project managers](../projects/03-catalogue-and-assignments-implementation.md)
from assignments that overlap those dates, including either boundary. A manager must be linked
to an active member with effective leave approval permission. Each eligible manager appears once
alongside the matching project names. The requester can select any combination of eligible
approvers using the suggestions and the full picker. Project responsibilities do not determine
who is a project manager or authorize approval.
The owning module validates current eligibility when accepting the selection or submission.
This follows the [shared people-selection convention](../platform/02-shared-conventions.md#contextual-people-selection).

The requester can add a description of up to 1,000 characters to planned leave. The description
appears in absence details for the requester, authorized Personnel coordinators, named approvers
and the covering colleague under the same access rules as the request.

Each approver receives an individual inbox action, preserving the single-assignee rule. Approvers and the covering colleague can respond in parallel, without a required response order. Exact eligibility rules and the effect of changes after responses have been received require focused design.

Responsibility coverage is distinct from approval. The founder's current process selects one person to cover responsibilities during the absence. Retain one covering colleague initially; separate coverage per project or responsibility is a possible later refinement, not an initial requirement. The covering colleague must explicitly accept and receives a separate inbox action. Planned leave requires both all selected approvals and accepted coverage. Final terminology remains open. This designation should not silently grant technical access or approval authority.

An approver's rejection ends the current submission and requires a reason. An approval can include
an optional note. Both accept up to 1,000 characters, and authorized participants can see the
decision and its note in the Leave record. Proceeding after a rejection requires revision or
resubmission. A covering colleague declining leaves coverage unresolved, allowing another covering colleague to be selected. Preserve response history in both cases. Stop actions and reminders that are no longer relevant under the [personal-work rules](../platform/02-personal-work.md#notifications-and-reminders).

## Changes and cancellation

The requester can directly cancel future pending or confirmed leave. HR can mark exceptions that require an authorized coordinator to confirm cancellation. Notify affected approvers and the covering colleague, retain the history and remove cancelled leave from planned availability. Exact exception-marking and confirmation permissions require focused design. There is no automatic accounting-status check or accounting prerequisite for cancellation.

Rescheduling confirmed leave is outside the initial scope, including the founder's previous practice of keeping an externally processed vacation schedule while shifting the actual non-working days. Initial availability follows the scheduled absence records; maintaining parallel operational/accounting date sets or separate actual-attendance tracking is not selected. Payroll/accounting processing and jurisdiction-specific leave calculations remain outside scope. Cancellation in Umbrine does not itself reverse external records. Cancellation or correction of leave already underway requires later focused design.

## Planned leave notifications

The Employee Portal and managed email notify each named eligible approver and the assigned
covering colleague when their response is pending. The requester receives confirmation after
all approvals and accepted coverage, and receives a rejection notice when an approver rejects
the request. Declined coverage prompts the requester to replace the colleague. Replacement
clears that prompt and creates a fresh coverage notice without changing the approval notices.
Cancelling pending or confirmed leave clears earlier notices and alerts the current eligible
approvers and covering colleague. If one person holds both roles, send one cancellation notice.

Marking a notice read leaves its action in the Inbox. Recheck permissions when opening the
linked Leave record. Leave descriptions, approval notes and rejection reasons stay in that record.

## Sickness and time reporting

Record sickness immediately as a reported absence and notify the responsible people. It does not require planned-leave approval or a covering colleague's acceptance. Any acknowledgment records receipt rather than determining whether the reported absence exists. Exact recipients and acknowledgment behavior require focused design. Availability information can be shared without exposing detailed reasons to everyone. Medical evidence collection and detailed sickness policy are not selected.

Sickness can be reported without a known end date. The reporter or an authorized coordinator can later add the end date or correct the report, preserving history. These updates maintain the reported absence rather than introduce retrospective leave approval.

In v1 each organization manages paid and unpaid sickness manually. A manager can coordinate the
classification with the person or their authorized Personnel coordinator. Automatic paid-sickness
allowances are future scope, including monthly or calendar-year limits and periods measured from
employment or a policy change.

Absence records and time reporting have different purposes. Personnel remains the authoritative source of absence records. [Time Reporting automatically generates corresponding entries](../time-reporting/02-behavior.md#absence-derived-reporting) from submitted leave and reported sickness, preserving absence category and paid/unpaid status.
Leave reporting stays pending until Personnel confirms it. Its owning discussion retains the reporting mappings, lifecycle questions and founder's company examples. External synchronization and accounting mappings remain deferred. Recording an absence does not require payroll, finance or a completed Time Reporting workflow.

## External reference context

The following findings were recorded on 15 October 2026; they were not freshly verified during cleanup. They distinguish approval, responsibility coverage, absence and time reporting without selecting another product's policies.

- Personio uses **substitute** for a colleague covering a person's time off. Its documented substitution setting does not transfer permissions or approval workflows. [Personio: create time off policies](https://support.personio.de/hc/en-us/articles/34330701068701-Create-time-off-policies-new-experience)
- Odoo documents generating categorized timesheet entries from validated time off; categories without a validation requirement can also generate entries. This is an integration between time off and time reporting. [Odoo 19: time off entries](https://www.odoo.com/documentation/19.0/applications/services/timesheets/time_off.html)

Additional cancellation/processing references were checked on 16 October 2026. [SAP Employee Time](https://help.sap.com/docs/successfactors-employee-central/implementing-time-management-in-sap-successfactors/employee-time) supports pending cancellation approval and edit/cancellation restrictions when a time account is closed. [Odoo 18 payroll](https://www.odoo.com/documentation/18.0/applications/hr/payroll.html#time-off) documents deferred time-off processing after payslip validation. These show that operational changes can need separate processing; they do not establish the prevalence or legal validity of retaining different vacation dates in external records, or select those products' mechanisms for Umbrine.

## Business acceptance cases

These cases apply the agreed absence rules to observable outcomes for later human, agent or automated checks; they are not executed tests or exhaustive exception criteria. Riley requests leave in Employee Portal. Morgan and Jordan are eligible selected approvers, Alex is the covering colleague and Casey has the relevant Personnel coordination permissions. Assume valid future dates, organization-permitted categories/quantities and the memberships and scoped permissions required for each action. [Time Reporting cases](../time-reporting/02-v1-acceptance.md#absence-sources-and-reconciliation) cover the resulting reporting entries.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| ABS-01: request parallel responses | Riley submits future leave with Morgan and Jordan as approvers and Alex as the covering colleague. | Each receives an individually assigned action. Approvals and cover acceptance can proceed in any order; submitting alone does not confirm leave. | [Approvals and coverage](#absence-requests-and-coverage), [individual actions](../platform/02-personal-work.md#product-defined-actions) |
| ABS-02: satisfy both requirements | Morgan approves and Alex accepts while Jordan has not responded; Jordan later approves. | Leave remains pending until Jordan's approval, then becomes confirmed. Cover acceptance is distinct from approval and grants Alex no technical access or approval authority. | [Confirmation/coverage rules](#absence-requests-and-coverage) |
| ABS-03: reject a submission | An eligible selected approver rejects Riley's submitted leave. | The current submission ends as rejected. Proceeding requires revision/resubmission; preserve responses and stop obsolete actions/reminders. This case does not select how earlier responses are reused after changes. | [Rejection](#absence-requests-and-coverage), [reminder relevance](../platform/02-personal-work.md#notifications-and-reminders) |
| ABS-04: replace declined coverage | Before any approver has responded, Alex declines coverage. Riley selects another eligible covering colleague. | Coverage remains unresolved until the replacement accepts, and confirmation still requires all selected approvals. Preserve the decline and replacement history; do not infer a carry-forward policy for already received approvals. | [Coverage decline](#absence-requests-and-coverage) |
| ABS-05: cancel ordinary future leave | Riley has future pending or confirmed leave without an HR-marked cancellation exception and cancels it. | Retain history, notify affected approvers/cover and remove cancelled leave from planned availability. External records are not reversed automatically; recording cancellation has no accounting-status prerequisite. | [Future cancellation](#changes-and-cancellation) |
| ABS-06: respect a marked cancellation exception | HR has marked Riley's future leave as requiring coordinator confirmation of cancellation. Riley requests cancellation. | The requester cannot bypass that confirmation. An authorized coordinator confirms through the permitted flow; exact exception-marking and confirmation permissions remain focused design. | [Cancellation exceptions](#changes-and-cancellation) |
| ABS-07: record sickness immediately | Riley reports sickness without a known end date or confirmed covering colleague. | Record the absence immediately and notify the responsible people. Planned-leave approval and cover acceptance are not prerequisites. Any acknowledgment records receipt rather than authorizing the existence of the absence. | [Sickness](#sickness-and-time-reporting) |
| ABS-08: use an hour quantity | The organization permits the selected category for Riley's two-hour dentist visit. Riley records it through the applicable leave or sickness flow. | Preserve the date, two-hour quantity, category and paid/unpaid designation. The category's ordinary lifecycle applies, without a separate appointment workflow or entitlement/pay calculation. | [Hour-based absence](#absence-requests-and-coverage) |
| ABS-09: end ongoing sickness | Reporting cutoffs pass while Riley's sickness remains open-ended. Riley or an authorized Personnel coordinator later supplies its end date. | Keep one Personnel sickness record across cutoffs and retain the end-date update/history. Reporting cutoffs do not end or restart the absence or introduce retrospective leave approval. Reporting reconciliation follows its own open/closed-month rules. | [Sickness updates](#sickness-and-time-reporting), [derived reporting](../time-reporting/02-behavior.md#absence-derived-reporting) |
| ABS-10: present permitted availability | An authorized colleague can view Riley's absence dates but lacks access to its sensitive reason. Viewers use different system time zones. | Show the same date-only leave dates and distinguish pending requests from approved absence without exposing the restricted reason. Availability derives from the Personnel record and organization calendar. | [Source/availability privacy](#sickness-and-time-reporting), [date/calendar conventions](../platform/02-shared-conventions.md#dates-business-time-and-calendars) |

Post-response changes, underway-leave corrections, detailed eligibility and cancellation controls remain focused design below. These cases select no rescheduling, balance, payroll or medical-evidence capability.

## Open questions

Exact approver/covering-colleague eligibility, coordinator and cancellation-exception permissions, changes after responses to a pending request, final terminology for the covering colleague, sickness notification recipients/acknowledgment, and module contracts require focused design. Personnel ownership, Employee Portal submission/tracking/availability, requester selection, authorized coordinator adjustments, parallel responses, rejection/coverage-decline outcomes and future cancellation with HR-marked exceptions are agreed. Leave requires all selected approvals and accepted coverage; sickness supports immediate open-ended reporting and later corrections without that approval/coverage flow. Rescheduling confirmed leave, parallel operational/accounting date sets, separate actual-attendance tracking, separate coverage by project/responsibility, leave balances, accrual/carryover calculations and medical evidence remain outside initial scope. Automatic generation of reporting entries from Personnel absence is now agreed under the owning [Time Reporting rules](../time-reporting/02-behavior.md#absence-derived-reporting); the earlier blanket deferral of automatic time-reporting synchronization no longer applies to this internal generation. Corrections or cancellation of planned leave once it has begun remain later design.
