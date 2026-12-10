# Projects catalogue and dated assignments

The Projects portal is available in the Apps menu. Its navigation separates Projects, Teams and Customer accounts. An internal project needs only a name. A customer project also links to one customer
account. Open an account to see its name in General and its linked projects in Projects. The
project's General tab links back to its customer account.

Both General tabs show their own department owner and transfer history. Customer accounts show
customer-relationship ownership. Customer and internal projects show delivery ownership. New
records begin with **Organization** as owner. A catalogue manager can transfer either record to
an active department or back to Organization. Transfers use a version check and preserve actor,
time, and both names in audit history. The change and its history commit together.

Ownership changes and department retirement use the same organization-scoped transaction lock.
Organization refuses to archive a department while any account or project still references it as
owner. Catalogue readers see up to five accounts and five projects in the archive error. Structure
managers without catalogue access see the reason for the block without the record names.

Projects, customer accounts, dated assignments and reporting articles use the shared sortable
collections. Search by name, use the sort picker on mobile, and page through results. Primary
creation commands sit beside search.

A catalogue manager can rename the project and designate or clear its optional **Project manager**
from General. The manager needs an applied Personnel profile linked to an active member.
[Employee Leave](../personnel/02-absence.md) uses this designation to suggest eligible approvers
to people whose project assignment overlaps the leave dates. The designation is separate from
the time-report reviewer and grants no access or approval permissions.

The Time reporting tab contains
reviewer designation and the project's reporting articles. A catalogue manager can choose a
primary reviewer and an optional substitute. Both need distinct applied Personnel profiles linked
to active organization members. Changes apply to existing and future submissions. Catalogue
managers can also add or rename the project's articles.
Article renames preserve record identities and reject edits based on stale names.

Reviewer, substitute and overtime-approver designations store the Access admission identifier
(`AdmissionId`) of the designated person's linked membership in
`TimeReportReviewerAdmissionId`, `TimeReportSubstituteReviewerAdmissionId` and
`OvertimeApproverAdmissionId`. The Projects directory grants review and approval scope only while
the person's current linked membership reports the same identifier. Readmission or a relink to a
different account changes it and withdraws that scope. The project settings then expose the
observed identifier (`PrimaryAdmissionToApprove`, `SubstituteAdmissionToApprove`,
`AdmissionToApprove`). The catalogue manager reapproves by echoing it in the matching confirm
field. A same-account relink keeps the identifier and the designation.

An assignment manager can select an applied Personnel profile, enter a project responsibility and
start date, and optionally set an end date. The responsibility is a text label for work on that project.
A [Growth job profile](../growth/01-domain.md#language) describes career expectations. Business grants
control access. The Assignments tab retains ended records and permits overlapping responsibilities.

Designated primary and substitute reviewers use the organization-scoped **Reviews** workspace in
Projects. Reviewers can access that workspace independently of the project catalogue and assignment
management permissions. [Time Reporting](../time-reporting/03-reported-work-implementation.md)
owns entry submission, review decisions, and history.

## Teams and project participation {#teams}

Open **Projects → Teams** to create a reusable team. Its **Members** tab holds applied Personnel
profiles, including profiles without an application account. Its **Linked projects** tab lists each
project in which the team participates. To link or unlink a team, open the project’s **Teams** tab.

The project assignment-management grant authorizes team creation, renaming, roster changes and
project links. Catalogue managers can view teams. Linking a team, changing its roster or unlinking
it leaves dated individual assignments intact. An employee needs a dated individual assignment to
see a project when reporting time. Projects records team changes in its audit history.

## Permissions and source contracts

`projects.catalogue.manage` authorizes account and project creation, name and article editing,
manager and reviewer designation, and department ownership transfers. `projects.assignments.manage` authorizes team management, reading
participation history, choosing applied Personnel profiles, creating assignments, and recording an inclusive end date.
Either grant allows reading the catalogue. The Personnel pickers use profile addresses to
distinguish people with the same display name. An applied profile can precede an application
account.

The Projects module owns its schema, migrations, and attributable write history. Personnel owns
the person and account link. The Projects contract resolves attribution from a person's inclusive
assignment dates and returns the articles configured for each eligible project. Several assignments
on one project produce one eligible project. The tenant-scoped Time Reporting directory supplies
the same attribution and the current reviewer configuration. Time Reporting authorizes submission
and review and retains ownership of the work records.

## Bulk assignment, occasional work, and project endings

The **Assignments** tab can apply shared responsibility and dates to selected members of a linked
team. Projects validates the current roster and creates ordinary assignments and their audit
entries in one transaction. The workspace in **Projects → Assignment requests** routes employee
requests to assignment managers. Approval creates a one-day assignment. Employees send,
track, or withdraw their own requests from **Employee → Time reporting → Assignment requests**.

`RequestAsync` checks for an existing pending request for the same person and work date and
returns `422 projects.assignment-request.already-pending`. The partial unique index
`ux_assignment_requests_pending_person_date` on `(OrganizationId, PersonId, WorkDate)` where
`Status` is pending backs up the serialized application check; its unique violation maps to the
same error. Withdrawn, declined and assigned requests leave the index, so the date can be requested
again. Before v1 the migration adds no data fix: a development database that already holds
duplicate pending requests for one person and date must be reset.

### Pending request limits

`RequestAsync` also bounds what one person can queue, because every pending request creates a
notice and an email for each assignment manager. It runs under the organization participation lock
so the limits hold under concurrent requests. After the description and date checks it refuses:

- a work date before the requester's account-link month, after today plus `MaxDaysAhead`, or
  inside a month already closed for that person, with `422 projects.assignment-request.date-out-of-range`.
  Both bounds use the organization's working-calendar time zone. The lower bound is the first day
  of the month of the latest account link from Personnel history (the current month if no link was
  recorded). After both bounds pass, Projects calls Time Reporting's `IOpenReportingMonths` contract
  once to check for a closure for that person and that work month. The read uses Time Reporting's
  own context; the Projects lock does not serialize Time Reporting closures with request creation;
- an 11th pending request (`MaxPendingPerPerson`) with `422 projects.assignment-request.too-many-pending`.
  Withdrawn, declined and assigned requests no longer count.

`AssignmentRequestLimits` holds the approved defaults. A host binds other positive values from the
`Projects:AssignmentRequestLimits` section next to the module registration and startup validation
rejects zero or negative values. There is no per-organization override and no E2E override (the
E2E journeys create one request).

| Setting | Default | Meaning |
| --- | --- | --- |
| `Projects:AssignmentRequestLimits:MaxDaysAhead` | 90 | Latest requestable work date, in days after today |
| `Projects:AssignmentRequestLimits:MaxPendingPerPerson` | 10 | Pending requests one person can hold |

The pending queue read stays unpaged; the cap bounds it to ten rows per requester.

`GET …/projects/assignment-requests` returns pending requests only, which keeps the
notification deep link (`?request=`) working. `GET …/projects/assignment-requests/history`
accepts `pageIndex`/`pageSize` and returns a `PagedResult` of decided requests ordered by request
time and identity, newest first; invalid paging returns `422 collection.page.invalid`. Both reads
require the assignment management grant. The history tab uses the shared server-collection
pattern and does not search or sort in the browser; an `(OrganizationId, Status, RequestedAt)`
index supports the page query.

The employee reads follow the same split. Withdrawal frees a pending slot, so repeated
create/withdraw cycles grow a person's decided history without limit; no employee read returns it
unpaged. `GET …/employee/project-assignment-requests/pending` returns the caller's pending requests
(bounded by `MaxPendingPerPerson`). `GET …/employee/project-assignment-requests/history` takes the
same `pageIndex`/`pageSize` parameters and returns a `PagedResult` of the caller's decided requests
in the same order. It validates the page before resolving the requester, so invalid paging returns
`422 collection.page.invalid` even for a caller without a linked Personnel record, who otherwise
receives empty results. The `(OrganizationId, PersonId, RequestedAt)` index supports the
per-person page. The Employee view lists pending requests with their withdraw action above the
server-paged history table; both queries share one cache key prefix, so a request or withdrawal
refreshes both.

Complete or cancel a project from **General**, review the affected assignment endings, then
confirm. Completion and cancellation retain distinct states, and cancellation records its reason.
Closing a customer account is separate and requires all its projects to have ended. Request creation
and approval share the organization participation lock with assignment writes and project/account
endings. Existing project, assignment, and reporting history stays readable.
See the [Projects acceptance cases](02-behavior.md#business-acceptance-cases).

### Expert invitation budget {#expert-invitation-budget}

Each pending expert invitation becomes its own `expert.invited` workflow notice and email, and
cancelling a request and sending again creates new invitations. A per-organization daily budget
therefore bounds how many invitations an organization can create, rather than how many are
outstanding. `ExpertInvitation.SentAt` records when each invitation was created from the injected
clock, and an `(OrganizationId, SentAt)` index supports the count. `SendAsync` and selecting an
interested employee (`SelectAsync`) count the invitations created in the current UTC calendar day,
the same day convention as the Access daily write limits. They take the organization participation
lock first, so concurrent sends cannot exceed the budget. Cancelled, answered and expired
invitations still count. A send whose selected people would exceed the budget is refused whole with
`429 projects.experts.daily-limit`, and no invitation is created.

`ExpertRequestLimits` holds the documented default. A host binds another positive value from the
`Projects:ExpertRequestLimits` section next to the module registration, and startup validation
rejects zero or negative values. There is no per-organization override and no E2E override (each
browser journey creates a handful of invitations in its own organization).

| Setting | Default | Meaning |
| --- | --- | --- |
| `Projects:ExpertRequestLimits:InvitationsPerOrganizationPerDay` | 100 | Expert invitations one organization can create per UTC day |

This producer cap does not schedule delivery. Fair sharing of the workflow email worker between
organizations remains the delivery worker's concern.

## Baseline CSV imports

Projects owns source-key mappings, permission checks and audit history for [the three CSV
templates](../platform/02-data-and-content.md#projects-templates). It resolves recorded
Personnel profiles by source key through the Personnel contract. One confirmed file is
committed under the project-participation lock so imports and lifecycle writes enforce the
same active-project and open-account rules. Existing project and assignment identities stay
stable on supported corrections.
