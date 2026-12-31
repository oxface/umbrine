# First workforce administration slice

This enabling increment replaces privileged SQL allowance grants
with a separate workforce portal. The broader [Operator baseline](02-behavior.md) remains
required before production.

## Identity and exposure

`apps/operator` is the Umbral workforce portal; `src/Umbrine.Operator` is its separate ASP.NET
host. Neither appears in the customer Apps catalogue. The host exposes only the safe global
organization directory, organization availability and inference administration; it does not compose customer membership
or business endpoints. Organization routes use current public slugs; stored allowance scopes
use immutable organization IDs.

Local and E2E use the `umbrine-workforce` Keycloak realm/client, with public registration disabled.
Production requires the separate workforce Entra directory/app registration described in
[identity architecture](../architecture/03-identity-and-isolation.md#operator-and-support).
No Azure registration has been provisioned by this increment.

Native OIDC validates the workforce issuer/audience. Endpoint policies additionally require one
matching issuer, one nonempty subject and `umbrine.operations`. Allowance mutations additionally require `umbrine.allowances.manage`. Organization availability
mutations require `umbrine.organizations.manage-availability`. These are deployment-managed staff application roles, separate
from customer roles and organization membership. The workforce cookie (`__Host-umbral`),
antiforgery cookie and Data Protection application/container are distinct from customer sessions.
Issuer/subject and the display-name snapshot identify the actual staff actor in history.

The `umbrine_operator` database login can read `access.organizations`; it can read/insert/update
`inference.limits`, read `inference.usage`, and read/append the staff-only
`inference.allowance_history`. It cannot read
customer accounts, memberships, Personnel or Hiring content, working agent history, checkpoints
or conversations, change reservations, or rewrite history. It has no access to the customer-origin
`inference.organization_setting_history`, and the customer login has no grant on the staff
allowance history, so neither login can write the other's audit. The login can read and update the separate
`access.organization_availability` state and read/append its operational history. It cannot change
organization registry fields or read the customer Access audit history. The customer Server cannot grant
allowance or read workforce history. Module setup owns grants; the finite Migrator owns role
provisioning. Maintenance remains possible through the separately held setup/admin connection.

## Delivered behavior

- Search and page the safe organization directory without opening customer content.
- Inspect installation and organization policy plus current UTC-month calls/reserved tokens.
- Grant, adjust or revoke bounded allowance with a required reason and optimistic version.
- Read paged allowance history with before/after values, staff attribution and timestamp.
- Use read-only workforce access without grant authority.

Both installation and organization ceilings must allow a new inference reservation. Policy edits
and reservations use the same short PostgreSQL advisory lock. Accepted edits advance the version
and append a native Gloaming audit record in the same transaction; stale/invalid edits append
nothing. Revocation sets limits to zero. Usage is retained, including when a new limit is below
already reserved usage, and already admitted work is not cancelled. A later grant does not reset
that usage. UTC month rollover chooses the next usage bucket without resetting policy.

The installation allowance is a ceiling shared by all organizations, not their default grant.
Nonzero local policies are explicit development/trial grants, not a shipped tier. Staff grant
allowance directly; customer requests are not required. Future tiers, extra credits and
pay-as-you-go funding remain undecided and deferred.

Organization details separate the delivered allowance Overview and History in addressable tabs.
Overview shows current counters and limits; Edit limits opens a bounded panel with an audit
reason and explicit Save. Revocation has a separate confirmation. Usage bars have actual positive
limits as denominators; zero limits show disabled assistance rather than an invented percentage.
Organization details also have an **Availability** tab where staff manage access and view its
separate history. Existing organization rows are active by default. An independent Access
migration context owns the availability state and operational audit tables.

Reserved tokens are conservative admission accounting, not provider invoices or settled actual
token usage. Provider endpoints and secrets remain deployment configuration and are never sent
to the workforce SPA. No organization or installation receives a funded policy by default.

The portal reuses shared shell/activity/error feedback, shadcn Base UI forms, responsive
TanStack collections, navigation protection and audit timeline. Policy editing uses explicit
save with a reason; unsaved values survive a refused stale edit until an explicit reload.

## Local setup and manual acceptance

Restart the local AppHost with `pnpm dev:stop` followed by `pnpm dev`, then open **<https://localhost:17447>**. The workforce backend is HTTPS 17448 /
HTTP 17090; all are distinct from the customer AppHost’s ports. Sign in as
`workforce-admin` using the local AppHost's `workforce-admin-password` parameter. Aspire generates
and persists that bootstrap secret; do not copy it into source or chat. A newly imported workforce
realm uses that credential. Changing the parameter later does not rotate an existing Keycloak
user's password; use Keycloak administration for rotation. For a workforce realm that already exists, add the
`umbrine.organizations.manage-availability` realm role and assign it to the authorized local staff
account, then sign in again.

1. Open Installation allowance and explicitly set a bounded monthly ceiling with a reason.
2. Find your organization and set its own bounded allowance. Verify saved feedback and history.
3. Draft/refine a Hiring criterion. Reopen workforce allowance and inspect the reservation.
4. Revoke the organization policy; a new generation must be refused. Existing proposals remain.
5. Restore a bounded allowance and verify the earlier reservation was retained.
6. Repeat organization lookup and policy/history inspection at mobile width.

Routine startup runs pending migrations and never resets developer data. The pre-v1 `Init`
baseline requires a new empty database; see the [migration lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).
There are no automatic staff grants to customer identities or legacy-state bridges.

## Verification and remaining scope

The isolated E2E AppHost includes disposable `workforce-admin`, `workforce-reader` and
`workforce-outsider` accounts with the documented E2E password. The same user names are not
customer realm identities. Browser journeys exercise real OIDC, staff/customer session separation,
allowance edits/history, read-only denial and responsive layout. The availability browser journey exercises customer access before
suspension, denial while suspended, restoration, and workforce history. Hiring's deterministic inference
transport uses real persisted allowance enforcement, funded through the staff API before the
journey. No Foundry calls are made by these browser tests.

PostgreSQL/HTTP integration checks cover customer-issuer/missing-role refusal, CSRF, stale edits,
required reasons, transactional before/after history, revocation with retained usage, missing
organizations, absent customer endpoints and database grant restrictions.

## Additional v1 administration

Workforce uses `umbrine.capabilities.manage` for entitlement and rollout changes and
`umbrine.support.manage` for support requests and approved reads. Organization business
grants independently assign customer support authorization. Existing local workforce accounts
need the new realm roles assigned before a fresh sign-in.

Access owns the organization demo designation, support decisions, capability controls and
operational audit. The customer runtime can approve or revoke existing support requests. The
workforce runtime can insert request fields and read its own requests through the Operator
endpoints. Handbook supplies a restricted database projection for one approved published page and
revision. Workforce has execute permission for the projection and no table-level Handbook read
permission. The projection checks the selected effective and approving memberships, organization
availability, expiration and revocation. It does not re-check the approver's support-approval
grant, which is evaluated only when the session is approved. A successful endpoint read and its access audit are
committed together.

Inference admits a call and its initial metadata in the same reservation transaction. It records
provider outcome on completion and stores only identifiers, timing, status and token counts.
An interrupted host can leave a call without a recorded outcome. Workforce views cover the last
30 days and use the existing read authority. The [behavior specification](02-behavior.md) defines
the workflow and production follow-up.
