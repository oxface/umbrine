# Staffing and allocation

**Status: future scope; foundational business pass complete, with focused design outstanding.** Staffing/allocation remains outside the [agreed first-release baseline](../release-scope.md). This document records the agreed future business direction separately from the current project-participation rules.

## Project needs and named allocations

Staffing covers both project needs recorded before anyone is selected and planned allocations for named people. Keep unmet project needs visible as people are allocated to cover them.

For example, Project X needs a senior developer for January–March. A manager records that need before selecting anyone, then later allocates people to cover it. Planning should show both the project demand and the people's commitments.

Support [fractional participation across several projects](02-behavior.md#team-and-individual-participation), with responsibilities specific to each assignment.

### Describing a staffing need

Each need describes the project responsibility, dates and required hours, with optional project-specific skill or experience expectations. Tailor these expectations to the actual work.

For example: "Backend .NET development, 20 hours a week, November–January; strong SQL experience; cloud experience unnecessary."

### Single-person and shared needs

A staffing need specifies whether it requires one person or permits work to be shared across several people. Matching total hours alone does not establish that a single-person need is covered.

For example, a need for one lead contributing 40 hours a week is not automatically covered by two people contributing 20 hours each. For work explicitly allowed to be shared, those contributions may cover the required hours, subject to its other expectations and the relevant periods.

### Reducing or withdrawing a need

When a staffing need shrinks or is withdrawn, update the active demand but preserve affected confirmed allocations until an authorized planner explicitly changes them. Flag those commitments for replanning and retain the earlier need and allocation states under the [shared business-audit rules](../platform/02-shared-conventions.md#business-audit).

For example, a need drops from 40 to 20 hours a week. Alex's confirmed 40-hour allocation stays recorded, with the excess visible for an authorized planning decision. Withdrawing demand does not silently release committed hours or end ordinary project participation.

## Planning units

Compare project staffing needs and named allocations in hours for the same planning period. An allocation percentage expresses a share of that person's baseline staffing capacity before absence reductions or other project commitments; it does not use the remaining unallocated balance as its denominator.

Personnel owns the person's [baseline working hours and dated changes](../personnel/02-people-and-relationships.md#baseline-working-hours). Staffing uses the baseline applicable to the dates being planned.

For example, a person with 40 hours of capacity for a week contributes 20 hours at 50% allocation. Someone with 20 hours of capacity contributes 10 hours at 50%. These are illustrative capacities, not a fixed organization-wide full-time week.

## Tentative and confirmed allocations

Planners can share tentative named allocations for prospective work within the permitted planning scope. Distinguish these proposals clearly from confirmed staffing commitments. Tentative allocations do not count as confirmed project coverage.

For example, Alex is proposed for 16 hours a week on prospective November work. Other authorized planners can see the tentative allocation, while the project's staffing remains unconfirmed.

Tentative planning is a business distinction separate from [saving an incomplete draft](../platform/02-shared-conventions.md#drafts-and-validation). Shared visibility remains subject to planning permissions.

### Tentative capacity forecasts

Tentative allocations show potential capacity conflicts while only confirmed allocations count as committed hours. Tentative proposals do not reserve capacity or block other authorized confirmations.

For example, against 40 available hours, 24 confirmed hours plus a proposed 20 show 24 committed hours and a potential four-hour conflict if that proposal is confirmed. The proposed excess is not an existing confirmed conflict.

Confirmation follows the [staffing-authority rules](#staffing-authority) and the [acknowledgment/reason requirement](#confirming-a-capacity-conflict) if the resulting commitments exceed available capacity.

## Staffing authority

Organizations explicitly grant selected managers or coordinators staffing authority to confirm and change allocations within their permitted people/project scope. An authorized person can confirm their own proposal; a mandatory second approver is not required.

Replanning across projects must respect authority over every affected commitment. Authority for Project A does not itself permit reducing Project B's allocation. A job title, HR responsibility, project ownership or permission to manage ordinary project assignments does not by itself confer staffing authority.

## Employee visibility and change requests

Employees can see their own confirmed staffing commitments and flag concerns or request changes. Their personal summary includes the work/responsibility, dates and hours, even when ordinary project participation has not yet been established.

People holding the relevant staffing authority decide changes within their scope. Raising a concern or request does not itself change the commitment.

The personal summary does not add unassigned projects to the employee's [ordinary project list](02-behavior.md#responsibilities-and-permissions) or grant project-detail access. This readership does not itself expose tentative proposals, other people's plans or confidential planning notes. Additional access follows the relevant permissions.

## Linking staffing and project participation

When confirming an allocation, someone with both staffing authority and the relevant project-assignment authority can explicitly reuse a suitable existing dated assignment or create the corresponding assignment in the same flow. For example, confirming Alex's 20 hours a week for Project A can also establish his dated developer participation without entering the same context again.

A staffing commitment can also be recorded independently of a project assignment. Staffing authority alone does not grant assignment authority; confirmation does not silently establish participation or access. Tentative allocations do not establish project participation.

The [ordinary assignment rules](02-behavior.md#team-and-individual-participation) remain authoritative. Existing assignments, including those for [occasional work](02-behavior.md#assignment-requests-for-occasional-work), retain their own lifecycle. Detailed assignment matching and the effects of later allocation changes or withdrawal outside the [project-ending flow](#project-completion-and-cancellation) remain open.

## Absence and capacity conflicts

Confirmed leave and reported sickness reduce available staffing hours. Preserve existing planned project hours and expose any resulting shortfall for explicit replanning. Do not silently shrink commitments by recalculating their hours from percentages against the reduced availability. Allocation changes require an explicit planning decision.

Apply the same explicit-replanning rule when dated baseline working hours change: update the capacity comparison for the affected dates while preserving existing planned allocation hours. Show any resulting conflict for an authorized planning decision.

For example, a person has 40 hours of baseline capacity, with 20 hours planned for Project A and 20 for Project B. An eight-hour absence leaves 32 available hours against 40 committed, showing an eight-hour capacity conflict. The plan does not automatically choose which project's hours to reduce.

Availability and access to sensitive absence reasons follow the [shared calendar and source-visibility rules](../platform/02-shared-conventions.md#dates-business-time-and-calendars). Seeing a planning conflict does not itself grant access to private sickness information.

### Confirming a capacity conflict

A person with the relevant staffing authority can confirm an allocation that exceeds available capacity after explicitly acknowledging the conflict and recording a reason. Keep the resulting shortfall and affected project coverage risk visible. Confirmation records the commitment, not a guarantee that all planned hours can be delivered.

For example, confirming 44 planned hours against 40 available retains a visible four-hour capacity conflict. [Overtime authorization](../time-reporting/02-behavior.md#weekly-expectation-and-overtime) follows its separate approval process; staffing confirmation does not authorize those extra hours. Preserve the confirming actor, acknowledgment and reason under the [shared business-audit rules](../platform/02-shared-conventions.md#business-audit).

## Project completion and cancellation

When this future staffing capability is used, completing or cancelling a project requires authorized people to resolve its remaining staffing needs and allocations at the chosen end date before closure. End ongoing needs and allocations at that date and withdraw future-only plans. Preserve earlier plan history and records that already ended.

The people resolving commitments need the relevant staffing authority. Project-ending authority does not itself grant that authority; someone who cannot resolve the commitments needs an authorized planner to do so before closure. This does not require a second person when one person holds the relevant authorities.

[Project completion and cancellation](02-behavior.md#project-completion) remain distinct outcomes, with ordinary assignment endings following their existing explicit-confirmation rules. Preserve actual work and [Time Reporting records](../time-reporting/02-behavior.md) under their owning rules.

## Existing ownership and context

[Projects](02-behavior.md#team-and-individual-participation) owns project participation and responsibilities. [Personnel](../personnel/02-people-and-relationships.md) owns people and their company relationships; its [absence records](../personnel/02-absence.md) and the [organization calendar](../platform/02-shared-conventions.md#dates-business-time-and-calendars) provide availability context.

[Time Reporting targets](../time-reporting/02-behavior.md#weekly-expectation-and-overtime) describe reporting expectations independently of project allocation. Reported hours and planning commitments are distinct. Allocation and elapsed participation do not establish demonstrated skill or experience; [Growth](../growth/02-development.md#practical-experience) owns that assessment.

## Expert discovery with capacity

When staffing capacity becomes available, [expert discovery](02-behavior.md#subject-matter-expert-engagement)
should compare the request's expected effort with each required slot or planning period. Show full
coverage, partial coverage, shortfalls and unknown capacity separately. Rank fully covered people
higher among comparable expertise matches, with a full-coverage filter when continuity is required.
Total free hours across a date range do not establish coverage of every required week.

Where commitments conflict, an authorized planner explicitly chooses whom to approach, changes
dates or replans. Initiative priority can guide the choice; existing commitments remain until an
authorized planner changes them. These capacity-ranking controls are future scope. Current expert
requests retain their permitted assignment and unavailability context.

## Business completion walkthrough

This working checklist applies the agreed future staffing rules. It establishes the core business path while leaving the focused questions below open.

| Part of the journey | Observable business result | Owning rules |
| --- | --- | --- |
| Prepare capacity and demand | Personnel retains dated baseline hours. A project need records the work, dates, hours, optional expectations and whether coverage can be shared. | [Capacity baseline](#planning-units), [Needs](#describing-a-staffing-need), [Sharing](#single-person-and-shared-needs) |
| Propose and forecast | Authorized planners share tentative named allocations and see conditional capacity conflicts without reserving hours or claiming confirmed coverage. | [Tentative forecasts](#tentative-capacity-forecasts) |
| Confirm staffing and coordinate participation | Scoped staffing holders confirm commitments, recording acknowledgment and a reason for capacity conflicts. Someone with both authorities can explicitly reuse/create participation in the same flow; staffing can also be recorded independently. | [Authority](#staffing-authority), [Capacity conflicts](#confirming-a-capacity-conflict), [Assignments](#linking-staffing-and-project-participation) |
| Involve the employee | The employee reads their own confirmed summary and can raise concerns or request changes. Authorized planners decide actual allocation changes. | [Employee visibility](#employee-visibility-and-change-requests) |
| Replan changed capacity or demand | Absence or dated baseline changes expose conflicts without silently resizing commitments. Reduced/withdrawn needs flag affected commitments for explicit replanning. | [Capacity changes](#absence-and-capacity-conflicts), [Need changes](#reducing-or-withdrawing-a-need) |
| End the project | Relevant authorities explicitly resolve remaining staffing and ordinary participation before completion/cancellation, preserving plan history and actual reported work. | [Project endings](#project-completion-and-cancellation) |

## Open questions

- Capacity and calendars: [Personnel](../personnel/02-people-and-relationships.md#baseline-working-hours) owns baseline-hours maintenance details. Planning periods, detailed absence conversion and the forecasting horizon for open-ended sickness remain open.
- Needs and coverage: authoring/change authority, coverage defaults, detailed fulfillment checks, substitution/handover and continuity across a need's dates remain open, along with expectation catalogues, matching and suitability rules. Need-change follow-up routing remains focused design.
- Allocations and participation: exact staffing grants/scoping, assignment matching, allocation revision/withdrawal and effects on linked participation outside the agreed project-ending flow remain focused design. Detailed end-date validation and coordination also remain open.
- Forecasts and visibility: presenting several alternative tentative proposals, detailed conflict presentation/reconciliation, planning visibility and employee change-request routing/outcomes require focused discussion. Tentative proposals do not reserve capacity or block confirmations.

Hiring openings remain a separate concept; no automatic Hiring process has been selected.
