# Reported work and project review implementation

The Employee Portal supports manual reporting for linked Personnel profiles. The reporter selects a
work date, assigned project and one of that project's reporting articles, then records a duration and
optionally identifies expected work as provisional. A month view shows saved drafts, submitted
entries, approvals, returns and unchanged-work confirmations. Reporters can edit or discard drafts,
submit selected entries, revise and resubmit returned work, and confirm selected unchanged
provisional entries after the work date arrives.

Projects owns assignment eligibility and the primary and optional substitute reviewer designations.
A project catalogue manager selects distinct applied Personnel profiles linked to active organization
members. Either designated person can approve submitted work, or return submitted or approved work
with a reason, in the Projects portal's organization-scoped Reviews workspace. Catalogue and
assignment management permissions are independent of review access. A single decision advances the
entry version. The current designation controls access to submitted and approved entries, including
entries submitted before a configuration change. Returned entries leave the reviewer queue while the reporter corrects them.
Resubmission restores the review item and retains earlier approvals and return reasons within the
reviewer's project scope. Reviewers see submitted decisions and content. The reporter can also see
draft revisions.

Employee's My time and Projects' Reviews show total hours and subtotals by status in the table
footer, or after the list on smaller screens. The summary and entries reflect the selected
project, reporting article, and work dates. The default range is the selected reporting month.
Users can choose a Monday–Sunday week containing a selected date or an inclusive custom range
covering up to three calendar months. The own-time view links entries outside the selected
reporting month to their month for editing, submission, and provisional confirmation.

## Application and persistence

- The customer BFF exposes Time Reporting within the admitted organization. Reporter operations
  resolve the actor's linked Personnel profile. Review operations check the current Projects
  designation. Ordinary organization or catalogue access does not confer review access.
- Projects supplies eligible projects and articles for the actual work date. Time Reporting checks
  attribution when a draft is saved or revised and again when it is submitted. Submission requires
  an active linked primary or substitute reviewer. A reviewer never approves their own entries:
  the approval batch refuses them, so the designated substitute decides the primary reviewer's
  time. Work dates remain date-only, and the working calendar's time zone
  determines today's business date. Future submissions require explicit provisional status.
- My time reads active, account-linked reviewer names from current Projects designations for the
  reporter's dated project assignments. It shows them for unfinished ordinary work and in eligible
  project options. The projection grants no project-management or review access. Submitted
  entries reported by the project's only available reviewer carry an awaiting-reviewer-designation
  flag, because a reviewer cannot approve their own time.
- The module owns the `time_reporting` schema. It stores current entry state and ordered,
  attributable history in relational tables. Project and article identities and displayed names are
  captured on each written revision. Tenant filters and a tenant-scoped history foreign key apply
  to both tables. The runtime can append history and can discard an unused draft with its history.
  A returned entry keeps its history and still requires review.
- A work note is optional on ordinary drafts. Saving the draft records the note privately. First
  submission copies it into the attributable submitted revision for that project. Subsequent
  submissions keep the original note in that project's history.
- The employee can save a clarification on returned ordinary work without changing its values or
  invalidating an existing provisional confirmation. A separate history event records each saved
  note with the reporter and selected project. Explicit resubmission copies the latest note saved
  for that project since the return to the submitted revision. Reviewer history excludes private
  draft events and remains filtered to entries attributed to the reviewer's projects. The review
  queue applies that filter in the database, so it never loads private draft or clarification
  saves or other projects' snapshots, however many revisions the reporter saved.
- Entry versions protect writes, and a selected batch saves its entry changes and history together.
  Confirmation retains the original estimate and current approval, and records the actual
  confirmation separately.
- Projects → Reviews lists all currently designated projects in a single queue, with project,
  article, date and review-status filters. Approval uses the selected entry versions and commits
  every approval and its history in one transaction. When a refreshed queue changes or no longer
  includes a selected entry, only the affected entries are deselected. The reviewer must select
  them again once available to approve them. A stale or out-of-scope entry still refuses the batch,
  as does the reviewer's own entry.
- This increment stores complete, attributable manual entries. A duration is positive, at most
  24 hours per entry, and can have up to two decimal places. Month addresses use the first calendar
  date of the reporting month.

## Reporting coverage

Employee Time Reporting shows expected hours, submitted work, accepted absence, pending leave,
and hours remaining across all projects. The selected month or the week selected in the time
filters determines the coverage period. Project, article and custom-date filters apply to the
entry list. A week runs Monday through Sunday, including when it spans two reporting months.

Coordinators with **View reporting coverage** can use the Organization coverage tab to see these
totals for a paged roster of active linked Personnel profiles. The view shows aggregate hours and
flags missing absence mappings. The employee's own view requires a linked profile.

Both views use the same calculation. Current weekly targets and the organization's working
calendar determine expected hours. Holidays and observed days reduce the expectation.
Submitted or approved work and accepted mapped absence cover expected hours. Work submitted as an
estimate counts toward submitted coverage. Its provisional subtotal remains visible until the person
confirms the work. Coverage excludes drafts, returned work, pending leave and rejected leave.
Pending leave appears separately, and the remaining balance bottoms out at zero. The calculation uses all days in the selected
week or month. Effective-dated target changes, employment proration, overtime and
month-closure rules are separate increments.

**Projects → Reviews → Project overview** and **Organization → Reporting coverage → Project
overview** group projects by customer account for the selected week or month. Account summaries
cover all projects in the authorized reviewer scope, including projects on other pages or hidden
by the status filter. The organization view can narrow this scope by current primary or substitute
reviewer. Both views show approved hours, submitted hours awaiting approval, returned entry
counts, the oldest pending submission, and projects with no submissions. Current reviewer
availability comes from active, account-linked Personnel records. Drafts stay private.

Projects reviewers can open a project row directly in the existing review queue with that
project and period selected. Organization oversight remains read-only. The **People** tab
provides capacity and month closure, and **Approval oversight** retains the cross-period
backlog.

The Projects → Reviews coverage tab uses the same week/month boundaries and deadline schedule. Reviewers with organization coverage permission can open People coverage from the review list in the same week or month. People coverage shows organization-wide capacity. Projects coverage shows project review progress.
It combines overlapping assignments with submitted or approved entries in the selected project.
It reads only projects for which the caller is a primary or substitute reviewer. Totals include
all participants in the result, including when the participant list is paged.

In **Organization → Reporting coverage → Approval oversight**, **View reporting coverage** permits
a read-only exception list across the organization. It joins current project reviewer designations
to active linked Personnel profiles, and counts entries currently submitted across all months. Each
entry's latest submission supplies its waiting time. Projects with pending work and no eligible
reviewer for that work appear first; within each group the oldest pending work appears first.
Issue filters and pagination leave the organization totals visible. A project whose only available
reviewer reported pending entries
shows an awaiting-reviewer-designation flag and has its own filter and total. Project catalogue
managers receive a `time.review-designation` notice for it, until another reviewer is designated
or the entries are decided. The notice belongs to the current blocking episode. Its activity date
is the latest of the pending submission, the reviewer configuration, and any effective suspension
or unlink that made the other reviewer unavailable. Its key includes the configuration occurrence
and activity date so a new block with the same pending entries raises an unread notice. Readmission
and relinking the same account do not reapprove an old designation. Designations are bound to the
admission identifier of the account Projects confirmed, so a relink to a different account also
leaves the reviewer unavailable until a catalogue manager reapproves it. If the work stays blocked,
its notice keeps the original activity date, read marker and email receipt. A manager whose email
start falls between submission and the new block is still eligible for email.
A sole reviewer's own submissions never raise a `time.review` notice for that reviewer.

## AI-assisted drafting

In **Employee → Time reporting → My time**, **Draft time with AI** opens the current month's
private assistant. The Time Reporting module uses a native typed Microsoft Agent Framework
session and the standard inference allowance. The module stores the session and the visible
conversation under the organization, author and linked Personnel record. The PostgreSQL
`json` column preserves metadata order for native session restoration. The assistant sends only the
employee's instructions, the reporting dates and the project/article choices for their own
dated assignments. Changes to that context invalidate the saved proposal and clear it from view.

Generation and refinement save conversation state. **Apply proposal** rechecks attribution and
the open month, then saves only selected suggestions as ordinary drafts in a single transaction.
The employee can edit each draft and submit it through the usual project review. Future-dated
suggestions are provisional when applied before their work date. This implements TIM-02.

## Actual overtime

Project catalogue maintainers designate the overtime approver under **Projects → Project → Time
reporting**. The designation requires an active linked Personnel profile and has its own version
check and business history. It is independent of primary and substitute time-report reviewers.

In **Employee → Time reporting → Overtime**, an employee picks a week and requests some or all
available overtime from a submitted work entry. The weekly calculation spans all projects and
month boundaries. It accounts for holidays and accepted absence through today, including accepted
absence with no reporting destination. Actual work uses submitted or approved entries. A
provisional entry counts after confirmation. Requests reserve a portion of the actual entry and
the person's weekly excess. Pending, authorized and refused quantities all account for the same
identified overtime. Concurrent requests cannot reserve those hours twice. Retrying a request
with the same identity and contents returns its stored result.

The current project approver handles requests under **Projects → Reviews → Overtime approvals**.
An approver cannot decide their own request. While the requester is the current approver, or no
approver is eligible, the request awaits reassignment and a catalogue manager must designate
another approver. The manager's `time.overtime-approver-reassignment` notice follows the episode:
its activity date is the latest of the pending request, the committed configuration and any later
loss of the designated approver's availability. The key combines the configuration occurrence and
the activity date for a missing approver, or the occurrence and request identity for self-approval.
An effective scheduled cutoff starts the episode at the cutoff, not when it was scheduled.
Readmission and same-account relink keep the existing notice and receipts when the approver still
needs separate confirmation. A relink that restores the confirmed admission ends the block; a relink
to a different account does not, because the designation stays bound to the confirmed admission
until a catalogue manager reapproves it. A later loss can
raise a new notice. The date is still projected from current designations and the latest account's
link and suspension history, not from a stored timeline of designation availability.
The queue uses the month of the recorded work date. A decision records the actor, time and
optional note. Refusal requires a reason. Overtime stores the reported work context at the time
of request and leaves the original entry and ordinary project approval intact. This implements
TIM-06 through TIM-08 for actual overtime.

Submitting returned work applies the [resubmitted-work rule](02-behavior.md#overtime-after-resubmitted-work)
in the same transaction, under the person's reporting lock. `OvertimeRequest.ReconcileWithResubmittedWork`
compares each live request for an ordinary entry with the submitted details. A different project
sets `VoidedAt` and `VoidedByUserId` and keeps the stored status, decision and work context as
history. The same project replaces the stored work context with the submitted one and moves
`WeekStart` to the week of the new date. Either change increments the request version, so a
concurrent decision based on the earlier request fails with `409`, and deciding a voided request
also returns `409`. Weekly excess, the approval queue order, closure readiness and overtime notices
ignore voided requests. Advance approvals subtract applied hours from every live linked request,
whichever week its work now falls in. `CK_overtime_requests_voided_work` allows voiding only
ordinary reported-work requests.

In the same Employee tab, **Request planned overtime** takes a date, a project with an active
assignment on that date, and hours. The project approver sees planned requests in the same queue
as actual requests. An approved plan can be selected when attributing an actual overtime
request on the same project and date. Time Reporting locks the person's reporting scope while
recording the link and checks the unused authorized hours. Planned requests do not contribute to
worked hours or consume actual excess. This implements TIM-09.

A person can hold at most `MaxPendingAdvancePerPerson` undecided planned requests across all
projects; the next one fails with `422 time-reporting.overtime.too-many-pending`. The count and
the insert run in the same transaction under the person's reporting lock, so concurrent requests
cannot exceed the limit. Retrying a stored request with the same identity and contents still
returns it at the limit. Approval or refusal frees a slot. Actual and adjustment requests are not
counted, because the person's reported excess hours already bound them. `OvertimeRequestLimits`
holds the documented default; a host binds another positive value from the
`TimeReporting:OvertimeRequestLimits` section next to the module registration, and startup
validation rejects zero or negative values. There is no per-organization override.

| Setting | Default | Meaning |
| --- | --- | --- |
| `TimeReporting:OvertimeRequestLimits:MaxPendingAdvancePerPerson` | 10 | Undecided planned requests one person can hold |

## Reporting deadlines

Under **Organization → Time reporting**, members with **Manage time reporting settings** can set
the [weekly and month-end cutoffs](02-behavior.md#reporting-deadlines). The Time Reporting module
stores both rules in the versioned organization reporting settings.

Every accepted settings change appends the complete previous and resulting settings snapshots,
including targets, absence mappings and deadlines, to the module's tenant-filtered audit history.
The history records the actor and timestamp, retains separate changes made on the same day, and
commits in the same transaction as the settings version. Stale or failed writes retain neither
the attempted settings nor their audit entry. The customer runtime can read and append history;
it cannot update or delete retained entries. History disclosure remains subject to the settings
operation's permission.

The employee and coordinator coverage views show the cutoff for their selected period.
Incomplete coverage is **Due** before the deadline and **Overdue** once it arrives. Complete
coverage is **Completed late** when the currently qualifying hours did not cover expected hours by
the cutoff. Personnel history supplies the accepted absence dates and hours as of the cutoff.
These views show the cutoff from the deadline revision that governed the selected period, so a
later edit applies to the current and future periods and leaves prior cutoffs unchanged. Submitting after the deadline leaves earlier
approvals intact. The month stays open until a separate closure action. A deadline reminder
becomes actionable no earlier than the recorded time of the revision governing its period.

## Monthly closure

In **Organization → Reporting coverage → People**, select a month and review one person's
closure. **View reporting coverage** opens the workspace and **Close reporting months** grants the
explicit closure action across the organization. The action recomputes readiness before saving.
The coordinator resolves drafts and returns, obtains all required work approvals and overtime
decisions, and accounts for expected capacity. Mapped pending leave can count provisionally when
the coordinator checks that option, except for the coordinator's own month, which never counts
pending leave.

Time Reporting stores the coordinator and timestamp, closure totals, and the absence entries as
they stood at closure, including their Personnel source identity and revision. Employee Time
Reporting shows the closed month and hours of pending leave counted at closure. Ordinary entries
become read-only in Employee and Projects. Reporters can still confirm unchanged approved
provisional work after the work date. The coordinator can close one person's month while other
months and reporters remain open.

The closure and ordinary work writes share a person-specific transaction lock. Project review
batches acquire locks in a stable order. The same lock serializes overtime reservations across
month boundaries. The database grants the application read and insert access to closure records.

## Hours adjustments

From the employee's closed month, open an approved work entry and select **Add hours adjustment**.
Save the signed hours and reason to a later reporting month, then submit from that month's entry
list. Project reviewers see the adjustment under **Reviews → Time entries** for the destination
month, with the original work date and the correction reason. Submitted adjustments count toward
the monthly project review queue. Coverage and the current-period hours summary exclude them.

The original work entry and its closure stay intact. The adjustment has its own status, optimistic
version and history, with its work attribution copied from the original. Project approval applies
the signed delta. It also creates a pending overtime request for any additional excess in the
original workweek, using the existing calendar and reporting policy calculation. The request is
visible to the designated overtime approver under the destination month and retains the actual
work date, original workweek and reason. The later month's closure checks that decision.

This covers TIM-15 and TIM-16 for changes to an existing approved entry.

## Linked reallocations

Choose **Reallocate hours** on an original approved entry in a closed month. Select the destination
project and reporting article from the employee's work options on the original date. Saving creates
a linked draft reduction and increase in the selected later month. Selecting the outgoing entry
and submitting sends both to the affected project review queues.

The source and destination preserve the original date and carry equal and opposite hours. Each
project reviewer sees their own entries in **Reviews → Time entries**. The first project approval
on a cross-project move records a decision and leaves both parts pending. The last required
approval applies both in the same transaction. Moving hours within one project needs one decision.
A return sends both parts back with the reason. The employee can edit either linked entry to
revise the pair, and resubmission requires fresh decisions with earlier decisions retained in
history.

Closure of the later month requires the linked entries to be approved. The move leaves the
original week's total worked hours and the later month's capacity unchanged. This covers TIM-17
and TIM-18.

## Absence entries in open months

Members granted **Manage time reporting settings** can configure the weekly target and absence
mappings under **Organization → Time reporting**. The organization starts with a 40-hour weekly
target and can override it per applied Personnel profile. A zero target produces no full-day hours.
Paid leave, unpaid leave and sickness each map to an internal Projects record without a customer
account and one of that project's reporting articles. A sickness entry also retains whether it is
paid. The settings are organization-scoped and use versioned saves.

Submitting leave creates a durable Time Reporting entry covering the request's date range. Personnel
and Time Reporting write their records in one transaction. The report shows the entry's days as
pending until Personnel confirms leave, then marks the same days automatically accepted. Rejection
keeps the row visible and removes it from the hours totals. Cancellation removes it from the open
report while retaining the stored record. Only the Personnel flow can change the leave state.

The person's own report also calculates source-accepted entries from recorded sickness. Both leave
and sickness use the recorded hours for hour-based absences. For full days, it spreads
the weekly target across normal working days, excluding both holiday dates and configured
observed days. Ongoing sickness contributes eligible dates through today in the organization's time
zone. Once a cutoff passes, it also contributes eligible future dates through the end of that
week or month. These future entries count as accepted coverage and display as provisional. As the
dates pass or Personnel records an end date, the report recalculates the affected entries. An
eligible absence without a mapping prompts the employee to contact their reporting administrator.

The open report shows one row per absence and date with a stable identity. Opening a report is
read-only. The report uses current calendar and reporting settings to calculate and attribute each
day. It shows pending leave hours separately from accepted absence and keeps the dates and payment
classification visible on the row. Private descriptions and decision notes stay in the Leave
workspace. Projects review applies to manual work entries.

This covers the manual part of TIM-01 to TIM-03, coverage and deadlines in TIM-11,
manual provisional confirmation in TIM-12, and the open-report portions of source-accepted
absence and provisional sickness in TIM-19 and TIM-20. Monthly closure covers the explicit action
and write boundary in TIM-12 through TIM-14.

## Closed-month absence reconciliation

A Personnel sickness report or correction, or a planned leave decision or cancellation, records
the source revision and any proposals in the same transaction. Closed reports retain the source
dates, amounts, and classifications captured at closure. New closures also retain the original
daily capacity and reporting mappings, so later configuration changes do not revalue them.
Existing closures without the capacity snapshot use the current calendar and targets for
full-day source calculations.

Time Reporting compares the affected dates with the amounts included at closure or the latest
applied revision. A newer source revision supersedes any proposal still awaiting approval.
Confirmation of an already-counted provisional absence with the same dates, hours, and
classification is recorded as a match. Otherwise, the signed differences are proposed for
the current month or the next open month after the original month, whichever is later.

Under **Organization → Reporting coverage → Absence adjustments**, a coordinator can review the
original dates and the Personnel revision. **View reporting coverage** grants visibility.
**Approve absence reporting adjustments** grants the decision. Approval applies the signed
changes in the later month and retains the coordinator and decision time. Pending proposals
block closure of that later month. A coordinator can approve a proposal for their own reporting,
which satisfies the other required review for closing their own month. The approval cannot edit
or reject the proposal. If a newly used category needs a reporting article, configure
one in **Time reporting** before applying the proposal.

The employee can see pending and applied rows in the later month. The rows are read-only and
excluded from that month's capacity totals. Original-week overtime calculations use the frozen
absence hours until a proposal applies or a matching confirmation is recorded. Personnel notes
and decisions stay in Personnel. This covers TIM-21.
The [acceptance cases](02-v1-acceptance.md) describe the complete monthly cycle.
