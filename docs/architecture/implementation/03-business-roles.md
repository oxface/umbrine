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

## Effective authorization decisions

Access resolves direct and active-role contributions together for an admitted active member. Hiring
uses one effective permission snapshot for each combined authorization decision. Snapshots are not
cached between operations: a later write or post-inference admission rechecks current grants.
Candidate-case authority includes candidate visibility and Opening visibility (view, maintain or review),
plus the case operation's grant; ownership/view-all remains a separate resource check. Organizer
management uses those same prerequisites while retained interview read access keeps its explicit
session admission. Hiring action affordances apply these grant prerequisites and fail closed after
a permission-query refusal; every backend operation still enforces its own authority.
