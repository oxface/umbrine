# Organization administration and structure

## Capability activation and settings

Organization presents capability activation/deactivation and organization-level configuration to authorized customer administrators. The [shared capability controls](../platform/02-organizations-and-access.md#independent-capability-controls) remain authoritative: customer activation/configuration, commercial entitlement, rollout eligibility, individual resource permissions and inference allowance are separate.

Planned capability deactivation follows the [wind-down lifecycle](../platform/02-organizations-and-access.md#capability-wind-down-and-retention). Moving its user experience into Organization does not change that lifecycle or transfer commercial/funding authority from Operator.

Business definitions remain in their relevant applications: Growth defines the [development framework](../growth/02-development.md#framework-and-roadmaps), and Hiring authors its [assessment definitions](../hiring/02-definitions.md) and [pipeline presets](../hiring/02-assessment.md#pipeline-and-decisions). Organization-level scope or ownership of data does not by itself place its editor in the Organization application. Exact company settings and the placement of individual feature-specific settings require focused design. The application boundary does not imply a general settings or workflow engine.

## AI assistance settings

Active organization members can open **AI assistance** in Organization settings to see the current
UTC month's assigned and remaining calls and token credits, reserved usage, and whether assistance
is available. The view exposes only that organization's allocation and usage. Installation-wide
limits and other organizations' data stay private.

Technical organization administrators can enable or disable assistance with a recorded reason.
This preference is independent of the Operator-funded allowance: disabling retains the grant and
usage history, and enabling never supplies credits. A stale settings edit requires refreshing
before resubmission. Disabling blocks subsequent provider-call reservations; work already admitted
can finish. Manual authoring remains available.

Credits are a conservative token-reservation allowance, not currency or an exact model invoice.
Operator assigns the monthly grant. A request-for-more-allowance workflow remains optional future
scope under the [funding controls](../platform/02-organizations-and-access.md#independent-capability-controls).

## Working calendar

Open **Working calendar** in the Organization workspace to see the shared time zone, working
days and holidays. Active members can view the calendar. Organization administrators can
change the time zone, select working days, add or remove holidays, and save the changes. A
holiday can have a display name. The calendar marks holidays that fall on an ordinary day off.
An administrator can leave the holiday on its original date or choose a later, available working
day to observe it as a day off. Both dates remain visible.

Administrators can preview and copy selected holidays into another year. The preview proposes
matching month and day, allows editing the destination dates, and checks for conflicts. The
destination year retains the holiday name. Choose observed dates again for the new year's calendar.
The [shared calendar rules](../platform/02-shared-conventions.md#dates-business-time-and-calendars)
govern how other workflows use it.

The calendar keeps a bounded number of holidays so every workflow that reads it stays fast. By
default the shared list and each location's list hold up to 400 holidays, roughly 20 years at 20
holidays a year. The organization holds up to 4,000 holidays across all lists, for example the full
shared list plus 30 locations with 8 years of 15 local holidays. An observed day off belongs to its
holiday and does not count separately. A save over either limit changes nothing and says whether
one list or the organization total is too large; remove holidays that are no longer needed and save
again. The
[host configuration](../architecture/implementation/03-foundation-implementation.md#working-calendar-size-budget)
can set other limits.

## Organization structure

Organization Structure owns organizational-unit and location definitions and their structural relationships. [Personnel owns each person's dated affiliations with those units/locations and reporting relationships](../personnel/02-people-and-relationships.md#organization-structure). [Team definitions and membership belong to Projects](../projects/02-behavior.md#team-and-individual-participation). These business ownership boundaries are agreed; exact module packaging and contracts remain focused design.

Organization provides structure management. Initially, a broad admin-like structure-management permission allows its holder to apply changes directly, without a separate proposal/approval step. This authority can be granted and removed explicitly. It is separate from technical administration of memberships and capability configuration; holding those administrative permissions does not automatically grant structure-management authority. Finer-grained structure permissions and separate proposal/approval steps can be introduced when concrete change categories require them. This does not require a generic approval engine.

Departments, business units, locations, teams and reporting lines need not form one universal tree. A person may belong to a department, work at a site, report to a line manager and lead a project team. Structural containment and leadership do not automatically confer every permission over related records. Organization administrators handle users, invitations and applicable policies; that authority alone does not grant private Personnel, Growth or Hiring access.

Open **Structure** in the Organization workspace to view organizational units and locations.
Active members can read definitions. The **Manage organization structure** business permission
allows creating, editing, and archiving them. An organizational unit is a department or a
business unit, with an optional parent unit of either kind. Locations are separate definitions.
Names are unique among active definitions of the same kind. Archive keeps the definition and
its stable identity in history. Move or archive active child units before archiving their parent.

Saving or archiving from an open unit is checked against the structure as it was when the unit
was opened. If another change was saved since, the action reports the conflict and keeps the
draft; refresh and review the current values before trying again. A lead change made from the
same unit keeps its general details saveable only while the unit's name, parent and status still
match what was opened. A colleague's change to that unit is never overwritten without review.

The **Structure tree** shows active units, containment and the current lead. Expand a branch or
select a unit to view its schedule. The table also provides access to archived definitions.

### Unit leads

An active department or business unit can have one accountable lead on a given date and can be
vacant. The same person may lead multiple units. Organization owns the schedule and checks the
selected person's eligibility with Personnel when making an assignment. A recorded person without
an account is eligible; a linked account must be an active member at assignment time. Draft-only
profiles are not eligible. Active members can see the unit's recorded lead name, title and dates.
The **Assign organizational unit leads** grant allows changes and access to the eligible candidate
list. Each assignment can have a display title. Titles already used in the organization are offered
for reuse. The assignment creates no business permissions, approval authority or reporting lines.

Use the organization calendar's local date to determine the current lead. Assignments can start
today or later and use an inclusive last day when supplied. Scheduling a handover ends the
previous overlapping assignment the day before the successor starts. The new dates may not
overlap any already scheduled successor. Cancel a scheduled handover to restore its predecessor's
prior end date where the remaining schedule allows it. Resolve any dependent handover first.
Ended and cancelled assignments remain visible in the schedule and history.

### People and managers in a unit

Open a department or business unit and choose **People** to see the records currently affiliated
directly with it and each person's direct manager. Personnel supplies both relationships as of the
organization's local date. The manager may work in another unit. Both names link to **Managers**
on the person's Personnel profile. This view requires Personnel viewing authority.
The **Unit leads** tab shows who leads the unit as a whole.

### Retiring departments and locations

To archive a unit with a lead schedule, end current assignments and cancel any future
assignments. Earlier lead history stays visible on the archived unit.

A department, business unit or location can be retired after its current Personnel affiliations have ended and its scheduled affiliations have been cancelled or reassigned. An authorized Personnel maintainer resolves those references before completing retirement. The archive error identifies the blocking relationship without exposing individual Personnel records.

Before archiving a department, a Projects catalogue manager must reassign its customer accounts
and any customer or internal projects it owns. Account relationship ownership and project delivery
ownership are changed separately. Organization displays examples of the blocking records to
members who also have Projects catalogue access. Structure managers without that access see
which kind of change is required and can ask a Projects catalogue manager to make it.

Preserve affiliation and ownership history and keep its department/location references resolvable under the [shared history/removal rules](../platform/02-data-and-content.md#historical-definitions-and-removal). Referenced definitions are archived rather than deleted and are excluded from new selections.

## Membership administration

Organization hosts invitation management and membership administration. Employee Portal retains personal invitation acceptance and organization switching, and can link authorized administrators to Organization. [Platform membership rules](../platform/02-organizations-and-access.md#organizations-and-admission), including [intended-recipient restrictions](../platform/02-organizations-and-access.md#invitation-acceptance-exceptions), remain authoritative. An active technical administrator uses **Readmit member** in **Members** to record the reason for [readmission](../platform/02-organizations-and-access.md#membership-readmission). The decision and actor appear in the organization history.

Admission does not require a linked Personnel record. The [shared admission rules](../platform/02-organizations-and-access.md#organizations-and-admission) distinguish registration, invitation acceptance and explicit Personnel linking; a member can administer the organization before a workflow requires their Personnel record.

The creator's initial business permission grant authority follows the [shared grant rules](../platform/02-organizations-and-access.md#initial-business-permission-grants). Other technical administrators need that authority granted separately; neither technical administration nor grant management alone provides private business-record access.

## Handbook content

The customer organization supplies Handbook content through the Organization application's authoring and publication experience. Handbook itself is the named [page set in Employee Portal](../employee/02-behavior.md#handbook), rather than a separate application. This application split does not settle underlying content-module ownership.

Authoring includes creating Handbook sections and arranging/reordering pages within them. [Employee Portal behavior](../employee/02-behavior.md#handbook) owns the agreed reader experience and organization-wide readership; these controls do not customize Employee Portal's overall navigation/layout.

Start with Markdown authored, pasted or uploaded through an appropriate editor, plus links and supported attachments. [Rendering constraints](../employee/03-handbook-rendering.md) apply to both authoring and reader experiences.

Open **Handbook authoring** from Organization navigation. A page draft has a stable address
and can be placed in a named section. Lower positions appear first within each section. Pages
with the same position sort by title, then by their stable page address.
Editors can type, paste, or import a Markdown file and preview the draft before saving it.
Managing drafts and publishing pages require separate business permissions. Employee Portal
shows the last published version.

With **Manage Handbook drafts**, open **Draft with AI** in the Markdown editor. Send policy
notes to generate a page body, review the rendered proposal, and send refinement notes as needed.
The assistant uses the current editor text as context, including unsaved Markdown. The editor can
return to their latest proposal and submitted instructions in a later session. The conversation
is private to that editor and page, under the [shared AI rules](../platform/02-ai-assistance.md).

**Use in draft** puts the proposed Markdown into the editable field. If the page version or
editor Markdown has changed, generate a new proposal against the current draft. Edit and save
with the ordinary Handbook controls. A publisher reviews the saved page and uses **Publish page**
to make that revision visible in Employee Portal. The editor lists any missing title, section or
Markdown content needed for publication so a publisher can direct the draft author to the field.

Use drafts and explicit publication. Someone with publication permission can publish directly. Saving or autosaving a draft does not change the published Handbook. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) govern incomplete content and transition-time validation.

### Optional Handbook draft review

A draft manager can request review of a saved, unpublished revision from one other active
member with **Publish Handbook pages**. That publisher finds the request under **Awaiting my
review** and can return it with a reason. A draft manager can change the reviewer, including
when the assigned publisher becomes unavailable.

A changed draft supersedes any open review. To review the changed revision, the draft manager
explicitly requests review again. A returned reason stays visible while corrections are made.
Any authorized publisher can publish directly. Publishing the saved revision closes an open
request and records the actual publisher, saved revision and published version in Handbook history.
The Handbook module saves page state, review state and attributable history in one transaction.

Accepted creation, draft saves and publications retain the complete previous and resulting page
states with their attributable history, including draft and published Markdown, page metadata and
publication version/time. Saving or republishing a page must preserve the content that applied
before the change. These retained states can contain unpublished drafts; Employee Portal's
organization-wide published-page reads do not expose them.

## Business completion walkthrough

This working review checklist applies the agreed admission, administration, structure and Handbook rules. Different people can hold the relevant permissions; application presentation does not transfer ownership or authority.

| Part of the journey | Observable business result | Owning rules |
| --- | --- | --- |
| Establish organization access | An organization creator gains its administrator membership. An invited user gains membership through authenticated acceptance, with a Personnel record required only when a later workflow needs it. | [Admission](../platform/02-organizations-and-access.md#organizations-and-admission) |
| Configure available capabilities | An authorized customer administrator configures capability use within the independently controlled entitlement, rollout, resource-permission and inference-funding boundaries. | [Capability controls](#capability-activation-and-settings) |
| Maintain structure and affiliations | The authorized structure manager maintains units/locations. Personnel-authorized people maintain dated person affiliations; Projects retains teams and membership. | [Structure ownership](#organization-structure) |
| Resolve active links before retirement | Personnel-authorized people end or reassign current affiliations. For a department, Projects-authorized people also resolve its active account/project ownership through explicit reassignments or normal lifecycle decisions. Historical references remain resolvable. | [Retirement](#retiring-departments-and-locations) |
| Draft and publish Handbook content | AI helps turn supplied policy notes into an editable draft. Authorized people review and publish it, and active organization members read the published content in Employee Portal. | [Handbook authoring](#handbook-content), [Readership](../employee/02-behavior.md#handbook) |

### Handbook acceptance cases

These expected outcomes apply the agreed authoring/readership and shared AI rules; they are not executed tests. Casey is an authorized Handbook editor, Taylor has publication permission and Riley is an active Aster member. Detailed permission design and content-module packaging remain open.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| HBK-01: prepare content manually | Casey creates a draft Markdown Handbook page in an organization-defined section, using supported links or attachments where needed. | The draft can be saved/resumed without publication. Handbook sections/page ordering remain organization content within the Employee page set, without customizing the application's overall navigation. | [Authoring](#handbook-content), [reader scope](../employee/02-behavior.md#handbook) |
| HBK-02: refine an assisted proposal | Casey drafts from permitted policy notes, requests a revision and explicitly applies the selected AI proposal. | Proposals remain unapplied until adopted. Application changes editable content without publishing it or adding an AI-specific approval step. Complete manual authoring remains available with or without inference; the drafting dialogue retains author-private visibility. | [AI preparation](#handbook-content), [adoption/privacy](../platform/02-ai-assistance.md#one-authoring-workflow) |
| HBK-03: publish for active members | Taylor reviews and explicitly publishes the prepared page. Riley reads it in Employee Portal. | Active Aster members can read the published Handbook without a separate Personnel-record prerequisite. A member of another organization without active Aster membership gains no Aster readership. Narrower section/page audiences remain deferred. | [Publication](#handbook-content), [organization readership](../employee/02-behavior.md#handbook) |
| HBK-04: retain published content during revision | Casey edits and autosaves a new draft of an already published page. | Readers continue to receive its published content until an authorized publication. Saving or generating a revision does not replace it automatically or expose the author's saved AI conversation. | [Draft/publication separation](#handbook-content), [conversation visibility](../platform/02-ai-assistance.md#conversation-visibility) |
| HBK-05: respect referenced-record access | A published page links to a Growth record that Riley lacks permission to read. Riley follows the reference. | Handbook readership does not grant access to the private record. Its owning source permissions still govern access. | [Source restrictions](../employee/02-behavior.md#handbook) |

## Open questions

See [Organization vocabulary](01-domain.md) for the distinction between departments and
business units. Ownership rules for the domains that use these units remain with those domains.

Detailed dates and coordination for retirement and the treatment of ownership on closed accounts/projects remain focused design. [Projects](../projects/02-behavior.md#commercial-and-organizational-context) owns account and project ownership rules.

Exact settings, feature-specific configuration boundaries, backend module packaging, contracts and detailed affiliation/structure-change rules remain open. The initial structure-change flow is direct administration through a separate broad business permission; finer-grained permissions and any later change-specific approval flows require focused design. Handbook authoring/publication permissions and underlying content-module ownership remain open; its simple direct-publication flow is agreed. The confirmed business ownership split does not settle these remaining behavior or implementation decisions.
