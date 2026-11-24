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
  an active linked primary or substitute reviewer. Work dates remain date-only, and the working calendar's time zone
  determines today's business date. Future submissions require explicit provisional status.
- The module owns the `time_reporting` schema. It stores current entry state and ordered,
  attributable history in relational tables. Project and article identities and displayed names are
  captured on each written revision. Tenant filters and a tenant-scoped history foreign key apply
  to both tables. The runtime can append history and can discard an unused draft with its history.
  A returned entry keeps its history and still requires review.
- Entry versions protect writes, and a selected batch saves its entry changes and history together.
  Confirmation retains the original estimate and current approval, and records the actual
  confirmation separately.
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
week or month. Effective-dated target changes, employment proration, deadlines, overtime and
month-closure rules are separate increments.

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
zone. An eligible absence without a mapping prompts the employee to contact their reporting
administrator.

The open report shows one row per absence and date with a stable identity. Opening a report is
read-only. The report uses current calendar and reporting settings to calculate and attribute each
day. It shows pending leave hours separately from accepted absence and keeps the dates and payment
classification visible on the row. Private descriptions and decision notes stay in the Leave
workspace. Projects review applies to manual work entries.

This covers the manual part of TIM-01 to TIM-03, TIM-10, unchanged provisional confirmation in
TIM-12, and source-accepted quantities in TIM-19. Deadline-triggered provisional sickness,
persisted month closure and later-period adjustments remain separate increments, including
reporting history for reconciled source changes. The [acceptance cases](02-v1-acceptance.md)
describe the complete monthly cycle.
