# Organization-defined business roles

Delivered 28 October 2026. The [platform behavior](../../platform/02-organizations-and-access.md#organization-defined-business-roles)
owns role meaning and effective-permission rules; [Personnel](../../personnel/03-people-implementation.md#responsible-hr-assignments)
owns employee-specific HR responsibility.

## Ownership and enforcement

Access Contracts exposes `IBusinessRoles` for definition and assignment changes and extends
`BusinessGrantAdministration` with roles and their membership records. Modules continue to
check `IBusinessPermissions`; no module reads Access tables or interprets a role name.
Both direct grants and roles require the existing separate `CanManageBusinessGrants` authority
to administer. There is no new grant-authority escalation through role membership.

An effective-permission check first admits a current active organization member. It checks the
registered catalog and current direct grants or active assigned roles. Boolean role checks use
PostgreSQL array containment; the permission list combines distinct known keys from scoped
queries. Permissions do not become identity-provider claims, and revocation needs no token
refresh. In-flight operations retain the existing operation-time admission boundary; this is not
a cross-module transaction or a cancellation mechanism for already accepted work.

## Persistence and history

Access owns `business_roles` and `business_role_memberships` in its schema. A role has an
immutable ID/public slug, editable name, explicit `text[]` permission set, active flag and optimistic
version. Names are unique within an organization after invariant case normalization; renaming
leaves the public slug unchanged. Catalog registration never modifies persisted role definitions.
Archived/removal semantics are represented by deactivation, not deletion.

Role memberships reference both the role and organization membership through composite,
organization-scoped foreign keys. Retained `IsAssigned` rows have independent optimistic
versions. Definition updates affect every assigned member; membership changes affect only that
member. Concurrent stale edits receive 409. Duplicate names also conflict; invalid names, unknown
permission keys and unavailable new assignment targets receive 422. Technical/grant authority
is outside the business permission catalog. Runtime credentials receive only select/insert/update
for these tables; the email Worker receives no role-table access.

Definition creation/change and role membership changes have separate typed V1 audit payloads,
including the selected permission set or member/role identity. Each accepted change commits
atomically with its history. Unchanged current-version commands do not add events. Existing
history payloads retain their original interpretation.

## Portal and contracts

Organization's Permissions area opens on Roles. A searchable role list leads to its permission
summary and assigned members. A responsive shadcn Base UI sheet edits the name, active flag
and searchable permission groups; its close/navigation guard protects unsaved edits. Member
selection uses the shared Base UI people picker, with configured-role filters and role badges. Several roles can be assigned independently.
Permission groups have portal headings and functional subgroups: Hiring Openings/review,
interviewers, criteria/defaults, Opening types and questions/exercises; Personnel profiles,
account links and People Partner responsibility. Search matches subgroup/portal names as well
as permission labels. This frontend taxonomy changes neither the server's stable keys nor grants.
Unknown future permissions remain available under an Other subgroup.
Direct grants remain in a secondary tab, showing contributing active roles alongside each member.
Their checkboxes describe direct grants, rather than pretending a checked/unchecked value is the
complete effective permission calculation.

The host composes role endpoints under the admitted canonical organization route. Writes require
CSRF plus the current role or membership version. Native .NET OpenAPI generates the typed
frontend client. Labels, permission names, errors and audit presentation use the frontend i18n
catalog; the backend stores stable identifiers and typed event payloads.

The current administration/candidate queries load complete organization-scoped sets. Search is
local; server paging/search, reusable role templates, nested roles, explicit denies, delegated
role administration and IdP group synchronization remain future work.

## Verification

PostgreSQL/HTTP integration checks exercise additive permissions, live revocation/deactivation,
permission catalog validation, distinct grant authority, tenant isolation, optimistic concurrency,
suspended members, typed history, audit rollback and CSRF. Personnel checks additionally prove
that HR responsibility grants no access and is independent of role naming. The isolated browser
journey exercises the role editor, self-assignment, HR assignment/removal, read-only authority,
revocation and mobile layouts. Executed counts live in the [foundation record](03-foundation-implementation.md#verification-and-next-slice).

Role identity is the organization-scoped immutable GUID, with a separate public slug; the name
is editable authored data and never a behavior selector. Permission keys are stable namespaced
catalog identifiers registered by their module, rather than magic role-name strings. Access's
shared active-assignment query now supplies both effective permission checks and member-role
discovery. The portal uses one helper to derive assigned active role badges from administration
results. No hardcoded HR/PM authorization-role enum is introduced.
