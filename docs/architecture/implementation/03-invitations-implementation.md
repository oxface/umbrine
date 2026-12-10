# Organization invitation implementation

[Platform admission rules](../../platform/02-organizations-and-access.md#invitation-acceptance-exceptions) own the business boundary. Access queues invitation emails transactionally, delivers them through a separate SMTP worker, retains a copyable link, and checks recipient identity on acceptance. Local delivery uses Mailpit; production email-provider configuration and the identity-provider rehearsal remain future work.

## Recipient verification and binding

The host requests the OIDC `email` scope. After native authentication validates the configured provider, `ApplicationActorResolver` accepts exactly one `email` and one `email_verified=true` claim from the authenticated identity. Missing, duplicate or unverified claims provide no invitation-recipient proof under the default policy. The explicit `Oidc:TrustLocalEmail` option emulates that proof only in Development and only for the configured issuer. Startup rejects the option in other environments. Local and E2E AppHosts select it; production Entra claim mapping remains deferred. The host supplies this proof through the scoped `IInvitationRecipient` contract; request JSON and arbitrary request headers cannot supply it. Test headers exist only inside the test authentication handler.

Before acceptance, Access compares the invited email with that verified address, trimmed and case-insensitive. It does not apply provider-specific alias, dot or plus-address rewriting. This establishes the intended recipient for an explicit action; it never merges global accounts, associates Personnel records or automatically joins an organization at sign-in. An invalid link or recipient mismatch reveals no organization preview.

Acceptance binds the invitation to the current immutable Umbrine user ID. Subsequent previews/replays require that account, even if its email later changes. A different account with a matching email cannot take over an accepted invitation. Providers or federation configurations that cannot establish the required verified address fail closed; the managed/federated Azure identity path still needs its cloud rehearsal. The identity session must be refreshed when its claims change.

## Lifecycle and transactions

Active technical administrators create/list/revoke invitations only in their admitted organization. Creation returns a random 256-bit token once, for the browser to construct a link. The invitation table stores its SHA-256 hash rather than the usable token; listings and business history contain no token. The outbox separately retains protected email content for delivery. The initial expiry is seven days. One unaccepted, unrevoked invitation per organization and normalized email is allowed; revoke an expired or lost invitation before issuing its replacement. Creation runs its duplicate check, [daily allowance](03-foundation-implementation.md#daily-write-limits), invitation, audit and outbox writes in one transaction, so the 51st invitation of an organization's UTC day commits none of them.

`Pending`, `Expired`, `Revoked` and `Accepted` are derived from the stored invitation facts and current time. Accepted invitations retain their result after expiry. Revocation requires the current version and cannot remove accepted membership; membership administration is separate.

Acceptance and revocation lock the invitation row in a PostgreSQL transaction. Acceptance commits its account binding, any new membership and attributable audit entries together. New members receive neither technical administration nor business grant authority. Existing active members retain their membership and privileges. New invitations cannot reactivate suspended memberships. Pending invitations that predate readmission are rejected for the retained account and for an address previously bound to it. Replay of an accepted invitation reports current membership status for the bound account. Conflicting writes and audit failures roll back the whole transition.

## Typed audit details

Gloaming already supplies a generic audit envelope: source, action, subject, attribution, outcome, schema version and JSON details. Access supplies small typed V1 payloads for each accepted change instead of extending a nullable DTO. The module selects action/subject metadata from the payload type and reads stored payloads through an action/version whitelist. No CLR type names are persisted. Unknown action/versions produce an explicit unknown-details result while retaining the envelope.

The history HTTP contract exposes the envelope and a discriminated `details` union. Native OpenAPI generates frontend types; the activity component renders only recognized fields. A new module owns its own event vocabulary and history permissions rather than extending Access's payloads.

## Transactional email delivery

Access creation commits the invitation, audit entry and Gloaming outbox message in the same explicit PostgreSQL transaction. An enqueue/save failure rolls everything back. The HTTP response returns the created invitation and one-time token without waiting for SMTP. The portal says **email queued**, with a copyable link; queueing does not claim delivery.

The module owns `access.outbox_messages`, its migration, typed `access.invitation-email-requested` V1 payload, and dispatcher registration. The message carries invitation ID and protected email content. Native ASP.NET Core Data Protection protects the usable token, recipient and organization name before persistence. Server and worker share only a dedicated invitation ring: application discriminator `Umbrine.Invitations`, keys in `invitation-keys/key-ring.xml` of `ConnectionStrings:InvitationProtection` (or `InvitationProtection:BlobUri` with managed identity), and the `Umbrine.Access.InvitationEmail.v1` purpose. Each host builds it as a separate keyed provider in its own service container, so it never shares the host's default Data Protection services. The worker configures no customer web ring and receives no `DataProtection` store; invitation keys cannot read or issue customer cookies, antiforgery tokens or sessions. Protect the invitation ring and keep required historical keys available across retries/restarts; database backups alone do not decrypt the payload. Deployment must grant the worker identity access to the invitation container only and keep the customer container restricted to the customer Server; this per-container access is deferred deployment work.

`Umbrine.Worker` selects Gloaming's PostgreSQL dispatcher and optional worker loop. Claims and completion use short leased transactions; no database lock remains open during SMTP. Each attempt uses a fresh scope. Ordinary failures retain delayed retries; unconfirmed completion/failure accounting faults the worker and native host supervision stops the host. The default lease is 30 seconds, retry delay five seconds, idle poll 200 milliseconds. No Kafka hop is required to deliver this email intent; Kafka remains the selected broker when broker/event-stream work is introduced.

Despite its general project name, the current host composes invitation delivery only; it is
not a universal scheduler or executor for all future background work. Additional replicas can
compete through the same leased dispatcher. Future workloads can share a host where appropriate
or use separate hosts when scaling, resource requirements or credentials differ. Module-owned
handlers/outboxes remain separate from host composition; no generic job platform is required
by the present slice.

Before sending, the module checks the invitation's identity and organization and suppresses revoked, accepted or expired invitations. The same query checks for [committed readmission](../../platform/02-organizations-and-access.md#membership-readmission) using the stored invitation's organization, normalized email and creation time. Dispatch completion can mean either SMTP acceptance or deliberate suppression. No delivery-status UI or completed-message pruning job is selected yet.

Only a still-valid invitation is then checked against [organization availability](../../platform/02-organizations-and-access.md#workforce-organization-availability), using the same suspended-organization predicate as acceptance. While the organization is suspended, the publisher throws an internal withheld signal whose message carries no recipient, token or organization name. Access registers an outbox failure policy: a withheld message retries with code `organization-suspended` after one minute, doubling per failure since the latest redrive up to one hour, and is never dead-lettered. Each retry rechecks validity first, so reactivation sends a still-pending invitation and expiry, revocation, acceptance or readmission completes the message without sending. Other publisher failures keep the dispatcher's ordinary retry delay with code `delivery-failed`.

The shared `Umbrine.Hosting` adapter uses MailKit, with required STARTTLS by default, optional SMTP credentials and a ten-second attempt timeout. Local Aspire explicitly selects plaintext SMTP to its isolated Mailpit inbox. Links use the validated HTTPS `Email:PublicOrigin`, never an incoming Host header. Invitation SMTP settings belong to the worker. The server uses its own managed SMTP configuration when review preparation emails are enabled. Exceptions/logs omit credentials, recipient and usable tokens.

Delivery is at least once. SMTP acceptance followed by uncertain outbox completion can produce a duplicate email; retries retain the same MIME Message-ID as a correlation aid, not an exactly-once guarantee. The acceptance action is independently replay-safe. Revoke/recreate replaces a lost link; the system never silently creates a second invitation because email is delayed.

The finite migrator provisions separate host credentials. `umbrine_customer` can select/insert
outbox rows but cannot update/delete dispatch state. `umbrine_access_worker` can select/update
the outbox and read invitations and organization availability; it cannot change availability, read
memberships/accounts/history or alter the schema. External provisioning must grant the same
availability read before deploying a worker that withholds suspended-organization invitations.
The Access migration installs a readmission function that returns only a boolean for an organization
and invitation ID. Setup grants execution to the worker; external provisioning must grant the same
function access before deploying the updated worker, without granting membership reads.
Setup credentials stay in the migrator. The [foundation guide](03-foundation-implementation.md#identity-admission-and-accountable-writes)
owns the current shared customer-Server credential composition.

## HTTP and presentation

[Invitation endpoints](../../../src/Umbrine.Server/Endpoints/Access/InvitationEndpoints.cs) compose with the Access endpoint group:

- Organization-scoped list/create/revoke routes require admission and technical administration; the module rechecks authority. The list returns every invitation state, including expired, accepted and revoked ones, as one bounded page of the shared page contract (`PageIndex`, `PageSize`, at most 100; default 25), newest first with the invitation ID as tie-breaker. Older states stay reachable by page and the Organization portal list pages them with the shared collection pagination; there is no pending-only default and no purge. Canonical slug/alias routing remains shared with other organization endpoints.
- Global preview/accept routes require authentication but no organization selection. Preview is read-only; acceptance requires native antiforgery validation.
- The preview is uncached. The SPA sets a no-referrer policy for invitation links. Tokens must be treated as sensitive in operational logging and support tooling; application audit stores only the invitation ID and recipient, never the link.
- The customer API excludes `/api/invitations` from ASP.NET Core request tracing because its preview and accept paths contain the raw token. Exported logs omit logging scopes for the same reason: the hosting scope carries `RequestPath`. Trace correlation still comes from the active trace context. This does not protect the portal URL, framework or proxy access logs, or collector retention. Before production, verify redaction at the ingress and collector with a synthetic marker through the portal, sign-in, preview and accept paths; do not use a real invitation token for the check.

Organization presents email invitation administration, queue confirmation and the one-time copyable link. The current foundation also presents global acceptance in that portal, retaining the return path through sign-in. This does not change the intended [Employee Portal ownership](../../employee/02-behavior.md#navigation-and-personal-context) of personal account/acceptance navigation when that application is introduced. The recipient can inspect the invitation and accept explicitly, open the admitted organization, or see that an accepted membership is inactive.

## Local identity policy

Local/E2E Keycloak registration collects the profile and password without email verification. Keycloak has no SMTP configuration or Mailpit dependency. Mailpit receives application invitations and review preparation reminders. The host explicitly trusts a single email from its configured local issuer in Development, retains exact recipient matching and binds explicit acceptance to the immutable account. It does not merge accounts or link Personnel by email.

[Orchestration setup](../../../orchestration/README.md#local-email-and-existing-realms) owns ports and the settings update for a previously persisted realm. Production retains the verified-proof requirement; Entra External ID/federated claim mapping and provider rehearsal remain deferred, with no production local-trust bypass.

## Verification boundary

The PostgreSQL/HTTP tests cover recipient mismatch and ambiguous/unverified claims, ordinary-member defaults, stable account binding, concurrent acceptance, replay after suspension, existing privileges, expiry/revocation/version rules, scoped administration and transactional rollback. Delivery checks exercise encrypted queue storage, no HTTP SMTP call, worker dispatch/retry, suppression of stale mail, withholding during organization suspension and separate database permissions. Identity checks cover the selected local policy and its startup restriction. Playwright reads the actual invitation email from Mailpit and exercises separate administrator, intended-recipient and wrong-account sessions against the isolated E2E AppHost.

The [foundation verification guide](03-foundation-implementation.md#verification) owns shared
verification requirements; retain individual run results in ignored artifacts. Production
email/identity-provider configuration, delivery retention/operations UI, configurable invitation
lifetimes and customer federation remain future work. Personnel linking
and business grants follow their current [Personnel](../../personnel/03-people-implementation.md)
and [role administration](03-business-roles.md) implementations.
