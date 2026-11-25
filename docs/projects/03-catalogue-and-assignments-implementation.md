# Projects catalogue and dated assignments

The Projects portal is available in the Apps menu. Its navigation separates Projects and Customer
accounts. An internal project needs only a name. A customer project also links to one customer
account. Open an account to see its name in General and its linked projects in Projects. The
project's General tab links back to its customer account.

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

An assignment manager can select an applied Personnel profile, enter a project responsibility and
start date, and optionally set an end date. The responsibility is a text label for work on that project.
A [Growth job profile](../growth/01-domain.md#language) describes career expectations. Business grants
control access. The Assignments tab retains ended records and permits overlapping responsibilities.

Designated primary and substitute reviewers use the organization-scoped **Reviews** workspace in
Projects. Reviewers can access that workspace independently of the project catalogue and assignment
management permissions. [Time Reporting](../time-reporting/03-reported-work-implementation.md)
owns entry submission, review decisions, and history.

## Permissions and source contracts

`projects.catalogue.manage` authorizes account and project creation, name and article editing,
and manager and reviewer designation. `projects.assignments.manage` authorizes reading participation history,
choosing applied Personnel profiles, creating assignments, and recording an inclusive end date.
Either grant allows reading the catalogue. The Personnel pickers use profile addresses to
distinguish people with the same display name. An applied profile can precede an application
account.

The Projects module owns its schema, migrations, and attributable write history. Personnel owns
the person and account link. The Projects contract resolves attribution from a person's inclusive
assignment dates and returns the articles configured for each eligible project. Several assignments
on one project produce one eligible project. The tenant-scoped Time Reporting directory supplies
the same attribution and the current reviewer configuration. Time Reporting authorizes submission
and review and retains ownership of the work records.

## Remaining v1 work

The [agreed Projects behavior](02-behavior.md) also covers department ownership, team participation
and bulk assignment, employee assignment requests, and project completion or cancellation with
account closure as a separate decision. Those workflows require further increments.
