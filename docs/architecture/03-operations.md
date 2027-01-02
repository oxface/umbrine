# Hosting, development and delivery

## Hosting and deployment

Azure Container Apps is the initial deployment target, with Aspire's AppHost/publish/deploy path as the intended deployment mechanism. Use separate application hosts and workers where justified and finite jobs for migrations/maintenance. AKS requires a demonstrated need beyond ordinary replica or worker scaling.

Short planned maintenance interruptions are acceptable initially. Global customer use prevents assuming a universal overnight window. Blue-green deployment is a candidate to reduce interruptions; module/capability maintenance can still be scoped where dependencies allow, even though code deployment is shared. Migration compatibility and competing worker versions require their own operational design. No zero-downtime guarantee is selected.

ACA supports blue-green deployment through revisions, traffic weights and labels. Microsoft's multitenant data guidance recommends backward-compatible application/schema evolution and sequencing destructive changes across releases. Traffic switching alone does not establish safe shared-database or background-worker behavior. [Microsoft: ACA blue-green deployment](https://learn.microsoft.com/en-us/azure/container-apps/blue-green-deployment), [Microsoft: multitenant storage/data](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/storage-data)

[Platform service expectations](../platform/02-shared-conventions.md#service-expectations) require recoverable business data/attachments and manual work during inference/email interruptions. Detailed recovery targets, maintenance scheduling and production procedures remain open. Deployment is not an Operator capability.

## Database connections and poolers

**Put no transaction or statement pooler between the application and PostgreSQL,** such as PgBouncer in
those modes. This includes one that a managed database service offers as an option.

Row-level security reads the current organization from a setting of the PostgreSQL session
([ADR 0013](adr/0013-row-level-security-for-module-contexts.md#mechanism)). Gloaming sets it when EF opens
a connection. A transaction or statement pooler gives the same session to another client between two
transactions or statements. That client would then work with the organization of the first one, and
neither Gloaming nor the database can detect it.

Npgsql's own connection pool is safe, because it resets a session before the next use. Keep that reset:
Gloaming refuses a connection string with `No Reset On Close=true`. A deployment that needs a transaction
or statement pooler must first switch every context to transaction scope. There every command needs a
transaction: reads, and also bulk statements that run without one today, such as the `ExecuteUpdate` in
`WorkflowNotificationReceipts.CompleteEmailAsync`.

The migrator deploys the policies after the migrations and verifies them with the customer login. When
the check finds a difference, it exits with an error, and the server does not start. It checks:

- **Policies:** row-level security is enabled and forced on every table that the models select, with
  exactly the expected tenant policy and no extra permissive one.
- **Rights that get around the policies:** the customer login is no superuser and has no `BYPASSRLS`,
  `CREATEROLE`, `REPLICATION` or server file or program role, also not through another role. It owns
  neither the database nor a protected table or its schema. It has no `CREATE` on the protected schemas
  and no `TRUNCATE`, `REFERENCES` or `TRIGGER` on a protected table.
- **The setting:** a new session of the login has no organization set.

It does **not** check ordinary grants, such as `UPDATE` on `handbook.history`, or membership in a role
without the rights above, such as `umbrine_operator`. It does not look at tables that no model selects,
nor at views and functions.

Each run locks the protected tables for a short time. Without `Runtime:CustomerPassword` the migrator
does not verify, and its output says so.

**An older server reads no rows in the protected modules once the migrator has run,** because it sets no
organization. This matters when two versions run side by side.

## Local development and cloud proof

Local Aspire should orchestrate Keycloak, PostgreSQL, Azurite, native Kafka and the required application resources. [Messaging direction](03-structure-and-stack.md#messaging-and-event-streaming) owns the Kafka preference and remaining managed-hosting choices. Real Entra is an optional external integration target, not a prerequisite for ordinary local development. Local OIDC tests cannot establish Entra-specific federation behavior. Cloud proof must cover actual sign-in, callbacks, credentials, shared keys, ingress and worker lifecycle.

## Notification delivery

Use Umbrine-managed delivery from an Umbrine-owned domain, clearly identifying Umbrine and the relevant organization. No provider is selected. [Notification behavior](../platform/02-personal-work.md#notifications-and-reminders) owns event/read/reminder semantics. Per-organization SMTP, customer-domain onboarding and From-address configuration are outside planned scope.

Workflow notification email runs in the customer server and rechecks the schedule, active assignment
or published decision under the recipient's organization and permissions. Enable it with
`ReviewReminderEmail:Enabled`. Under that section, set `EmployeeOrigin`, `GrowthOrigin`,
`PersonnelOrigin`, `ProjectsOrigin`, `HiringOrigin` and `OrganizationOrigin` to the public
HTTPS portal origins. Configure the managed relay with `Email:SmtpHost`, `Email:SmtpPort`,
`Email:RequireStartTls`, `Email:FromAddress` and any SMTP credentials. The default scan interval
is five minutes. Local and E2E AppHosts supply Mailpit. Accounts pick up their verified
address at their next OpenID Connect sign-in.

Growth stores a delivery receipt per organization, recipient and notification occurrence. A review
target date identifies a preparation reminder. An assessment assignment or returned submission
identifies assessment work. Objective notices use the agreement request, claim submission, or return
decision identifier. Entering consolidation or approval starts a new decision handoff.
Employee request decisions and approved results are published in the same transaction as the
business change, so enabling this slice does not email historical outcomes. A short
database lease coordinates server replicas and SMTP failures become eligible for a later scan.
An attempt whose SMTP acceptance precedes a lost database acknowledgement may be repeated using
the same message ID. Messages omit review findings and link to the portal that owns the work.

Personnel stores read and delivery receipts for planned leave, probation and checklist assignments in its own schema.
The shared receipt table retains each notification's read and email state. Pending requests are derived
from current eligible assignments. Every coverage replacement advances the coverage assignment,
while approval notices stay tied to the request. Decision notices use the recorded outcome
version, so enabling the slice does not email historical outcomes. Cancellation clears the
requester's earlier notice. Messages link to the Employee portal without leave descriptions
or decision notes.

Probation reminder occurrences use the target end date. Decision readiness follows the live
supporting review status. Employee milestone notices use transactionally recorded Personnel
case history. Emails link to the Personnel portal and leave reasons, notes and outcomes on the case.

Checklist notification delivery uses live assignee admission and pending work. Starting a checklist
or reopening an automatic onboarding activity records a new assignment occurrence. Emails link
through the Employee portal to the exact pending activity and leave activity details in Umbrine.

Projects, Time Reporting, Hiring and Handbook derive notice occurrences from their current
business records. Access stores the shared read flag, active send lease and relay acknowledgement
for each occurrence. The sender checks verified email, organization membership and the recipient's
organization-specific email preference before each send. Each source controls when an assignment
or reminder clears. A source error does not pause delivery for other sources.

After claiming an email, delivery asks the source for that one notice again through
`IWorkflowNoticeSource.FindCurrentAsync`. A notice that has cleared, or that now has another
occurrence, is not sent. By default, the source lists its current notices and selects the exact key.
A source can answer with a smaller read instead, with the same permission checks and the same
occurrence as its listing. Time Reporting does so for `time.review-designation`.

Each source declares the notice kinds it can emit as constants in a module-owned catalogue
(`WorkflowNoticeKinds`), and the server maps every kind to an email subject. Delivery resolves the
subject before it claims the email lease. A notice whose kind has no subject is skipped with a
warning that names only the kind and source: it takes no lease, stays in-app, and the source's later
notices are still sent. Architecture tests fail when a catalogued kind has no subject, when a
subject has no catalogued kind, or when a source declares no catalogue. A kind built outside its
catalogue is not detected before runtime; look for the warning if its email never arrives.

Every workflow path, including Growth and Personnel, also compares the notice's activity time with
the recipient's email start from Access: the latest of membership admission, readmission, the first
verified address and re-enabling workflow email. Earlier notices remain in-app only and are not
claimed for email: the host fetches the recipient's email target and passes its coverage test to
the Growth and Personnel delivery loops, which skip uncovered notices before claiming a lease.
Each send callback then reads the target again just before SMTP, declines when it is gone or no
longer covers the notice, and mails the fresh address. Undated notices fail closed; review, leave,
probation or checklist notices without recorded activity can be undated.
Access stores these boundaries on the membership, account and preference rows. The forward migration
that introduced them records existing memberships as admitted at upgrade time, so earlier activity
is not emailed.

Due-work reminders carry the later of their due time and when their target or the recipient's
assignment was recorded, so a reminder that becomes someone's work after their email start is
mailed. Growth preparation uses the latest first-target change or approved closure anchoring the
target. Probation follow-up uses the latest case application, setup revision or extension. Both use
the recipient's latest HR responsibility assignment from Personnel history. Time Reporting deadline
reminders use when the governing deadline revision was saved and when the person's account link was
recorded. Event notices keep their event time.

Use the stable delivery ID in the SMTP acknowledgement and failure logs to correlate retries with
the relay. Acknowledgement means the relay accepted the message. The same delivery ID is reused
if an attempt needs retrying. Check for deferred-source warnings if messages never reach the relay.
Logs omit recipient addresses and business contents. Local verification can also use the Mailpit
inbox, where the message link can be exercised with the intended recipient's account.

The sender-domain constraints follow the provider contracts:

- Azure Communication Services documents customer-domain verification and DNS-based SPF/DKIM sender authentication. This demonstrates an option for authorized customer-domain sending through a provider, without requiring the customer's own SMTP server. It is reference evidence, not a provider selection. [Microsoft: custom verified email domains](https://learn.microsoft.com/en-us/azure/communication-services/quickstarts/email/add-custom-verified-domains)
- Exchange Online's inside/outside-organization classification considers authentication and sender identity/domain conditions. Merely choosing a From address in the customer's domain does not establish internal-message status. [Microsoft: mail flow conditions and exceptions](https://learn.microsoft.com/en-us/exchange/security-and-compliance/mail-flow-rules/conditions-and-exceptions)

These findings explain the choice of a clear Umbrine sender; they do not establish a future sender-customization work item. Revisit only for a concrete customer requirement. A free-text From field does not confer permission to send for a domain or promise internal-mail treatment based on its appearance.

## Deferred offline archival

Retained data initially stays read-only in existing storage; [wind-down behavior](../platform/02-organizations-and-access.md#capability-wind-down-and-retention) controls customer access. Physical offloading, cold storage, archive packages and paid recovery are deferred. Ordinary CSV exports do not establish a restorable archive, and logical record archival is a separate domain operation.

Azure Blob Archive is an offline tier requiring rehydration before ordinary access, with recovery latency on the order of hours. This supports the proposed delayed-recovery model but does not select an Umbrine storage or restore design. [Microsoft: Blob access tiers](https://learn.microsoft.com/en-us/azure/storage/blobs/access-tiers-overview/)

## Production verification boundary

Local verification and library/package checks do not establish production readiness. Validate the
actual Azure identity, callbacks, secrets/key storage, ingress, migrations and worker lifecycle
before deployment. [Aspire ACA deployment](https://aspire.dev/deployment/azure/aca-deployment-aspire-cli/)
is the reference for the selected delivery path.

Use the [release rehearsal](03-release-rehearsal.md) to record the deployed revision, isolated and
production-like evidence, and release decision.
