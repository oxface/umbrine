# Personnel profile and responsibility implementation

Personnel supplies basic profiles, explicit account links, responsible-HR assignments and
organization-scoped permissions. [People behavior](02-people-and-relationships.md) owns broader
company relationships. [Onboarding/offboarding](02-onboarding-and-offboarding.md) and
[probation](03-probation-implementation.md) have separate implemented workflows and acceptance.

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

Personnel uses Gloaming's `HasTenantOwnership`, its named query filter and both native save guards. History has its own tenant filter and permission check. Composite person keys and tenant-scoped slug indexes preserve isolation even for equal IDs in different organizations. PostgreSQL RLS is accepted for this context before v1 ([ADR 0013](../architecture/adr/0013-row-level-security-for-module-contexts.md)) but not yet enforced; until then raw SQL/bulk operations remain an explicit privileged boundary. The implementation tests the supported native paths rather than claiming database enforcement for arbitrary SQL.

## Profiles, addresses and history

The small profile currently contains display name and optional contact email. Draft and last recorded values share one versioned person aggregate. Storage-size limits apply to draft saves; semantic validation applies when the profile is applied. Null for a non-null HTTP field is malformed input and receives native HTTP 400. Empty draft text is valid; an incomplete application receives 422. Stale versions receive 409 without overwriting another accepted change.

Public person addresses use a stable generated slug, with a readable name stem when available and a random suffix. Blank drafts receive a `person-` address. Changing profile text leaves that address unchanged. Internal GUIDs remain stable identities and are not accepted as person addresses. Editable person slugs/aliases are future work.

Create, changed draft saves and profile applications retain attributable, typed/versioned snapshots in `personnel.history`, atomically with the profile. Repeated unchanged actions add no accepted-change event. History reads show the latest 100 entries; broader history paging and server-side people-list paging remain future work. The People UI
now paginates the complete returned list in the browser; it does not bound the API query or payload. Organization administration sees grant history, not Personnel profile payloads.

## Verified employment corrections

[Correction behavior](02-onboarding-and-offboarding.md#correcting-verified-employment) owns eligibility
and recovery. `IPersonEmployment` exposes distinct proposal, confirmation and withdrawal operations.
Personnel owns the employment periods, correction rows and typed append-only history in its
`personnel` schema. The migration keeps existing periods intact. The first approved correction
retains the initial verified values on the period for import and single-record replay. A partial
unique index permits one pending proposal per period. The customer database role can record
proposals and update their resolution columns. It has insert-only access for history writes.

The Personnel application transaction commits the correction, period changes and history together.
Confirmation locks the person alongside departure and probation writes, shares the lock used by
checklist creation and anchor changes, and rechecks both the reviewed snapshot and downstream case
eligibility. The retained proposal ID and exact inputs handle replay. History records stable actor IDs
through the existing audit facility. Evidence and reasons are redacted on reads for Personnel viewers
outside the correction authority. Hiring and Growth retain their own records and transaction owners.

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

Personnel stores a nullable `LinkedUserId` on its versioned person aggregate. The `Init`
migration creates this column without inferring links, plus a database unique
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

Separation-of-duties checks identify the subject from that history, not only from the mutable
`LinkedUserId`. `PeopleQueries` treats the current link and every account named by a
`person.account-linked` entry as the person. The customer database role can only insert and
select `personnel.history`, so an unlink cannot erase the association. The same predicate refuses
the subject as a correction proposer or approver, hides correction evidence from them, and
excludes them from employment-end recording, departure details, onboarding and offboarding
coordination, the probation HR subject list, HR case reads and decisions, HR probation notices
and probation mentor, consolidator or approver assignments. Self-service features keep using
the current link, so a former account loses the employee view without gaining HR authority.

The same predicate refuses a subject account as a leave approver: request validation rejects it
(`personnel.absence.approvers-invalid`), approver options and project-manager suggestions omit it,
`DecideLeaveAsync` refuses it and pending approval work is not projected to it. Other modules use
the contracts. `IPersonnelResponsibilities` never reports an account as responsible HR for a person
it is or was linked to, so every consumer of the HR assignment inherits the rule.
`IPersonnelDirectory.ListSubjectPersonIdsAsync` exposes the predicate as the people an account is
or was linked to. Growth uses it for performance review roles, mentors and roadmap assessors, and
Time Reporting for time and overtime approval and for counting pending leave at month closure.

Consumers that bind delegated authority to an account admission ask the Personnel directory when
that binding became unavailable. The directory reads the full link history: the bound account is
the one linked when the consumer confirmed the admission, and the binding is available only while
that account is linked and has no effective suspension since then. It returns the start of the
current unavailable episode, so links to other accounts never redate it.

## Dated job-profile storage

Dated job-profile assignments use relational child rows owned by the person's tenant-scoped key.
Each row retains its assignment ID, insertion position, exact published profile reference and name,
job context and inclusive effective dates. Reads project public contracts from these rows; the
business directory filters effective dates in SQL. Assigning or ending a role shares the person's
optimistic version and atomic typed audit. Personnel's `Init` migration creates this relational
model directly; retained history remains a versioned document.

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
`Init` migration creates the column with an empty default of no assignments. Profile, account-link
and HR changes share one optimistic aggregate version; accepted assignment/removal changes and
their typed V1 history snapshots commit together. Current-version no-ops create no history event.

The UI shows assigned HR as shared list items. An explicit assignment action opens a bounded
side panel and loads its eligible candidates; searching does not apply an assignment. The form
uses the shared shadcn Base UI people picker to search unassigned active members.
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

The editor waits for draft persistence and prevents overlapping profile/account/HR commands. Conflicts preserve
the current view and offer an explicit refresh; they never overwrite a newer aggregate version.
Suspension retains responsibility and history, shows the member as unavailable, and prevents a
new assignment. A coordinator can remove a retained inactive assignment. Role or permission
revocation is enforced on the next protected operation, without token renewal.

Growth uses the narrow `IPersonnelResponsibilities` contract to check assigned-HR authority for
[native PPR](../growth/03-performance-reviews-implementation.md#authority-and-visibility). Personnel
retains responsibility ownership; review preparation/initiation needs its separate Growth permissions.
Onboarding and offboarding coordination use the same assignment with their own process
permissions ([specification](02-onboarding-and-offboarding.md)). PIP initiation remains
[deferred](02-performance-improvement.md) owning-process work.

## Hosts and frontend

The customer Server composes Personnel endpoints under the existing admitted, canonical organization route. The module supplies behavior; the host supplies HTTP, CSRF and error adaptation. One customer backend serves the separate Organization and Personnel portals. `@umbrine/api-client` owns the generated OpenAPI types and shared transport; application routes, business queries and query-client instances remain app-owned. `@umbrine/auth` shares session hooks/context; `@umbrine/app-shell/customer` shares the customer welcome/session shell. Shared UI owns error presentation and theme tokens.

### People collection

The People collection uses the current summary fields: person name, profile state (Draft/Registered) and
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
versioned localStorage per account and organization ID. The collection waits for the organization
directory before mounting, so pending requests cannot create a temporary address-based preference
scope. An unresolved alias/directory match then falls back to the organization address. The
workspace remounts when this scope changes.
The browser value is validated; unknown fields and invalid sizes/filters are ignored, the name
column stays visible, and storage failures fall back to visit-only state. Free-text name search,
record payloads, selected record IDs and edit buffers are not stored as preferences. Active
criteria stay visible even if their controls are unpinned. Hiding the sorted field restores name
ordering. Preferences control presentation and never grant access; a failed/revoked list request
hides previously cached results and shows an error/retry state.

Each row/card has an explicit right-edge Open link in addition to its person name. Both are
ordinary links to the same profile and preserve normal browser navigation. Accessible link labels
include the person name.

Visible copy, column/status labels, audit descriptions, save states and confirmations now use
the typed frontend [i18n runtime](../architecture/03-ui-and-calendar.md#language-contracts).
Preference/filter IDs and API status codes remain language-independent.

Profile and History tabs reuse the common record UI; typed person-event adapters feed the shared audit timeline. A compact save-status indicator distinguishes draft persistence from profile application. The draft hook remains mounted above tab panels.

The editor debounces autosave by 700 milliseconds and permits one save at a time. New typing during a request is retained for a subsequent save. Explicit application waits until the draft is saved. Failed saves preserve local input; conflicts require a deliberate refresh, with unsaved input copied first. Navigation warns while local work is unsaved. Refreshed server snapshots replace editor state only when no local work needs preservation.

Active checklist reassignment binds the coordinator's selection to the case version and activity
assignee that were current when the activity was chosen, and submits that reviewed version.
Joining-date, last-day and deadline-override edits likewise bind the typed date to the case
version and date that were current when the edit began or its activity was chosen. When a refresh
or a `409` conflict brings a newer case, the panel keeps the input, shows the reviewed, current and
proposed values in `ChecklistChangeReview`, and blocks saving until the coordinator continues
explicitly. Only that confirmation rebases the input onto the current version; the server's exact
case-version check refuses any older write. **Apply proposed deadlines** submits the version of
the proposal set displayed when it is selected.

The finite Migrator explicitly composes both module setups. Generic login creation remains host
infrastructure; modules own schema/table grants. Both contexts use the customer Server's single
`umbrine_customer` credential. It can read/insert/update people and read/append Personnel history;
it also serves the selected Access module, without schema alteration or history rewrite/delete
privileges. The invitation Worker retains its own restricted credential and no Personnel access.
The [foundation guide](../architecture/implementation/03-foundation-implementation.md#identity-admission-and-accountable-writes)
explains this host-level credential choice.

Both AppHosts include `personnel-portal`, with its own HTTPS endpoint. Keycloak allows the exact sign-in/logout callbacks for both portals. Multi-valued logout URIs use Keycloak's native delimiter ([configuration reader](https://github.com/keycloak/keycloak/blob/26.4.0/services/src/main/java/org/keycloak/protocol/oidc/AbstractClientConfigWrapper.java), [delimiter definition](https://github.com/keycloak/keycloak/blob/26.4.0/server-spi-private/src/main/java/org/keycloak/models/Constants.java)). Existing persisted realms need the [additional callbacks](../../orchestration/README.md#personnel-portal) without resetting accounts.
