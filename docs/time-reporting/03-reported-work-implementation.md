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

The current flow covers the manual part of TIM-01 to TIM-03 and the return and correction behavior
in TIM-10. It can confirm unchanged provisional work, one step of TIM-12. AI authoring, deadlines,
calendar-based capacity, absence source generation, overtime decisions, closing persisted months,
and later-period adjustments remain separate increments. [Time Reporting acceptance cases](02-v1-acceptance.md)
describe the complete monthly cycle.
