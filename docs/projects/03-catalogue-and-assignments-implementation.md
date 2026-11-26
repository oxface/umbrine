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

## Remaining v1 work

The [agreed Projects behavior](02-behavior.md) also covers bulk assignment
from team rosters, employee assignment requests, and project completion or cancellation with
account closure as a separate decision. Those workflows require further increments.
