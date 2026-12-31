# Set up projects, assignments and reporting articles

Set account and project owners and prepare projects for time entry with dated participants, articles and reviewers.

## Create a project {#catalogue}

Open **Projects** from the application menu. With **Manage customer accounts and projects**,
create a customer account under **Customer accounts** when needed. Under **Projects**, create
the project with its name and select the account for customer work. An internal project
can be created without an account. Open a customer account's **Projects** tab to see its projects,
or open a project's **General** tab to rename it or follow the link back to the account.

## Import existing Projects data {#csv-import}

Download each template from its import panel and keep the same source key for each record
when you run the import again.

1. In **Customer accounts**, choose **Import customer accounts from CSV**.
2. In **Projects → Import CSV**, choose **Import projects from CSV**. Fill in the imported
   account's source key for customer work and leave it blank for internal projects.
3. After importing the relevant Personnel profiles, choose **Import assignments from CSV**.
   Reference the project and person by their source keys. Enter dates as `YYYY-MM-DD`.
   Both dates count and a blank end date means the assignment is ongoing.

**Preview import** shows the proposed changes and any row errors. **Apply import** saves the
whole file when it passes validation. Repeat imports can correct account or project names
and an assignment's responsibility or end date. Keep the project-account link and each
assignment's original project, person and start date.

## Set a department owner {#ownership}

Open **General** on a customer account or project. The account's **Customer relationship owner**
handles the customer relationship. The project's **Delivery owner** handles delivery and can
belong to a different department. An internal project can also have a delivery owner.

With **Manage customer accounts and projects**, choose **Change owner**, select an active
department or **Organization**, and choose **Save ownership**. New accounts and projects start
with **Organization** as owner. **Ownership history** shows who made each transfer, when it
happened, and both owners at the time. Change each affected record before
[archiving its department](/organization/structure#help-archive).

## Assign people for specific dates {#assignments}

With **Manage project assignments and teams**, open the project's **Assignments** tab and add an
assignment. Choose an applied Personnel profile, describe the person's project responsibility,
and enter the first day and optional last day. Both dates count. An assignment can be ended
while keeping the dates and history. A Personnel profile can be assigned before its account is
linked. The link is required when the employee reports time.

Assignments determine which projects are available for the work date. The responsibility label
describes project work. Job profiles and business permissions are managed separately.

## Configure articles and reviewers {#reporting}

With **Manage customer accounts and projects**, open the project's **Time reporting** tab.
Add the reporting articles employees should select for work on this project. Rename an
article when needed. Existing entries keep their recorded history.

Under **Time-report reviewers**, choose the primary reviewer and, optionally, a different
substitute. Reviewers need applied Personnel profiles linked to active members. Either can
decide a submitted entry, and the current designations govern the queue. Configure the
**Overtime approver** separately. You can change these designations even while your own time or
overtime is waiting for a decision. Project history records the designation and the decision
names who made it. See [review hours and track coverage](/time-reporting/review)
for the reviewer and coordinator workflows.

If someone cannot submit time, check their Personnel link, assignment dates, reporting
article and whether there is an available reviewer for the project.

## Reapprove project responsibilities after readmission or an account change {#reviewer-readmission}

A retained designation from an earlier membership needs explicit reapproval. The same applies
when the person's Personnel record is linked to a different account: that account gets no review
queue or approval authority until you reapprove it. Relinking the same account keeps the
designation. With **Manage
customer accounts and projects**, open the project's **Time reporting** tab. Open **Time-report
reviewers**, select the reapproval for the returning primary or substitute and save. Open
**Overtime approver** separately to reapprove that designation. Review both settings if the
person previously had both responsibilities. [Readmit the existing membership first](/organization/access#help-readmission).

Check that the person's applied Personnel record is linked to their current active account.
The reporter can check the available reviewer names in **Employee → Time reporting → My time**.
The reviewer can confirm access to the project's queue in **Projects → Reviews → Time entries**.

## Assign selected team members {#bulk-assignments}

In the project's **Teams** tab, link the team. Open **Assignments → Assign team members**, select
the team and the people who will participate, and enter their shared responsibility and dates.
Each selected person receives their own assignment. Later team roster changes leave those
assignments intact.

## Handle occasional-work requests {#assignment-requests}

In **Employee → Time reporting → Assignment requests**, enter the work date and describe the work.
Withdraw a pending request from **Pending requests**; find the outcome of decided requests in
**Request history**, newest first. An assignment manager opens
**Projects → Assignment requests** and reviews the request. Choose the appropriate active project
and responsibility to grant a one-day assignment, or decline with a reason. On approval, the
employee can choose the project for that work date and submit time through the ordinary review.
A request's work date must be in a reporting month that is still open and, by default, no more than
90 days ahead. Each person can have at most 10 pending requests by default; withdrawing a request or
a manager's decision frees a slot.

## End a project or close a customer account {#project-endings}

With both catalogue and assignment management grants, open a project's **General** tab and
choose **Complete project** or **Cancel project**. Set the end date and give a reason for
cancellation. Select **Review assignment endings**, check which dates will change, and confirm.
The project and its reporting history remain available. Existing assignment dates still govern
which historical work dates can be reported.

To end the customer relationship, open the account's **General** tab and choose
**Close customer account**. This requires the catalogue management grant and all customer
projects to be completed or cancelled. The closed account stays visible with its past projects.
