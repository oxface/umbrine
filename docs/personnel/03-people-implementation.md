# First Personnel implementation

Delivered increment, 27 October 2026. This implements basic person profiles and explicit organization-wide Personnel permissions. [People behavior](02-people-and-relationships.md) owns the broader business direction. Explicit manual account linking and responsible-HR assignments were added on 28 October 2026; company relationships and onboarding remain subsequent slices.

## Observable workflow

1. An active business-grant administrator explicitly assigns **View people** or **Manage people** to an organization member, including themselves if appropriate. Manage includes viewing. Technical administration and grant authority alone provide no profile access.
2. A permitted person opens the separate Personnel portal, creates a person draft and edits its display name and optional contact email. A draft can be incomplete or contain a partial email address.
3. **Apply profile** validates the name/email and records the accepted profile. Later autosaves update a separate draft while preserving the last recorded profile until another explicit application.
4. Revoking the relevant grant or suspending membership denies new protected operations, including list/detail/history reads. A remaining View grant allows reading but not editing.

Contact email creates neither an application account nor a membership, invitation or Personnel/account link. A profile's Registered status describes its recorded data, not employment or admission status.

## Ownership and authorization

`Umbrine.Personnel.Contracts` owns profile inputs/results, typed history payloads and `IPeople`. The implementation owns its private rows, native context, mappings and migrations in the `personnel` schema. It references Access Contracts, without reading Access tables or referencing its implementation.

Personnel registers `personnel.people.view`, `personnel.people.manage` and the separate
`personnel.people.link-accounts` and `personnel.people.assign-hr` permissions. Access supplies effective permissions through [organization-defined roles and direct grants](../architecture/implementation/03-business-roles.md). The initial permission scope is the whole selected organization; per-person access policies and grant-authority delegation screens remain future work. HR assignments are recorded separately and do not grant access. These narrow predicates do not select a general authorization engine for future modules.

Every Personnel operation checks the current active membership and permission through Access Contracts. Grant changes require active membership plus `CanManageBusinessGrants`, independently of `CanAdminister`. New grants require an active target membership; existing grants can be revoked after suspension. Removed grants retain their row/version, and stale changes conflict. Grant changes and typed audit entries commit together; permission checks read current storage rather than cached identity claims.

Personnel uses Gloaming's `HasTenantOwnership`, its named query filter and both native save guards. History has its own tenant filter and permission check. Composite person keys and tenant-scoped slug indexes preserve isolation even for equal IDs in different organizations. PostgreSQL RLS is not selected here; raw SQL/bulk operations remain an explicit privileged boundary. The implementation tests the supported native paths rather than claiming database enforcement for arbitrary SQL.

## Profiles, addresses and history

The small profile currently contains display name and optional contact email. Draft and last recorded values share one versioned person aggregate. Storage-size limits apply to draft saves; semantic validation applies when the profile is applied. Null for a non-null HTTP field is malformed input and receives native HTTP 400. Empty draft text is valid; an incomplete application receives 422. Stale versions receive 409 without overwriting another accepted change.

Public person addresses use a stable generated slug, with a readable name stem when available and a random suffix. Blank drafts receive a `person-` address. Changing profile text leaves that address unchanged. Internal GUIDs remain stable identities and are not accepted as person addresses. Editable person slugs/aliases are future work.

Create, changed draft saves and profile applications retain attributable, typed/versioned snapshots in `personnel.history`, atomically with the profile. Repeated unchanged actions add no accepted-change event. History reads show the latest 100 entries; broader history paging and server-side people-list paging remain future work. The People UI
now paginates the complete returned list in the browser; it does not bound the API query or payload. Organization administration sees grant history, not Personnel profile payloads.

## Explicit Personnel/account linking

The [business association rules](02-people-and-relationships.md#explicit-account-association)
own authority, cardinality and lifecycle. The Application account tab shows the current link
and current membership availability; readers without linking authority see no link commands
or candidate directory. Link-capable readers search and select available members in one shared Base UI combobox,
then explicitly confirm the association. Filtering is immediate over the loaded candidate list;
there is no per-keystroke network search or artificial debounce. A retry action appears only
after a loading failure; the ordinary flow has no reload button. Unlinking requires a 1–500 character reason. The UI uses shared shadcn Base UI
controls and frontend translations. A confirmation captures the operation, account and aggregate
version, so later refreshes cannot silently retarget an accepted action.

Access supplies `IOrganizationMemberDirectory`, an admitted-organization contract exposing
account IDs, display names and membership activity. Its active-member role projection adds
assigned active business role IDs/names, without permission sets or administrative flags.
It has no global account search, contact-email claims or technical grants. Personnel checks View/Manage plus LinkAccounts before listing candidates
or changing a link. The module reads no Access tables. Linking grants no self-service or other
permissions; future person-scoped authorization must apply its own current access rules.

Personnel stores a nullable `LinkedUserId` on its versioned person aggregate. The `AccountLinks`
migration adds this column without inferring links for existing records, plus a database unique
index on `(OrganizationId, LinkedUserId)`. PostgreSQL permits several nulls while preventing two
records from claiming one account in the same organization, including concurrent claims. No
cross-module foreign key or shared write transaction is introduced. Membership is checked at
operation time; a subsequent suspension preserves the link and continues to deny admission.

The host exposes a permission-checked candidate GET, an account PUT and an explicit unlink POST.
Writes require CSRF and expected aggregate version. Already-linked candidates are excluded;
stale writes and conflicting claims return 409, invalid/unavailable members and unlink reasons
return 422. Replacing a current link directly is refused. Identical current-version operations
add no history event. Draft saves and account changes share the aggregate version; the UI waits
for draft persistence before changing the association and disables editing during that command.

Typed V1 link/unlink payloads retain the account ID, display name at the decision, resulting
version, actor/time and unlink reason. They commit atomically with the person change. Earlier
profile/history payloads remain readable. Live account names and membership activity in the
profile are resolved through Access; they do not rewrite past audit snapshots.

## Responsible-HR assignments

The Responsible HR tab supports several active organization members per person, including
pre-account drafts. The assignees do not need their own linked Personnel record, and eligibility
does not depend on a role name. Current View/Manage plus the separate Assign HR permission
is required to list candidates or change responsibility. Having Manage alone is insufficient.
Readers without assignment authority can inspect existing assignments but see no edit controls
or candidate directory. Assignment alone grants no business permission.

Personnel owns the assigned account IDs on the versioned person aggregate as a PostgreSQL
`uuid[]`; Access owns the live member names and activity. This small relationship set needs no
cross-module foreign key, shared write transaction or copy of Access membership state. The
`ResponsibleHr` migration initializes existing records with no assignments. Profile, account-link
and HR changes share one optimistic aggregate version; accepted assignment/removal changes and
their typed V1 history snapshots commit together. Current-version no-ops create no history event.

The UI uses the shared shadcn Base UI people picker to search unassigned active members.
Its role filter accepts any configured active role, and Connected to me narrows to recorded HR
relationships. Suggestions identify the caller's own responsible HR and colleagues sharing HR
responsibility; a separate label identifies employees the caller supports. These hints come from
Personnel records in the current organization, without inferring connections from role names.
Account-link candidates show the same role/relationship context but are not recommended as
identity matches. Both entry points enforce their existing separate permissions; no new grant
or mandatory HR role is introduced. Filter/search changes clear a pending choice, and role or
relationship changes refresh after the next candidate read. Local mutations invalidate both
candidate caches. There is no database migration for these derived hints.

The shared picker filters the complete returned eligible set, displays role badges and factual
relationship labels, orders HR suggestions first and permits explicit alternative selection.
Names, role labels and relationship descriptions are searchable. Unknown or unavailable role
filters fall back to All roles. This is local filtering over an organization-scoped response;
server search/paging and project/mentor relationships remain future owning-module work.

It waits
for draft persistence and prevents overlapping profile/account/HR commands. Conflicts preserve
the current view and offer an explicit refresh; they never overwrite a newer aggregate version.
Suspension retains responsibility and history, shows the member as unavailable, and prevents a
new assignment. A coordinator can remove a retained inactive assignment. Role or permission
revocation is enforced on the next protected operation, without token renewal.

Review/onboarding/PIP start permissions and their employee-specific HR predicates belong to
those future process implementations. This slice does not implement process initiation or a
substitute authorization engine.

## Hosts and frontend

The customer Server composes Personnel endpoints under the existing admitted, canonical organization route. The module supplies behavior; the host supplies HTTP, CSRF and error adaptation. One customer backend serves the separate Organization and Personnel portals. `@umbrine/api-client` owns the generated OpenAPI types and shared transport; application routes, business queries and query-client instances remain app-owned. `@umbrine/auth` shares session hooks/context; `@umbrine/app-shell/customer` shares the customer welcome/session shell. Shared UI owns error presentation and theme tokens.

### People collection

On 28 October 2026 the operations-table layout became the production People collection.
It uses only the current summary fields: person name, profile state (Draft/Registered) and
unapplied draft changes. Search matches the displayed name, including the untitled fallback;
state and changes filters combine. No people-list email, employment status, department or HR
assignment is inferred from the prototype fixtures. Create remains an explicit Manage-only
command; there are no simulated batch/import commands or selection checkboxes in production.

`PeopleList` and its hook own typed filters, column definitions, name links and deterministic
sorting with name/ID tie-breakers. `@umbrine/ui` owns TanStack Table 9.3.1 feature composition,
responsive table/card results, accessible settings sheets, column controls, selects and paging.
Sortable desktop headers and the mobile Sort picker update the same state. Query/search/sort
and size changes reset paging; changing data clamps a page that no longer exists. All filtering
and sorting happen before pagination over the complete authorized response, not one visible page.
The initial page sizes are 10/25/50, defaulting to 25. This does not implement backend paging.

Columns/order, pinned filter controls, typed filter values, sorting and page size are stored in
versioned localStorage per account and organization ID. An unresolved alias/directory match
falls back to the organization address. The workspace remounts when this scope changes.
The browser value is validated; unknown fields and invalid sizes/filters are ignored, the name
column stays visible, and storage failures fall back to visit-only state. Free-text name search,
record payloads, selected record IDs and edit buffers are not stored as preferences. Active
criteria stay visible even if their controls are unpinned. Hiding the sorted field restores name
ordering. Preferences control presentation and never grant access; a failed/revoked list request
hides previously cached results and shows an error/retry state.

The retired synthetic A/B/C lab has been removed from application code, query switches and
launch commands. The [research note](../architecture/research/03-list-workspaces-research.md#comparison-verdict)
retains the comparison/verdict. Each production row/card now has an explicit right-edge Open
link in addition to its person name. Both are ordinary links to the same profile and preserve
normal browser navigation. Accessible link labels include the person name.

Visible copy, column/status labels, audit descriptions, save states and confirmations now use
the typed frontend [i18n runtime](../architecture/03-ui-and-calendar.md#language-contracts).
Preference/filter IDs and API status codes remain language-independent.

Profile and History tabs reuse the common record UI; typed person-event adapters feed the shared audit timeline. A compact save-status indicator distinguishes draft persistence from profile application. The draft hook remains mounted above tab panels.

The editor debounces autosave by 700 milliseconds and permits one save at a time. New typing during a request is retained for a subsequent save. Explicit application waits until the draft is saved. Failed saves preserve local input; conflicts require a deliberate refresh, with unsaved input copied first. Navigation warns while local work is unsaved. Refreshed server snapshots replace editor state only when no local work needs preservation.

The finite Migrator explicitly composes both module setups. Generic login creation remains host
infrastructure; modules own schema/table grants. Both contexts use the customer Server's single
`umbrine_customer` credential. It can read/insert/update people and read/append Personnel history;
it also serves the selected Access module, without schema alteration or history rewrite/delete
privileges. The invitation Worker retains its own restricted credential and no Personnel access.
The [foundation guide](../architecture/implementation/03-foundation-implementation.md#identity-admission-and-accountable-writes)
explains this host-level credential choice.

Both AppHosts include `personnel-portal`, with its own HTTPS endpoint. Keycloak allows the exact sign-in/logout callbacks for both portals. Multi-valued logout URIs use Keycloak's native delimiter ([configuration reader](https://github.com/keycloak/keycloak/blob/26.4.0/services/src/main/java/org/keycloak/protocol/oidc/AbstractClientConfigWrapper.java), [delimiter definition](https://github.com/keycloak/keycloak/blob/26.4.0/server-spi-private/src/main/java/org/keycloak/models/Constants.java)). Existing persisted realms need the [additional callbacks](../../orchestration/README.md#personnel-portal) without resetting accounts.

## Verification

The People collection browser journey additionally covers complete-result searching/filtering,
header/mobile sorting, pagination resets, column visibility/order, filter pinning, reloads,
record navigation, corrupt/unavailable browser storage and mobile sheets/cards.

The account-link slice adds eight PostgreSQL/HTTP tests for separate authority and revocation,
non-administrator coordination, explicit association without email inference, one-to-one claims
and concurrency, stale writes, tenant isolation, inactive members, independent multi-organization
associations, audit-failure rollback for linking/unlinking and CSRF/HTTP enforcement. Its isolated
browser journey exercises manual confirmation/cancellation, separate grants, conflict responses,
retained associations after suspension, required correction reasons and mobile presentation.

The role/responsible-HR slice adds twelve PostgreSQL/HTTP cases for multiple permission
sources, live revocation, role/catalog boundaries, separate grant/assignment authority,
concurrency and tenant isolation, retained inactive relationships, audit rollback and CSRF.
Its isolated browser journey covers role editing/member assignment, several portal transitions,
HR assignment/removal, read-only authority and revocation, with mobile captures.

The contextual-picker follow-up adds three PostgreSQL cases for actual relationship composition,
active role labels, tenant boundaries, live removals and the distinction between suggestions,
identity and authority. Its browser journey proves configured-role and Connected to me filtering,
visible relationship reasons, clear selection on filter changes and mobile presentation. Existing
account-link keyboard, clear and typed-query behavior remains covered by its original journey.

PostgreSQL/HTTP tests cover explicit grants, read-only authority, revocation in an existing scope, suspension, drafts/applications, stale versions, profile/grant audit rollback, equal-ID tenant isolation, sync/async ownership guards, restricted credentials, CSRF and canonical aliases. Architecture checks include both modules and prohibit peer implementation dependencies. The isolated browser journey covers real second-portal sign-in/logout, invited membership, grant administration, delayed autosave, profile application and read-only/revoked access. The [foundation record](../architecture/implementation/03-foundation-implementation.md#verification-and-next-slice) owns current executed check counts.
