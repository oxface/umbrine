# Employee Portal behavior

## Navigation and personal context

The combined scope includes organization switching, an application catalogue with links, personal assigned work, permitted profile/organization/project information, personal availability and notifications. Domain-specific actions use the responsible feature's experience and business rules. **Home** is the default organization-scoped landing page. It shows up to three pending Inbox tasks, the next three organization holidays from the working calendar, and the latest three available notifications. Each section links to its full view. The pending work, holiday and notification data retain the source views' authorization and update rules.

Account, invitation acceptance and organization creation must be reachable before organization selection. Invitation and membership administration are presented in [Organization](../organization/02-behavior.md#membership-administration), with links for authorized users. Independent browser tabs can use different organizations; [identity design](../architecture/03-identity-and-isolation.md#identity-and-admission) specifies how that context is carried.

The [platform inbox](../platform/02-personal-work.md) owns the shared action and notification conventions. [Personal availability](../platform/02-shared-conventions.md#dates-business-time-and-calendars) combines the organization working calendar and permitted [Personnel-owned absence records](../personnel/02-absence.md); it does not create duplicate absence data. Employee Portal provides absence submission and tracking under Personnel's business rules.

Personal Growth views link to [review progress and results](../growth/02-reviews.md#employee-visibility-and-progress) and [objective/claim inbox handoffs](../growth/02-development.md#inbox-handoffs). Growth owns the underlying work, progress information and feedback-release rules wherever Employee Portal presents them.

**Technology experience** lets linked employees maintain the [Personnel entries](../personnel/02-people-and-relationships.md#technology-experience) used for expert discovery.

Personnel owns [PIP employee participation and visibility](../personnel/02-performance-improvement.md#employee-participation-and-visibility), including the boundary between the shared plan and restricted HR preparation. Those rules apply wherever Employee Portal presents PIP information.

Personnel also owns [probation participation and visibility](../personnel/02-probation.md#employee-participation-and-visibility), including employee comments/evidence, restricted HR preparation and the separate release boundaries for linked Growth assessments.

Future [staffing/allocation](../projects/02-staffing-and-allocation.md) includes a [personal confirmed-staffing summary and change requests](../projects/02-staffing-and-allocation.md#employee-visibility-and-change-requests). Projects retains the staffing rules, authority and access boundaries. This view follows staffing's future-scope status.

### Inbox

The Inbox lists pending objective agreement reviews, submitted completion claims awaiting
review, and returned completion claims the employee can revise. It uses the selected organization
and the member's current Growth eligibility. Every eligible assigned assessor sees the review
while it is pending. A decision by one assessor clears that review for all assessors. Returning a
claim gives the employee a revision item until they resubmit or the objective is cancelled.
On wide screens, a compact list stays beside the selected task. On narrow screens, the task
opens separately with a Back to inbox action. Growth supplies the decision form or the returned
claim draft and feedback. Each task can also open the full objective in Growth.

Growth rechecks access and current state when a member opens or acts on the objective. A successful
decision or resubmission clears the selection, updates the list and confirms the result.

The Inbox also lists one performance assessment per active assignment, including self-assessments
and returned assessments when their stage is open. The summary shows saved skill progress or the
number of skills requested for revision. Resume assessment opens the assigned contribution in
Growth. Next to review moves through unfinished skills, or through the requested skills on a return.
Submitting an assessment clears its Inbox card. Growth continues to own access, submission and
feedback disclosure.

Personnel adds a separate Inbox task for each pending leave approval and coverage response.
Leave tasks appear before Growth work, with earlier leave dates first. Opening a task checks
the current assignment and opens the appropriate decision. Completing one response clears
its task. Confirmed, rejected or cancelled leave clears the remaining tasks, and replacing a
covering colleague assigns a task to the replacement.

A [subject-matter expert invitation](../projects/02-behavior.md#subject-matter-expert-engagement)
appears for each invited employee. Open it to see the requester, dates and description, then accept
or decline. Responding clears the action. A coordinator uses Projects to record any associated
dated assignment after acceptance.

When regular review preparation is due, assigned HR with preparation permission sees a reminder
in Inbox. It links to the employee's schedule in Growth and clears when a review draft exists.
[Growth owns the timing and eligibility rules](../growth/02-reviews.md#regular-review-recurrence).

## Performance reviews

Open **Performance reviews → Request a review** to send a request to your assigned HR, with
an optional note. You can withdraw it while it awaits HR or check its status once HR begins
preparing a review. If HR declines, open the request to read the reason.
[Growth](../growth/02-reviews.md#requests-preparation-and-initiation) owns preparation and initiation.

## Leave

Open **Leave** to request planned leave, report or correct sickness, and view your absence status.
Submitting your own absence requires a linked Personnel record. **Assigned actions** is available
to eligible approvers and covering colleagues regardless of that link. Approvers and covering
colleagues respond separately. You can replace a colleague who declines coverage and cancel
future pending or confirmed leave. [Personnel absence](../personnel/02-absence.md) owns the rules.

**Calendar** shows your leave and sickness alongside the organization working days and holidays.
Members granted **View coworker availability** can choose a colleague and see their availability
without the underlying reasons. [Personnel owns the calendar readership rules](../personnel/02-absence.md#personal-availability).

## Handbook

Handbook names a page set within Employee Portal. Umbrine provides the application's overall layout/navigation and supported entry types; each customer organization supplies the content. Organizations can create sections and arrange/reorder pages within Handbook. Entries may be hosted pages, curated external links or document references. Benefits, policies and practical guidance are examples rather than a universal mandatory content set. The earlier standalone document-library deferral remains in place; this is not a general document-management system or SharePoint replacement.

The [Organization application](../organization/02-behavior.md#handbook-content) provides content authoring and explicit publication. Employee Portal presents the published Handbook to all active members of that organization; narrower page/section audiences are deferred until a concrete need appears. Draft saves do not change its published content. References to other business records retain their source access rules. [Rendering constraints](03-handbook-rendering.md) own security and implementation considerations.

The **Handbook** opens the built-in **Working calendar** and keeps published company pages in its
sectioned navigation. On narrow screens, open **Handbook pages** to choose a page.
The calendar shows the current and next year using the saved
organization working days and holidays. It distinguishes holidays on regular days off from
observed days off and shows names when the organization supplies them. The current year follows
the organization's time zone.
Use personal availability for [Personnel-owned absence records](../personnel/02-absence.md)
and their permitted visibility.

## Possible assistant

A documentation/business-data assistant is a possible later enhancement, not an Employee application prerequisite. It must use authorized sources and business capabilities under the existing inference controls. Retrieval, MCP integration and any actionable behavior require separate design; a broad assistant is not selected merely because the application combines several views.

## Open questions

[Organization behavior](../organization/02-behavior.md#open-questions) tracks detailed authoring/publication permissions and underlying content-module ownership. Exact Handbook presentation, dashboard details, catalogue/personal-view editing rights and save mechanics require focused design; the initial section/page organization and readership rules are agreed.
