# First workforce administration slice

Recorded 29 October 2026. This is the next enabling platform increment after the current
criterion-authoring review, ahead of further AI feature expansion. It replaces the need for
privileged SQL allowance grants during ordinary development and trial administration. The
broader [Operator baseline](02-behavior.md) remains required before production.

## Identity and exposure

Use the separate Operator/workforce portal and ASP.NET host described in
[identity architecture](../architecture/03-identity-and-isolation.md#operator-and-support).
Production staff authenticate through Umbrine's workforce Entra directory/app registration,
separately from the customer External ID directory. Local and E2E environments use a separate
Keycloak workforce realm, issuer and client; customer registration or organization roles do not
grant staff authority. The same local Keycloak instance can host both realms.

The workforce portal has its own origin, cookie and administrative authorization policies.
It is outside the customer Apps catalogue. Hiding a link does not provide the identity boundary:
the Operator host must reject customer identities at its endpoints. Keep its administrative
runtime credentials separate from the customer Server's read/reservation permissions.

## Included behavior

- Find organizations and inspect their operational state without opening private business data.
- Activate/suspend an organization through an explicit, audited staff action. Define suspension
  enforcement for new requests and already running work before delivering that action.
- Inspect current monthly usage/reservations and persisted installation/organization allowance.
- Grant, adjust or revoke bounded organization allowance with optimistic concurrency and audit.
  Enforce the policy together with installation ceilings; edits do not silently reset usage.
- Accept and review an organization allowance request, including a bounded trial grant. Customer
  administrators can request allowance but cannot approve or fund their own request.
- Show operational failure/refusal reasons and keep provider configuration/secrets in deployment
  configuration, separate from stored allowance policy.

Detailed billing, subscriptions, customer-managed inference credentials and customer-content
support sessions remain outside this first increment. It does not replace the later required
read-only support baseline. An Operator account gets no implicit private conversation access.

## Delivery and acceptance

Compose the workforce portal, host and separate realm into local and isolated E2E orchestration.
Reuse shared UI, audit and allowance infrastructure while preserving separate authentication.
Use a finite staff bootstrap path rather than public registration or customer membership grants.

Acceptance must demonstrate that customer accounts cannot call staff APIs, staff can manage
allowance without SQL or a deployment, changes take effect without resetting usage, and every
administrative change records the actual staff actor and relevant policy values. Show that the
workforce portal never appears in the customer Apps list. Define the organization-suspension
boundary and request lifecycle as part of this slice rather than assuming they already exist.

No workforce UI/host or realm has been implemented by recording this slice. The current customer
[criterion implementation](../hiring/03-criterion-authoring-implementation.md) has automated
verification; the founder's next manual acceptance pass is still pending.
