# Identity, sessions, isolation and permissions

## Identity and admission

Access is separate from Personnel: application users, linked external identities, memberships, invitations and technical grants have their own lifecycle. Personnel records can precede accounts and retain business history after access ends. The same user can belong to several organizations. Organization context belongs in browser/API URLs rather than a mutable global current-organization session field, allowing independent tabs.

Organizations must be able to invite/pre-register people before first login and use their own IdP. Email is suitable for delivery and candidate matching, but email text alone must not silently merge identities or transfer historical access. The [first invitation implementation](implementation/03-invitations-implementation.md) verifies the invited address using trusted identity claims and explicitly binds acceptance to an immutable application account; trusted directory pre-binding and JIT admission policies need further design. No automatic external business-data synchronization is planned for v1. JIT identity provisioning may refresh identity-sourced display fields at sign-in.

Validated OIDC identity uses the trusted issuer and stable subject identity; it does not by itself establish which Personnel record belongs to that account. The [OpenID Connect claim-stability rules](https://openid.net/specs/openid-connect-core-1_0.html#ClaimStability) define issuer/subject as the stable identity pair. [Microsoft's claims guidance](https://learn.microsoft.com/en-us/entra/identity-platform/id-token-claims-reference#use-claims-to-reliably-identify-a-user) warns that email/UPN can change or be reused and must not serve as persistent user identifiers. These references were checked on 16 October 2026. Desired [onboarding linking automation](../personnel/02-onboarding-and-offboarding.md#onboarding) must establish the authorized association as well as authenticate the account; trusted pre-binding, conflict handling and federation mappings remain design/rehearsal work.

The preferred identity candidate is a shared Umbrine Entra External ID tenant supporting managed accounts and federation to customer Entra directories. Federation setup, sign-in routing, account linking and provider-specific behavior require a cloud rehearsal. One external directory does not imply one Umbrine organization per identity.

The [membership product rule](../platform/02-organizations-and-access.md#organizations-and-admission) withdraws protected organization access while preserving global sign-in and other memberships. Access checks active membership during organization admission and permission evaluation. [Membership readmission](../platform/02-organizations-and-access.md#membership-readmission) is a separate Access decision over the retained membership. Queued work still requires consumer admission decisions.

## Operator and support

Operator is for Umbrine personnel and should use a distinct ASP.NET host, app registration, workforce Entra identity and administrative endpoints, reusing appropriate module services. Customer accounts do not acquire Operator authority. Multiple authentication schemes in one host remain technically possible, but are not the preferred starting arrangement.

The [first workforce administration slice](../operator/03-first-administration-slice.md) uses a
separate local/E2E Keycloak realm and client, with the workforce Entra directory/app registration
in production. The Operator portal is outside the customer application catalogue. Separate host
policies, issuer/audience validation, cookies and runtime credentials enforce the boundary;
customer organization administration does not confer staff authority.

Workforce cookies have an eight-hour absolute lifetime by default, with sliding renewal disabled.
Configure the Operator host's `Authentication:SessionLifetime` with a positive .NET TimeSpan
value, for example `12:00:00` for twelve hours, or set the environment variable
`Authentication__SessionLifetime=12:00:00`. Invalid or nonpositive durations fail startup.
Activity does not renew the session; increase this setting to fit the intended operating shift.

Every request checks the ticket's issue time against the configured lifetime, including cookies
with a longer stored expiry. Tickets without an issue time require a fresh sign-in. For the
deployed Operator host, an authenticated session must also match the configured Workforce Entra
tenant and have a directory snapshot no more than five minutes old. Operator intersects the
ticket's roles with the enabled roles currently assigned for its own enterprise application.
Removing one role denies that capability without changing the other grants or renewing the cookie.
Removing `umbrine.operations`, disabling the staff account, or deleting it denies Operator access.
A directory failure after expiry of the cached snapshot returns `503` for protected requests;
neither reads nor writes depend on stale roles. Local Keycloak and isolated test hosts retain
sign-in roles when no directory tenant is configured.

Configure `WorkforceDirectory:TenantId` in the deployed Operator host, with matching
`Oidc:Authority` (`https://login.microsoftonline.com/{tenant-id}/v2.0`) and `Oidc:ClientId`
(the Workforce Operator application ID). Set `WorkforceDirectory:ServicePrincipalId` to the
Object ID of the corresponding **enterprise application** in that tenant, not the app registration
Object ID. Operator verifies that object before reading staff accounts or grants. The default is
the host's system-assigned managed identity; set `WorkforceDirectory:ManagedIdentityClientId`
to use a dedicated user-assigned one.
The managed identity must belong to the Workforce tenant. Microsoft Graph documents
[`Directory.Read.All`](https://learn.microsoft.com/en-us/graph/api/user-list-approleassignments?view=graph-rest-1.0#permissions)
as the minimum application permission for the user app-role assignment query. It is tenant-wide
read access; approve it for a dedicated Operator identity only. Do not grant directory write
permissions for this check. Prefer direct assignments and rehearse the actual assignment model
and account-availability read with the staging identity before rollout. Missing configuration
for an Entra issuer prevents startup in every environment; only local Workforce Keycloak and
the isolated test issuer can use sign-in roles without directory configuration.

Five minutes is the maximum cache age, not a hard deadline from a directory change. Entra
replication can delay what Graph reports. A hard deadline would need a separate Operator-side
revocation control that is effective across replicas as part of offboarding.

The application cookie lifetime is independent of the identity provider's token lifetime; native
[`UseTokenLifetime`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.openidconnect.openidconnectoptions.usetokenlifetime?view=aspnetcore-10.0)
remains disabled. Session duration is deployment policy.

The [Operator support rules](../operator/02-behavior.md#customer-support) define customer approval authority and scoped, expiring, revocable sessions that default to read-only. The accepted "view as this user" mode constrains the view by both the selected customer user's permissions and the approved support scope; keep the operator's authenticated identity and audit attribution distinct from the effective user and customer authorizer. Do not assume Gloaming.ActorIdentity's optional initiator is a general impersonation subject or authority grant. Effective-user mechanics, permission implementation and any support write access remain under design.

Operator session responses include an opaque stable identity derived from the validated issuer
and subject. Operator business query keys include that identity, and the workforce route content
remounts when it changes. A session refresh removes previous staff data and cancels its pending
query responses so another account cannot inherit cached snapshots or local edit state. Display
names and rotating CSRF tokens do not identify a staff account.

The shared portal query cache discards snapshots after a definitive refused read. Failed retries,
route remounts and delayed write acknowledgements cannot restore them; only a successful read
releases that query identity's refusal. Refusals survive query removal for the lifetime of the
portal client so an earlier mutation cannot recreate inaccessible content. Ordinary network,
server, timeout and rate-limit failures preserve mounted drafts when no read has been refused.

## Browser sessions and credentials

Use native backend OIDC and cookie authentication. Local Keycloak registration has no email verification ceremony. Local/E2E hosts explicitly select Development-only trust of the configured issuer's single email claim for invitation proof; production rejects that option and still requires verified proof. Entra claim mapping and the managed/federated registration rehearsal remain deferred. See [invitation policy](implementation/03-invitations-implementation.md#local-identity-policy). Organization permissions remain application policy; native claim mapping can expose workforce Operator app roles.

Require host-only Secure/HttpOnly cookies and antiforgery protection. Customer authentication tickets are stored server-side in an Access table behind the native cookie session store ([ADR 0014](adr/0014-server-side-customer-sessions.md)); Operator keeps cookie-only tickets with its own directory checks. Data Protection keys are separate: use private Blob storage with managed-identity access in Azure and persistent Azurite locally. Replicas share the relevant host's key ring; customer and Operator hosts use separate key storage. The invitation Worker holds only a separate invitation ring with its own discriminator and container, shared with the customer Server for queued invitation content; it never holds the customer web ring. Additional Key Vault wrapping of these protection keys is not an initial requirement.

For OIDC client authentication, prefer supported Microsoft.Identity.Web credential sources over custom certificate or assertion code. Managed-identity federation is a candidate for the Operator registration where its same-directory requirements are met. For the customer registration, the working production baseline is a Key Vault certificate loaded through the native credential source, accepting that the private key enters backend memory. Public-certificate registration and rotation still need coordination. This is distinct from the Blob Data Protection key ring. A Key Vault-referenced client secret is a simpler alternative to evaluate, rather than a custom signing layer.

Data Protection key storage and OIDC client credentials are different concerns. Their candidate mechanisms must be verified in the selected versions and production identity topology.

### Customer portal session reuse and SSO

Customer portals use the same backend OIDC client and customer web keyring, with a
Secure, HttpOnly, host-only `__Host-umbrine` cookie. Only customer Server replicas hold that
keyring. Cookies do not isolate ports: Organization
and Personnel on `localhost` share that cookie. This is intentional local session reuse, but
cross-port navigation alone cannot prove provider SSO.

A customer application session ends no later than 12 hours after sign-in by default, even
while active. Set `Authentication:SessionLifetime` on the customer Server to a positive .NET
`TimeSpan` to choose a different maximum (for example, `Authentication__SessionLifetime=08:00:00`).
An empty setting uses the default; malformed or nonpositive durations prevent startup. Use a
practical duration that can be added to the current UTC time. A new OIDC sign-in can still reuse
a valid provider session.

The Server keeps each session's ticket in Access ([ADR 0014](adr/0014-server-side-customer-sessions.md));
the cookie carries only a random session key. Every authenticated request looks the session up,
so signing out removes it and any retained copy of that cookie is rejected on every replica. The
stored ticket, including the ID token for provider logout, is protected with the customer web
ring; the table keeps only a hash of the key. Signing out with an expired ticket clears the stale
cookie the request carried and removes its stored session if one remains; it never challenges,
so a stale account menu cannot start a new sign-in. A request carrying no auth cookie changes
nothing, because the Lax cookie is absent from cross-site POSTs and a clearing response would
still end the user's live session. A live ticket still requires the CSRF token and ends the
provider session too.

Disabling an account only at the identity provider does not yet end existing application
sessions; they last until logout, the session lifetime or membership suspension. Whether
sessions should follow provider disablement through refresh-token revalidation, back-channel
logout or an accepted limitation is a pending owner decision. Suspending the membership or
organization denies organization access immediately.

The isolated SSO journey removes Umbrine cookies while retaining Keycloak's session, then
performs a fresh authorization-code/PKCE challenge and callback through each portal. The same
immutable account is restored without another credential prompt. Native RP-initiated logout
ends that provider session; a subsequent fresh challenge asks for credentials. This proves the
local provider flow, not Entra/federation or production ingress. The same journey keeps a copy
of the application cookie from before logout and verifies that it is rejected afterwards.

Separate production hostnames would each receive their own host-only application cookie and
session, and use the IdP session for SSO. Signing out of one host ends that host's session and
the IdP session but not a session already issued on another host. Cross-host logout needs a
per-account revocation over the stored account ID and a rehearsal before those deployment
guarantees can be made.

## Tenant isolation

Start with shared database tables and tenant discriminators. Database-per-customer and mixed shared/dedicated placement are deferred because migration-fleet operation would add substantial early complexity. Shared tables still require trusted tenant establishment, ownership-aware writes, same-tenant relationships and isolated worker operations.

Gloaming.Tenancy establishes an immutable operation tenant; consumer policy admits the organization. Its HTTP adapter delegates membership checks to the consumer. Gloaming.Persistence.EntityFrameworkCore independently provides opt-in ownership filtering and tracked-write checks. Neither establishes fine-grained resource permissions or PostgreSQL RLS, which a separate Gloaming package supplies.

Every organization-keyed entity in the Personnel, Growth, Hiring, Time Reporting, Projects and Handbook contexts declares Gloaming tenant ownership; Gloaming audit, agent checkpoint, history and transcript rows instead carry a tenant/partition query filter. Owned types follow their owner. Access is the documented exception: its contexts hold the tenant registry itself (organizations, memberships, invitations, grants and availability) and serve tenantless account and admission flows, so they carry no ownership filters and Access operations scope organization rows explicitly. An integration inventory test enforces this rule for the module contexts.

Public organization slugs resolve to immutable internal organization IDs only after active membership is checked. Current and historical addresses share that admission boundary; changing an address never changes the tenant ID, record ownership or audit identity. Gloaming's tenant identifier is opaque, so this resolution belongs to Umbrine without a library change. The [delivered resolver and alias behavior](implementation/03-foundation-implementation.md#organization-address-resolution) implement the [organization address rules](../platform/02-organizations-and-access.md#organization-addresses).

Other addressable business objects should follow the same separation between public address and stable identity, within namespaces and permissions owned by their modules. Their concrete slug and alias policies remain work for those slices; this does not introduce a global cross-module slug registry. See [the decision](adr/0008-public-slugs-and-stable-identities.md).

The current Gloaming HTTP composition establishes tenancy after native authorization middleware. Tenant-aware resource checks belong after admission inside module operations; earlier native authorization handlers cannot assume established tenancy. The actor adapter's earlier actor establishment is a separate contract.

PostgreSQL RLS is accepted for the Personnel, Growth, Hiring, Handbook, Projects and Time Reporting contexts before v1 ([ADR 0013](adr/0013-row-level-security-for-module-contexts.md)), as a second layer under the ownership filters and save guards. It is **not yet enforced**: Gloaming's `Gloaming.Persistence.EntityFrameworkCore.Postgres` accepts only text ownership keys and requires a context-begun transaction for every command, so adoption waits on Gloaming's uuid ownership (G1), reads without a transaction at every call site (G3) and same-tenant transaction adoption (G4). Until then the interim rules in the [coding conventions](03-coding-conventions.md#tenant-isolation-readiness) apply. The accepted design uses one `umbrine.organization_id` setting for every selected context and leaves Access and Inference without policies. Umbrine's policies, restricted credentials, external poolers and worker lanes still need proof when adoption lands, under the [current review](03-structure-and-stack.md).

## Resource authorization and queries

Modules define permissions for their resources. Authorization roles, usersets and relationships determine applicable grants; project responsibilities must support permission derivation within each project's scope. Effective permissions can combine across assignments without leaking from Project A to Project B. Organizational containment and leadership only confer the permissions explicitly defined by the model.

Commercial entitlements and business invariants remain separate. For example, authorization can determine who may approve a stage; Hiring validates its current state and records the decision. Organization-administration authority alone does not grant private Personnel, Growth or Hiring access.

### Current module permission strategy

Authentication establishes **who** is calling through native backend OIDC and cookie handling.
Access then admits an active organization membership and establishes immutable operation
context. Authorization remains an application responsibility after that admission:

1. Each selected module registers stable, namespaced `BusinessPermissionDefinition` values
   during DI composition. Access validates nonempty, globally unique keys at
   host startup. This is an in-memory catalog, not a startup write to business grants.
2. Access owns organization membership, organization-defined roles and direct permission-grant administration. Registering
   a permission never grants it. Technical administration, grant authority and private business
   access remain separate. Current grants cover an entire selected organization.
3. The owning module checks the relevant permission and its resource/relationship predicates,
   including on direct service calls. Personnel separates organization-wide record permissions, account linking and HR assignment
   from employee-specific process authority. Its assigned-HR and linked-employee predicates
   remain module-owned; Growth owns mentoring and review-stage participation.
4. The same resource predicates must constrain lists, counts, exports and AI-source selection
   before materialization. UI visibility and permission lists are not enforcement. Business
   state and commercial entitlement checks remain separate from authorization.

Current checks read live membership, role definitions/assignments and direct grants, so suspension and grant revocation do not depend
on reissuing the identity-provider token. Permission names do not become JWT claims. Renaming
or retiring a key requires an explicit compatibility/data decision; startup does not rewrite
retained grant/history rows, and unknown catalog keys convey no effective permission.

The recommended next step is to extend module-owned relational predicates when relationships
are implemented. OpenFGA remains an option rather than an adopted dependency. Its
[relationship model](https://openfga.dev/docs/concepts) supports richer authorization graphs,
but adopting it also requires a source-of-truth, tuple update/revocation and permitted-query
strategy. Reconsider it against concrete cross-module relationships and query volume, rather
than building a general engine or mirroring business data speculatively.

Organization-defined roles are [implemented with additive direct grants](implementation/03-business-roles.md).
Fixed role templates, role nesting and external group synchronization remain deferred. The
[initial business permission grant policy](../platform/02-organizations-and-access.md#initial-business-permission-grants)
is separate from technical administration. Finer relationship scopes and delegation/recovery
policy require explicit design without continuous business-data mirroring as the default.

Lists, sorting, pagination, counts, exports and AI-source selection apply the owning module's
resource predicates before materialization. Individual permission checks alone do not establish
query isolation.

### Relationship-aware candidate queries

Candidate queries belong to their consuming module and check that operation's permission
before reading relationship context. They return only authorized candidates and permitted hints;
role filters in the shared picker further narrow that result. The write path independently checks
current eligibility. No client-supplied relationship or suggestion flag authorizes a change.

Access's `IOrganizationMemberDirectory` provides an active-member projection with explicitly
assigned active business role IDs/names, without exposing role permissions or administrative
flags. Personnel composes its own HR relationships and account-link exclusions with that
projection. Current Personnel read permissions cover the selected organization; future finer
record scopes must constrain relationship queries as well as candidate/detail results.

Stable, module-owned relationship kinds carry meaning, while display labels remain translated
or organization-authored. Future project-manager routing should use a semantic project
responsibility identifier, not an authorization-role name, job title or display-text comparison.
Projects supplies its own project-responsibility candidates; Personnel applies leave-approval
eligibility under its [absence rules](../personnel/02-absence.md). HR assignment candidates
do not authorize either operation.

## Authorization language

**Principal**:
The application user or system identity requesting an operation.

**Grant**:
An assignment that contributes permission directly or through relationships.

**Userset**:
Principals selected through a relationship, such as the team leads on a particular project.

[Permission and authorization role](../platform/01-domain.md) describe Umbrine's access vocabulary. Business responsibilities can contribute scoped grants without becoming universal administrative authority.

## Evidence and open questions

Identity admission/linking, cloud federation, RLS adoption and cross-host session revocation
remain consumer obligations. The selected Gloaming packages supply reusable mechanisms;
[package adoption](implementation/03-gloaming-adoption.md) owns package updates and required consumer verification. [Delivery status](../coverage.md) distinguishes local implementation
from pending production rehearsal.

## Further references

- [OpenFGA modular models](https://openfga.dev/docs/modeling/modular-models) and [search with permissions](https://openfga.dev/docs/interacting/search-with-permissions).
- Gloaming.Tenancy, Gloaming.Tenancy.AspNetCore and Gloaming.Persistence.EntityFrameworkCore package documentation owns their library contracts; review the selected version when upgrading.
- [ASP.NET Data Protection Blob storage](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-storage-providers#azure-storage), [Microsoft.Identity.Web certificates](https://learn.microsoft.com/en-us/entra/msidweb/authentication/certificates) and [managed-identity trust](https://learn.microsoft.com/en-us/entra/workload-id/workload-identity-federation-config-app-trust-managed-identity).
