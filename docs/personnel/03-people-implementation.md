# First Personnel implementation

Delivered increment, 27 October 2026. This implements basic person profiles and explicit organization-wide Personnel permissions. [People behavior](02-people-and-relationships.md) owns the broader business direction; account linking, company relationships, HR assignments and onboarding remain subsequent slices.

## Observable workflow

1. An active business-grant administrator explicitly assigns **View people** or **Manage people** to an organization member, including themselves if appropriate. Manage includes viewing. Technical administration and grant authority alone provide no profile access.
2. A permitted person opens the separate Personnel portal, creates a person draft and edits its display name and optional contact email. A draft can be incomplete or contain a partial email address.
3. **Apply profile** validates the name/email and records the accepted profile. Later autosaves update a separate draft while preserving the last recorded profile until another explicit application.
4. Revoking the relevant grant or suspending membership denies new protected operations, including list/detail/history reads. A remaining View grant allows reading but not editing.

Contact email creates neither an application account nor a membership, invitation or Personnel/account link. A profile's Registered status describes its recorded data, not employment or admission status.

## Ownership and authorization

`Umbrine.Personnel.Contracts` owns profile inputs/results, typed history payloads and `IPeople`. The implementation owns its private rows, native context, mappings and migrations in the `personnel` schema. It references Access Contracts, without reading Access tables or referencing its implementation.

Personnel registers `personnel.people.view` and `personnel.people.manage`. Access persists explicit grants against existing organization memberships. The initial scope is the whole selected organization; there are no roles, per-person grants, inherited HR responsibilities or grant-authority delegation screens in this increment. These narrow predicates do not select a general authorization engine for future modules.

Every Personnel operation checks the current active membership and permission through Access Contracts. Grant changes require active membership plus `CanManageBusinessGrants`, independently of `CanAdminister`. New grants require an active target membership; existing grants can be revoked after suspension. Removed grants retain their row/version, and stale changes conflict. Grant changes and typed audit entries commit together; permission checks read current storage rather than cached identity claims.

Personnel uses Gloaming's `HasTenantOwnership`, its named query filter and both native save guards. History has its own tenant filter and permission check. Composite person keys and tenant-scoped slug indexes preserve isolation even for equal IDs in different organizations. PostgreSQL RLS is not selected here; raw SQL/bulk operations remain an explicit privileged boundary. The implementation tests the supported native paths rather than claiming database enforcement for arbitrary SQL.

## Profiles, addresses and history

The small profile currently contains display name and optional contact email. Draft and last recorded values share one versioned person aggregate. Storage-size limits apply to draft saves; semantic validation applies when the profile is applied. Null for a non-null HTTP field is malformed input and receives native HTTP 400. Empty draft text is valid; an incomplete application receives 422. Stale versions receive 409 without overwriting another accepted change.

Public person addresses use a stable generated slug, with a readable name stem when available and a random suffix. Blank drafts receive a `person-` address. Changing profile text leaves that address unchanged. Internal GUIDs remain stable identities and are not accepted as person addresses. Editable person slugs/aliases are future work.

Create, changed draft saves and profile applications retain attributable, typed/versioned snapshots in `personnel.history`, atomically with the profile. Repeated unchanged actions add no accepted-change event. History reads show the latest 100 entries; broader history paging and people-list paging remain future work. Organization administration sees grant history, not Personnel profile payloads.

## Hosts and frontend

The customer Server composes Personnel endpoints under the existing admitted, canonical organization route. The module supplies behavior; the host supplies HTTP, CSRF and error adaptation. One customer backend serves the separate Organization and Personnel portals. `@umbrine/api-client` owns the generated OpenAPI types and shared transport; application routes, business queries and query-client instances remain app-owned. `@umbrine/auth` shares session hooks/context; `@umbrine/app-shell/customer` shares the customer welcome/session shell. Shared UI owns error presentation and theme tokens.

The editor debounces autosave by 700 milliseconds and permits one save at a time. New typing during a request is retained for a subsequent save. Explicit application waits until the draft is saved. Failed saves preserve local input; conflicts require a deliberate refresh, with unsaved input copied first. Navigation warns while local work is unsaved. Refreshed server snapshots replace editor state only when no local work needs preservation.

The finite Migrator explicitly composes both module setups. Generic login creation remains host
infrastructure; modules own schema/table grants. Both contexts use the customer Server's single
`umbrine_customer` credential. It can read/insert/update people and read/append Personnel history;
it also serves the selected Access module, without schema alteration or history rewrite/delete
privileges. The invitation Worker retains its own restricted credential and no Personnel access.
The [foundation guide](../architecture/03-foundation-implementation.md#identity-admission-and-accountable-writes)
explains this host-level credential choice.

Both AppHosts include `personnel-portal`, with its own HTTPS endpoint. Keycloak allows the exact sign-in/logout callbacks for both portals. Multi-valued logout URIs use Keycloak's native delimiter ([configuration reader](https://github.com/keycloak/keycloak/blob/26.4.0/services/src/main/java/org/keycloak/protocol/oidc/AbstractClientConfigWrapper.java), [delimiter definition](https://github.com/keycloak/keycloak/blob/26.4.0/server-spi-private/src/main/java/org/keycloak/models/Constants.java)). Existing persisted realms need the [additional callbacks](../../orchestration/README.md#personnel-portal) without resetting accounts.

## Verification

PostgreSQL/HTTP tests cover explicit grants, read-only authority, revocation in an existing scope, suspension, drafts/applications, stale versions, profile/grant audit rollback, equal-ID tenant isolation, sync/async ownership guards, restricted credentials, CSRF and canonical aliases. Architecture checks include both modules and prohibit peer implementation dependencies. The isolated browser journey covers real second-portal sign-in/logout, invited membership, grant administration, delayed autosave, profile application and read-only/revoked access. The [foundation record](../architecture/03-foundation-implementation.md#verification-and-next-slice) owns current executed check counts.
