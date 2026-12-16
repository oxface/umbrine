# Projects and participation behavior

## Project context and assignments

The Projects application's initial scope is project/customer-account context, responsible people, teams and their membership/participation, and dated individual assignments. Project managers, team leads and authorized coordinators can manage that information; source ownership and permissions remain explicit. Ordinary project descriptions, status/dates, documents and links to external work systems fit this scope. Day-to-day delivery/task tracking remains outside the initial application, and Time Reporting is separate.

A customer account represents the organization's customer, distinct from an Umbrine user account or tenant organization. Each customer project belongs to exactly one customer account, and one account can have several projects. Internal projects have no customer account. Projects can involve several teams, and persistent teams may contribute to several projects.

### Commercial and organizational context

Customer work is organized through projects belonging to customer accounts. Accounts can belong to departments within the organization. Finance and accounting retain their [deferred scope](../product.md#expansion-opportunities).

Each customer account has one owning department, while ownership can remain at organization level where departments are not used. This identifies responsibility for the customer relationship. Its projects can involve people from several departments. [Organization Structure](../organization/02-behavior.md#organization-structure) owns department definitions; Projects owns the account and its ownership relationship.

A customer project's owning department can differ from its customer account's owning department. For example, Department A manages the customer relationship while Department B owns delivery of a particular project. Account ownership and project delivery ownership represent separate responsibilities.

Each internal project has either one owning department or organization-level ownership. For example, company-wide Mentoring can be organization-owned while Engineering Training belongs to Engineering. People from other departments can participate; business ownership remains separate from management permissions and individual assignments.

Each new account or project starts with organization-level ownership. A catalogue manager can
transfer each owner independently from **General** to an active department or back to
**Organization**. The record preserves who transferred ownership, when, and the department
names at the time of the transfer. Ownership does not grant permissions or approve reported work.

Before retiring a department, reassign any customer accounts and any customer or internal projects
it owns under the [Organization retirement rules](../organization/02-behavior.md#retiring-departments-and-locations).
Projects retains authority over ownership changes and each record's lifecycle.

Changes to a project's customer-account link and ownership on closed records remain focused design.

### Team and individual participation

Projects owns team definitions and team-membership records. Teams are groups formed within the organization and can be distinct or customer-specific, while retaining an identity that can span projects. A person can belong to several teams concurrently. Team membership is separate from individual project assignments and project responsibilities; Personnel retains ownership of the person's relationship with the company.

Linking a team to a project records the team's participation. Individual participation is established through explicit dated project assignments. Linking a team does not automatically assign all its members, and subsequent team-membership changes do not automatically alter individual project assignments or work history.

Assignment managers can select members of a linked team in the project's **Assignments** tab.
A responsibility and inclusive start and optional end date apply to every selected member.
The whole selection succeeds together. If the team link or any selected membership is no longer
valid, review the current roster before trying again. Each selected member receives an ordinary
individual assignment under the same rules as individual entry.

Project assignments have their own identities and calendar dates. A person's assignments are not unique per project: they may return to a project, hold overlapping responsibilities, or work on several projects at once. Responsibility changes and participation history must remain available to Growth and Hiring. The agreed [staffing/allocation direction](02-staffing-and-allocation.md) remains future scope; capacity and allocation do not establish depth of practical experience.

Future allocation design must support fractional participation across several projects with different responsibilities. Allocation fractions and capacity planning remain outside the initial scope.

Growth's [review input assembly](../growth/02-reviews.md#review-input-assembly) uses permitted project history as context for recorded practical experience. Projects supplies factual work context; Growth retains the assessment of what that experience demonstrates.

[Time Reporting](../time-reporting/02-behavior.md#project-and-article-attribution) attributes reported time to these customer/internal projects and articles configured separately for each project. Projects retains ownership of the project definitions used by reporting.

### Assignment requests for occasional work

Employees can request a project assignment for work they need to report, describing the activity and its date without browsing projects outside their assigned list. For example, an employee can request an assignment for a two-hour interview they conducted.

A project manager or coordinator authorized to manage project assignments identifies the appropriate project and creates an ordinary dated assignment covering that work. The project then becomes available to the employee for reporting that work against its configured articles. Reporting-coordinator responsibility alone does not grant authority to manage project assignments.

Use the same assignment model for occasional and ongoing participation. During setup, authorized users can assign relevant employees in bulk to frequently used internal projects, such as Mentoring, Training or Hiring. These are ordinary assignments, not a separate reporting-only membership.

Approval of the assignment does not approve reported hours or overtime. The project's designated time-report reviewer still reviews the submitted time under [Time Reporting's rules](../time-reporting/02-behavior.md#submission-and-review). An assignment to an internal Hiring project does not itself grant access to confidential candidate records; access to other business records remains governed by their owning modules.

Employees submit and track requests under **Employee → Time reporting → Assignment requests**.
The view lists their pending requests, which they can withdraw, and a paged **Request history** of
their assigned, declined and withdrawn requests, newest request first.
An employee has at most one pending request per work date; a
second request for that date is rejected until the first is withdrawn, declined or assigned.
A request's work date must be in an open reporting month, no earlier than the month the
requester's account was linked, and no later than 90 days after today in the organization's
calendar. Both date bounds use the organization's time zone. Reporting months close independently,
so an earlier open month does not make a later closed month eligible. A person can hold at most
10 pending requests; withdrawing, declining or assigning a request frees its slot. These limits
bound the queue and the notifications and emails sent to every assignment manager for each pending
request; the [implementation guide](03-catalogue-and-assignments-implementation.md#pending-request-limits)
lists the host-configurable defaults.
**Projects → Assignment requests** is the organization queue for people with the assignment
management grant. Its **Pending** tab lists requests awaiting a decision; **Request history**
pages through decided requests, newest request first. A coordinator chooses an active project and a
responsibility and creates a one-day assignment for the requested work date. The coordinator can
instead decline the request with a reason visible to the employee. Project selection is available
to assignment managers; an employee supplies the work date and description. Product-defined request actions follow the [shared personal-work conventions](../platform/02-personal-work.md).

### Subject-matter expert engagement

V1 includes finding and engaging one or a few people with relevant expertise for a specific piece
of work. For example, a people manager looks for hands-on bare-metal Kubernetes experience to
invite a colleague to a pre-sales discovery call. [Growth proficiency and professional
experience](../growth/02-development.md#practical-experience) can inform selection under their
source visibility rules. When the engagement needs Time Reporting, use an ordinary dated project
assignment for each confirmed participant.

**Projects → Expert requests** is available with **Find experts and manage own expert requests**.
Search published skill names for the latest confirmed proficiency and approved active experience
months, or find a known colleague by name. Results are limited to other applied Personnel profiles
linked to active organization members. The result exposes professional summaries under the SME
grant. Growth retains the underlying review, comments, evidence and unconfirmed claims.

A request can record technologies, a required deployment context and a preferred provider.
**Match profiles** ranks [Personnel technology experience](../personnel/02-people-and-relationships.md#technology-experience)
that covers the criteria together above partial matches. A preference helps order comparable
matches. Kubernetes and `k8s` resolve to one technology. When a technology's spelling closely
matches a discoverable employee entry, the coordinator can choose the suggested spelling and run
the search again. Results show the matching activity,
last-used date and whether evidence is self-reported or from an approved Growth review.

For example, a bare-metal Kubernetes request can name Hetzner as a preferred provider. A record
covering Kubernetes on bare metal at another provider can be a stronger match than separate
records of managed Kubernetes and unrelated Hetzner hosting. A provider preference does not
turn partial evidence into coverage of the requested technology and deployment context.

The coordinator sends a title, requested dates and description to the selected experts. They can
include expected hours per invitee, either as a total for the request or for each week. Both the
coordinator and invitees can see the estimate alongside the dates. The estimate describes the ask.
A request can start before a project exists. Each expert receives an independent Employee Inbox action and
can accept or decline. An invitation nobody answered stays pending only while its request window can
still happen: once the window's end date has passed in the organization's time zone, the pending
invitation leaves the invitee's Inbox, notices and detail view, can no longer be answered, and leaves the
coordinator's request detail. Nothing is deleted or answered on anyone's behalf, and answered invitations
stay visible. The coordinator sees responses on their own request. Cancelling it closes
outstanding invitations. With project assignment authority, the coordinator can assign an accepted
expert to an existing project using the requested dates. One response can produce one dated
assignment. Existing assignments retain their own lifecycle.

An organization can create at most 100 expert invitations per day (UTC), counting both sent
requests and interested employees confirmed on an opportunity. Cancelled, answered and expired
invitations still count, so cancelling and resending does not restore the allowance. A request
whose selected experts would exceed the day's remaining allowance is refused as a whole; the
coordinator can invite fewer people or try again the next day. The host can configure the limit
([implementation](03-catalogue-and-assignments-implementation.md#expert-invitation-budget)).

After selecting recipients and entering dates, a coordinator can see overlapping project
assignments through their assignment permission. For people whose absence records they already
coordinate, they can see dates and partial-day hours from confirmed or reported unavailability.
Schedule context stays within the requested date range. Capacity forecasts and allocations follow the separate [staffing and allocation scope](02-staffing-and-allocation.md).

### Open expert opportunities

A coordinator can publish a request to all linked employees or to selected linked employees.
Employees in the chosen audience see the brief, experience criteria, dates, expected effort and
interest deadline in **Employee → Opportunities**. An employee can express interest once, add an
optional note about experience or availability, and withdraw before being selected.
The deadline is inclusive in the organization's time zone.

The coordinator sees responses and can review the same schedule context for interested
employees before confirming participants.
They can continue reviewing after the deadline and close the opportunity when selection is complete.
Employees with a response can still see their own status after closure. Confirmed participants can
receive an ordinary dated project assignment through the existing assignment permission.

## Customer account lifecycle

Completing a customer's last active project does not end the customer relationship. Keep the customer account available for future work until a separate decision ends that relationship. For example, a project can end in June and another begin in October under the same customer account.

Closing a customer account requires that it has no active projects. Authorized people resolve any remaining projects separately under their own lifecycle rules before the account can close. Account closure does not itself close projects or grant the account owner authority over each project. A catalogue manager closes the customer account from **General**. A closed account remains
readable with its history and cannot be selected for a new project.

## Project completion

A person with both catalogue and assignment management grants chooses **Complete project** on
**General** and enters a completion date. Review the assignments that need an end date or have a
later end date before confirming. The date must be on or after the start of every affected
assignment. If the affected assignments or their recorded ends change after review, refresh the
preview and confirm again.

Confirmation records the project outcome and applies the assignment endings in one transaction.
Assignments whose end dates are on or before the completion date retain those dates. The ended
project and historical assignments remain readable. New assignments and team links require an
active project. Existing assignment dates and configured articles still determine historical
reporting eligibility; review and correction of recorded hours remain in Time Reporting.

When the future staffing capability is used, its [staffing-resolution prerequisite](02-staffing-and-allocation.md#project-completion-and-cancellation) also applies before project completion.

## Project cancellation

An authorized person can cancel a project that is abandoned before normal completion, recording a reason and effective date. Cancellation is a distinct outcome from completion. Use the same explicit confirmation of remaining open individual assignment endings as for project completion, ending them on the chosen date while preserving assignments that already ended and their history.

Preserve work already performed, reported time and project history. Time Reporting retains ownership of its reporting records and corrections; cancellation does not erase those records. Retained participation and work provide factual context for Growth's assessments. Cancellation uses the same grants and date validation as completion. Reopening remains focused design.

The future [staffing-resolution prerequisite](02-staffing-and-allocation.md#project-completion-and-cancellation) also applies before project cancellation when that capability is used.

## Responsibilities and permissions

An employee's ordinary project list shows only projects they are assigned to. Time Reporting's project selection respects that visibility boundary. Broader project-management visibility remains subject to the person's separately authorized responsibilities; ordinary employees do not browse an organization-wide project directory. Occasional work outside existing assignments uses the [assignment-request flow](#assignment-requests-for-occasional-work).

Project responsibilities may imply permissions within their scope. Someone can lead Project A and be a developer on Project B, with applicable grants combined for each resource. The authoritative representation of role membership and permission derivation is part of the pending authorization research.

The [authorization strategy](../architecture/03-identity-and-isolation.md#resource-authorization-and-queries)
owns shared admission and permitted-query rules. Authoritative project relationship storage and
permission derivation remain focused design; the application's folder does not settle those module interfaces.

## Later project processes

Extended project processes, including project-excellence, security and working-practice checklists, remain later capabilities. When considering a particular process, research how common it is, which variations matter and whether it merits product-defined behavior, focused configuration or a separate customizable mechanism. Do not select a generic process engine before those concrete cases justify it. This is a future assessment policy, not an instruction to research or implement every candidate now.

The agreed [Project Excellence direction](02-project-excellence.md) is advisory review and improvement.
Its owning document retains the remaining business questions; mandatory milestone/launch approval
requires a separate scope decision. External reference examples do not define Umbrine's process.

## Business acceptance cases

These cases apply the selected v1 account, project and participation rules to observable outcomes for later human, agent or automated checks. They are not executed tests or exhaustive exception criteria. Staffing/allocation, Project Excellence and delivery task tracking retain their separate scope.

Aster has Sales and Engineering departments. Casey has the relevant Projects management permissions; Riley and Alex are colleagues, and Morgan has reporting-coordination responsibility without project-assignment-management authority. Each action assumes its required membership, scoped permissions and valid dates. The names and dates are illustrative; examples do not select creation defaults or additional date-validation rules.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| PRJ-01: separate customer and delivery ownership | Casey creates customer account Northstar, owned by Sales, and customer projects Atlas and Boreal under that account. Engineering owns Atlas delivery. | Each customer project has exactly one customer account. Account relationship ownership and Atlas delivery ownership remain separate; participants can come from other departments. Ownership alone does not grant management permissions. | [Account/project context](#project-context-and-assignments), [business ownership](#commercial-and-organizational-context) |
| PRJ-02: maintain internal work context | Casey creates organization-owned Mentoring and Engineering-owned Training as internal projects. | Neither project requires a customer account. Their business ownership remains separate from individual assignments and management authority. They can supply project attribution for internal work without selecting finance/accounting functionality. | [Internal ownership](#commercial-and-organizational-context), [reporting attribution](../time-reporting/02-behavior.md#project-and-article-attribution) |
| PRJ-03: reuse a team without assigning everyone | A team includes Riley and Alex. Casey links it to Atlas and Boreal without making individual assignments. | The same team identity participates in both projects. Linking it creates no individual project assignments or automatic reporting-project availability for its members. | [Team/assignment distinction](#team-and-individual-participation), [ordinary visibility](#responsibilities-and-permissions) |
| PRJ-04: assign selected members explicitly | Casey selects Riley from that team and creates a dated Atlas assignment through bulk assignment. Alex is not selected. | Create an ordinary individual assignment for Riley under the same rules as individual entry. Alex receives no assignment merely through team membership. | [Bulk assignments](#team-and-individual-participation) |
| PRJ-05: preserve assignments when membership changes | Riley has an Atlas assignment. Casey removes Riley from the linked team and adds Alex to it. | Riley's assignment and recorded participation history remain unchanged. Adding Alex does not create an assignment. Team membership and Personnel company relationships remain distinct. | [Membership changes](#team-and-individual-participation) |
| PRJ-06: retain overlapping and returning participation | Casey records two valid overlapping Atlas assignments for Riley with different responsibilities, a concurrent Boreal assignment and a later return to Atlas. | Retain the distinct assignment identities, responsibilities and dated periods. Permitted Growth/Hiring uses can reference the factual history; participation duration alone establishes no skill judgment or allocation fraction. | [Dated participation/history](#team-and-individual-participation), [practical-experience ownership](../growth/02-reviews.md#review-input-assembly) |
| PRJ-07: request an occasional-work assignment | Riley needs to report a two-hour interview on 17 November and describes that work/date without browsing unassigned projects. An authorized assignment manager identifies the internal Hiring project and creates an assignment covering the work. | Hiring becomes available to Riley for reporting that work against its configured articles. Use an ordinary dated assignment, with no separate reporting-only membership. Authorized assignment managers handle the request from the Projects queue. | [Assignment requests](#assignment-requests-for-occasional-work), [attribution](../time-reporting/02-behavior.md#project-and-article-attribution) |
| PRJ-08: keep assignment and business approvals separate | Morgan attempts to create Riley's assignment using reporting-coordinator responsibility alone. Separately, Riley receives the authorized assignment from PRJ-07. | Morgan's responsibility alone does not authorize assignment management. Riley's assignment approves neither reported hours nor overtime and grants no confidential Hiring-record access. | [Request/authority boundaries](#assignment-requests-for-occasional-work), [time review](../time-reporting/02-behavior.md#submission-and-review) |
| PRJ-09: complete with confirmed assignment endings | Atlas has open individual assignments and an assignment that ended on 10 November. Casey chooses 30 November as the valid completion date and confirms the shown open assignment endings. | Complete Atlas and end the remaining open assignments on 30 November. Preserve the earlier 10 November ending and all participation history. Completion does not itself end the customer relationship. | [Project completion](#project-completion), [account independence](#customer-account-lifecycle) |
| PRJ-10: cancel an abandoned project | With cancellation authority, Casey records Boreal's abandonment reason and valid effective date, then confirms its remaining open assignment endings. | Record cancellation as distinct from completion and end open assignments on that date. Preserve earlier endings, work already performed, reported time and history. Reporting corrections remain with Time Reporting. | [Project cancellation](#project-cancellation) |
| PRJ-11: retain the customer between projects | All Northstar projects have finished, but no separate decision has closed the account. Later, Casey prepares another project for that customer. | The account remains available for future work. Ending its last active project does not automatically close the customer relationship. | [Customer account lifecycle](#customer-account-lifecycle) |
| PRJ-12: close an account separately | An authorized person attempts to close Northstar while one project is active. Project-authorized people later resolve the remaining projects through their own lifecycle rules, and the account-authorized person closes Northstar. | The first closure attempt waits for the active projects to be resolved. Account closure neither closes them automatically nor grants project-management authority. Closing afterward is a separate authorized decision. | [Account closure](#customer-account-lifecycle), [completion](#project-completion), [cancellation](#project-cancellation) |

[Coordinated department-retirement cases](../personnel/02-people-and-relationships.md#business-acceptance-cases) exercise the separate Personnel, Projects and structure authorities; [Organization](../organization/02-behavior.md#retiring-departments-and-locations) owns the retirement prerequisites. Source permissions and [attributable business history](../platform/02-shared-conventions.md#business-audit) apply throughout. Account relinking, reopening and treatment of closed records at department retirement remain focused design below.

## Open questions

Team definitions and team-membership records belong to Projects. Customer/internal project ownership and project completion/cancellation with confirmed assignment endings are agreed. Department retirement requires resolving its account and project ownership under the [Organization rules](../organization/02-behavior.md#retiring-departments-and-locations). Project reopening, exact project/customer fields, additional operational views, changes to a project's customer-account link and ownership on closed records remain focused design. Allocation fractions, capacity planning and extended processes are later capabilities. Practical-experience assessment belongs to Growth and cannot be inferred from allocation or elapsed assignment time alone.
