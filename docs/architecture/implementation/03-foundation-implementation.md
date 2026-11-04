# First foundation implementation

Implementation record, started 26 October 2026. This is a bounded runnable foundation slice,
not completion of the [v1 foundation acceptance map](../../platform/02-foundation-acceptance.md)
or the [release scope](../../release-scope.md).

## Delivered boundary

The Organization application can sign in/register through native OIDC, list admitted
organizations, create an organization, update its name and public slug, inspect memberships/history,
email/revoke personal invitations, accept them with trusted recipient proof, and suspend a
membership. A global account can exist without an organization or Personnel record.
Suspension blocks subsequent access to that organization while preserving the global account
and other active memberships. Local self-suspension is currently possible; last-administrator
and recovery policy remains an [open product question](../../platform/02-organizations-and-access.md#open-questions).

The first backend module is **Access**. It owns the pre-admission global account/external
identity registry, organization registry, memberships and invitations. The Organization application presents
these operations; future organization structure/configuration need not share this backend
module. No Personnel record is synthesized during sign-in or invitation acceptance. The [invitation increment](03-invitations-implementation.md) records its bounded lifecycle, recipient proof and delivery limits.

| Project | Responsibility |
| --- | --- |
| `src/Modules/Access/Umbrine.Access.Contracts` | Public operation contracts and results, with no HTTP/persistence dependency |
| `src/Modules/Personnel/Umbrine.Personnel`, `.Contracts` | Tenant-owned people/drafts/history and explicit module contracts |
| `apps/hiring` | Separate Hiring criterion library/editor with manual/assisted authoring |
| `packages/assistant` | Shared assistant conversation, instruction and proposal-review presentation |
| `src/Modules/Hiring/Umbrine.Hiring`, `.Contracts` | Organization-owned criterion/revision library, private native MAF authoring conversations and audit |
| `src/Umbrine.Contracts` | Shared pagination request/result contracts |
| `apps/personnel` | Separate Personnel portal with draft autosave and profile application |
| `packages/auth` | Shared customer session loading and account context; query/cache instances belong to each portal |
| `packages/api-client` | Shared generated OpenAPI types and transport for both customer portals |
| `src/Modules/Access/Umbrine.Access` | Admission, account mapping, organization operations, owned `access` schema and migrations |
| `src/Umbrine.Server` | Customer HTTP/BFF composition, native cookie/OIDC, actor/tenant establishment, CSRF, native OpenAPI and health |
| `src/Umbrine.Worker` | Outbox dispatch and SMTP delivery under a separate restricted credential |
| `src/Umbrine.Hosting` | Shared native Data Protection and SMTP host adapters |
| `src/Umbrine.Migrator` | Finite schema migration and explicit local/runtime-role provisioning; no HTTP service |
| `src/Umbrine.ServiceDefaults` | Shared telemetry and health composition |
| `orchestration/local`, `orchestration/e2e`, `orchestration/shared` | SDK-style development and browser-test AppHost projects in the solution, npm-local Aspire CLI, shared orchestration class library |
| `apps/organization` | React Organization views, business query/mutation hooks and route composition |
| `packages/ui` | Shared shadcn Base UI controls and Tailwind theme/source scanning, consumed through pnpm source exports |
| `packages/app-shell` | Private pnpm shell package: generic presentation slots plus shared customer welcome/session composition; application routes and business state remain local |

Source is compiled as package consumers of Gloaming, without sibling source project references.
Invitation delivery now uses a separate Worker and the Access transactional outbox. Kafka enters
when broker/event-stream integration is needed; direct SMTP delivery does not require it. The separate Operator host remains future
work under the accepted [host boundary](../adr/0005-separate-operator-host.md).

## Identity, admission and accountable writes

Native ASP.NET Core validates OIDC and issues an encrypted secure HttpOnly cookie. Access
maps the validated issuer and subject to a global user ID, without email-based identity linking.
Only the ID token is retained in the encrypted authentication ticket for native RP-initiated
logout; access and refresh tokens are not retained. The SPA receives a user summary and CSRF
request token, and mutations require the native matching antiforgery cookie/token pair.

Tenancy is selected by the `/api/organizations/{organizationSlug}` route, not an organization
claim from the identity token or a sticky selected-organization cookie. Gloaming reads the
route candidate after authentication and application-user establishment. `OrganizationTenantResolver`
resolves an admitted public address to its immutable internal organization ID before establishing
a request-scoped tenant. Gloaming's `TenantId` is opaque; the resolver continues to supply the
internal GUID, independently of the public slug. [Address resolution](#organization-address-resolution)
owns canonical slugs and retained aliases. Internal IDs are not accepted as public addresses.
Global account/organization-list/create operations explicitly allow a
tenantless context. Each Access protected operation rechecks membership and any required technical
authority; an org ID in a URL does not authorize access.

Gloaming's HTTP actor establishment precedes tenant admission. Selected-organization routes
require active membership, and Access independently checks current actor, selected organization,
active membership and technical administrator authority on its protected operations. Organization
selection queries the current user's active memberships before returning names or IDs. Technical
administration and authority to manage future business grants are separate stored facts; neither
is a grant to private Personnel/Hiring/Growth data. Explicit organization-wide Personnel view/manage grants are now implemented, with separate grant authority. Delegation/removal of grant authority and finer resource scopes remain later work; see [Personnel](../../personnel/03-people-implementation.md).

Access is a global registry needed before an organization is admitted. Its context deliberately
uses explicit organization/user predicates rather than a tenant filter or PostgreSQL RLS. This
does not change the intended ownership/isolation approach for future tenant business modules.

Organization creation commits the organization, creator membership and two audit entries in
one PostgreSQL transaction. Name/address changes and suspension persist attributable accepted-change history in
the same transaction. Membership history includes active/admin/grant-authority state. Organization and
membership versions reject stale changes; rejected writes do not append accepted-change audit.
History reads currently show the latest 100 organization entries; pagination is future work.

The finite Migrator coordinates explicit module-owned setup through `AccessDatabaseSetup` and
`PersonnelDatabaseSetup`. Its infrastructure helper creates/updates the customer and worker
logins when `Runtime:CustomerPassword` and `Runtime:AccessWorkerPassword` are supplied;
modules apply their own migrations and schema/table grants. Without those options,
credentials/grants must be provisioned externally. Shared Azurite setup remains host infrastructure.

The Server receives one complete `ConnectionStrings:Customer` value for `umbrine_customer`.
Both modules retain their own contexts, schema ownership and migrations; there is one native
`Aspire.Npgsql` connectivity/readiness registration. Orchestration composes complete password-bearing
connection expressions, so neither Server nor Worker reconstructs credentials. Native Aspire
secret handling still applies. Module registration owns EF and migration-history configuration.

The Migrator receives the setup credential. The customer runtime can use the selected Access
and Personnel business tables, with append/read history grants. It cannot alter schemas,
update/delete history, dispatch queued work or rewrite/delete address claims. The Worker keeps
its separate `umbrine_access_worker` credential, with outbox select/update and invitation read
access and no Personnel access. The [delivery implementation](03-invitations-implementation.md#transactional-email-delivery)
owns its full boundary. Cloud storage/identity and production provisioning remain deployment work.

Using a credential per module within one trusted Server did not provide a process security
boundary and duplicated secrets, connection reconstruction and health checks. One restricted
credential per host keeps the meaningful setup/runtime/worker separation. Module isolation
still relies on explicit contracts, owned persistence, tenant filters/save guards and permission
checks; the customer login deliberately spans both selected schemas. Existing local databases
may retain previously provisioned module logins; this composition no longer supplies them to
Server or uses them for runtime operations.

Data Protection uses the `customer-keys/key-ring.xml` blob in persistent Azurite locally.
The customer application's replicas must share one keyring and application discriminator.
Production uses `DataProtection:BlobUri` with managed identity, in storage isolated from local,
test and other environments. The future Operator host must use its own keyring and application
name. Only test hosts and native build-time OpenAPI use ephemeral keys. Production key wrapping,
storage permissions and provisioning remain deployment work.

## Organization address resolution

Access owns organization slugs and their historical address claims. Slugs contain 1–63 ASCII
lowercase letters/numbers separated by single hyphens. Input is trimmed and lowercased;
`new`, `create` and `settings` are reserved. Creation derives a slug
from the display name, removing accents where possible and falling back to `organization`.
Concurrent or historical claims cause bounded retries with a random suffix. Display names
remain unrestricted by this address vocabulary and can be changed independently.

`PUT /api/organizations/{organizationSlug}/slug` requires active technical administration,
CSRF and the current organization version. Address claims are unique across organizations,
including historical aliases; an organization may restore its own alias. Canonical changes,
new claims and attributable before/after history commit atomically. Database uniqueness and
optimistic concurrency reject conflicting edits without leaving claims or accepted-change history.
Runtime credentials can read/insert claims, but cannot rewrite/delete them.

The HTTP resolver joins the candidate address to the current user's active membership before
returning the immutable ID and canonical slug. The endpoint filter then redirects aliases and case
variations to the current slug, preserving endpoint suffix and query.
Redirects use temporary HTTP 307 with `Cache-Control: no-store`, preserving write methods/bodies
and avoiding permanently cached loops when an old address becomes current again. Canonical
mutations still enforce native antiforgery checks. Unauthorized addresses reveal no redirect.
The frontend replaces an alias browser route with the canonical slug returned by the admitted API.

The module-owned migration creates the slug column and address table without old-data backfill.
This pre-release change assumes an empty organization registry when upgrading from the earlier
schema; disposable pre-slug organization data must be removed or reset before applying it. There
is no GUID-link compatibility path. [The ADR](../adr/0008-public-slugs-and-stable-identities.md)
records the durable identity/address trade-off; [platform rules](../../platform/02-organizations-and-access.md#organization-addresses)
own the user-visible behavior.

## Query and filter composition

Use module-local `*Queries` for read-side joins, projections and reusable query composition.
`MembershipQueries` scopes membership/account joins to an explicit organization for member
discovery and administration; active-only consumers add that constraint, while administrative
and historical views retain suspended members. `BusinessRoleQueries` owns effective active
role contributions. `PeopleQueries` owns list-summary projection and linked-account discovery,
retaining Personnel's context-enforced tenant scope.

Use `*Filters` for named, reusable business predicates, especially derived states, rather than
creating a helper for every column equality. `InvitationFilters.Unresolved` means neither
accepted nor revoked, including expired invitations; it preserves duplicate-email behavior and
the matching database uniqueness constraint. `PendingAt(now)` also requires future expiry and
is used before email delivery. Supply time explicitly rather than reading the clock inside a
query expression. Simple local predicates can remain with their caller until they earn reuse.

These helpers return SQL-composable `IQueryable` values within the owning module; they do not
escape through module contracts. Entry points retain authorization, transactions, writes and
concurrency checks. They are a read-side organization convention, without requiring separate
databases, a mediator or a generic repository layer.

## Development

Prerequisites: .NET SDK from `global.json`, Node 24.21.0, pnpm 12.4.1, npm and Python 3,
and a working Docker-compatible container engine. Aspire CLI 13.6.4 is pinned locally in
`orchestration/local/package.json`; no global CLI is required. Configure Aspire to use your
engine. Trust the local .NET/Aspire development certificate as required by your operating system.

From the repository root:

```bash
node eng/prepare-gloaming.mjs
pnpm install --frozen-lockfile
npm ci --prefix orchestration/local
dotnet tool restore
pnpm hooks:install
dotnet build Umbrine.slnx
pnpm generate:api
pnpm dev
npm --prefix orchestration/local run wait
```

On a shared VM, `dotnet watch` can exhaust the user's inotify watcher limit. For that reported
startup error, start the local host with `DOTNET_USE_POLLING_FILE_WATCHER=true pnpm dev`.
This selects polling for that process without changing system limits or developer volumes.

Open `https://localhost:17443`. Register a local user through Keycloak with a profile and password; no verification email is required. Existing persisted realms need the [local settings update](../../../orchestration/README.md#local-email-and-existing-realms). Application invitation mail goes to Mailpit (HTTP port 17025). There are no preset
passwords or auto-created business organizations. Native registration creates only a global
Umbrine account on first authenticated use. Use `pnpm dev:stop` when finished.

Vite serves the frontend and handles SPA navigation; the backend serves no frontend files or
fallback HTML. Vite proxies API, auth and OIDC callback routes to the backend HTTPS endpoint
without rewriting the public Host. This keeps native cookie authentication/CSRF same-origin;
separate serving does not require bearer tokens or CORS. The Vite proxy is development-only.
Future production ingress must independently route the same public paths to the frontend and
backend; it must not rely on the Vite development server.

Both AppHosts and the shared orchestration library are projects in `Umbrine.slnx`, with
standard `Properties/launchSettings.json` profiles for project-aware C# editor support.
The root `aspire.config.json` selects local development, and `.vscode/launch.json` offers
that default plus an explicit E2E host. Project launch profiles remain in each AppHost.
NuGet dependency locks are still required for these SDK projects and the shared library,
under the same repository-wide locked-restore policy as other .NET projects.
AppHosts explicitly reference the Server and Migrator projects and use SDK-generated typed
project metadata; the shared library is marked as a non-resource project reference.
`UmbrineTopology` composes separate infrastructure, backend/portal and identity setup.
The frontend resource is `organization-portal`, including CLI/Playwright readiness targets;
additional portals get their own named wiring, endpoints and identity callback configuration.
Local/E2E database, port and persistence choices live in `AppHostProfile`.

The local AppHost uses persistent PostgreSQL, Keycloak and Azurite volumes and generated secret
parameters in its user-secret store. Explicit volume names preserve existing data across its
move from `src/Umbrine.AppHost` to `orchestration/local` and conversion into SDK projects.
UserSecrets IDs remain stable too. Organization portal HTTPS is 17443, backend HTTPS
is 17444 and local identity is 17081. Stable public issuer/callback addresses preserve account
mappings and imported client configuration across restarts. Realm imports do not reconcile an
already persisted realm; client/realm changes need an explicit local identity migration or
intentional reset. Future Azure publishing and isolated E2E AppHosts belong alongside `local/`;
the isolated E2E host is implemented, while Azure publishing remains future work. Local pgAdmin
is available through its Aspire dashboard resource endpoint. See [orchestration](../../../orchestration/README.md)
for shared wiring, separate E2E ports/storage/identity and lifecycle ownership.

## Tooling and API contracts

The [Foundry/eval bootstrap](03-inference-evals-implementation.md) adds an explicitly started
eval AppHost, native Aspire parameters, a MAF criterion agent/review graph, checkpoint recovery
proof and deterministic/judge evaluation with Microsoft's native reports.
The customer inference workflow and live quality verification remain pending.

Native .NET OpenAPI runs during backend build and writes ignored `.artifacts/openapi/umbrine.json`.
Its mock-server generation is identified by the native `GetDocument.Insider` entry assembly,
so schema generation needs no runtime secrets, PostgreSQL or Azure connection, following
[Microsoft's native build-time generation guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0#customize-runtime-behavior-during-build-time-document-generation). Normal startup
still requires runtime configuration. The runtime OpenAPI endpoint is development-only.
Named API operations declare their route parameters and success/problem responses; browser
login/logout redirects are excluded from the JSON client contract.

`pnpm generate:api` uses `openapi-typescript` to produce the reviewed
`packages/api-client/src/generated/api.d.ts`. The `openapi-fetch` client consumes those types;
DTOs are not copied into handwritten TypeScript. TanStack Query keeps account-scoped caching
and mutation ownership. `pnpm generate:api:check` checks drift without rewriting files.

React Compiler is enabled for the Vite application with the stable `babel-plugin-react-compiler`
and the Vite 6+ React plugin's `reactCompilerPreset` through `@rolldown/plugin-babel`, targeting
React 19. Both development and production transforms include linked workspace source;
`react/compiler-runtime` comes from React itself. This follows the
[React installation guidance](https://react.dev/learn/react-compiler/installation).

`@umbrine/ui` owns shadcn Base UI Button/Input/Badge/Checkbox/Tabs/Card/Dropdown Menu source and shared Tailwind theme tokens.
The Organization app uses these controls instead of its former local button wrapper and
input/badge styling. Import `@umbrine/ui/styles.css` once; its explicit Tailwind source scan
includes shared components. Application page layouts and business behavior remain local. `@umbrine/auth` owns the shared session hook/provider; `@umbrine/app-shell/customer` composes the customer welcome screen and sign-out, accepting brand, return URL and route content. Generic `AppShell` remains usable without auth. Error presentation belongs to `@umbrine/ui`. See the [shared package guide](../../../packages/auth/README.md) and [record UI/language contracts](../03-ui-and-calendar.md#shared-record-ui).
`pnpm ui:add COMPONENT` uses the pinned shadcn CLI and monorepo aliases to add future shared
controls. See the [package guide](../../../packages/ui/README.md) for provenance, customization
and usage; the [shadcn monorepo guide](https://ui.shadcn.com/docs/monorepo) explains routing of
shared controls and application blocks.

Prettier formats source/configuration, CSharpier formats handwritten C#/project XML, and Oxlint
checks JavaScript/TypeScript with type-aware deprecation detection. Generated EF migrations and
NuGet lock files retain native formatting. Documentation prose stays in its own review workflow.
C# IDE2003 also requires blank lines after completed control blocks; Roslyn style checking runs
alongside CSharpier. `else`/`catch`/`finally` remain attached. The root [agent guidance](../../../AGENTS.md)
requires logical grouping where tools cannot infer intent. Run .NET restore before formatting checks.
The installed React declarations deprecate `FormEvent`; submit handlers use
`SubmitEvent<HTMLFormElement>`. EF mappings use individual `IEntityTypeConfiguration` classes.
Host endpoints and module-specific `IExceptionHandler` adapters live under `Endpoints/{Module}`. Access and Personnel handlers decline unowned exceptions; the generic HTTP fallback runs last, sanitizes unexpected errors and retains native failure diagnostics. Business assemblies remain HTTP-free. Native [ordered handler registration](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0#iexceptionhandler) supplies the chain.

Host endpoints live under `Endpoints/{Module}`. Access's small `AccessEndpoints` entry point
composes account/authentication, organization, membership and invitation endpoint classes; related endpoints
share a file, and route-group admission/security conventions are composed once. The
organization-address filter stays in that owning folder. Generic antiforgery validation lives
under the HTTP host's `Http/` boundary, and local-return URL validation uses the native ASP.NET helper. `CurrentAccount` permits a single explicit establishment
and exposes authenticated data through a guarded accessor.

```bash
pnpm format
pnpm format:check
pnpm lint
pnpm build:web
```

Lefthook validates conventional commit messages using `@commitlint/config-conventional` with
`subject-case` disabled, including Dependabot's capitalized subjects. Its pre-commit check
exports staged blobs to temporary storage, reuses installed external dependencies and redirects
workspace package links to staged sources before running checks there.
It neither formats/re-stages files nor validates unfinished working-tree edits in place of the
reviewed snapshot. `eng/` contains enduring repository engineering/test/codegen helpers alongside
the immutable Gloaming archive verifier; see its [inventory](../../../eng/README.md).

## Package distribution and CI

`eng/gloaming.json` pins package version `1.0.0-local.1793799717115.g3b793e78`, its retained
manifest hash and package-time source fingerprint. This 4 November delivery uses source baseline
`0a48dc9b2bafb16e229cf6912f40681ebd682ab9` plus the retained `source.patch`; the patch was
subsequently committed as `f7a998ae352542b8cddb858e7a167178e0e4acd2` and reverse-checks against
that source. The manifest identifies the 1,261-file package-time fingerprint
`d6803acd91d75d868ccd292b5e93c53ef5d5d877c06e1935c0036794ea8c38e6`.
All 29 exact archives, upstream proof results and audit are retained under `vendor/gloaming/`,
so clean runners require no sibling checkout or Gloaming repository token. Earlier deliveries
are retained too. Do not rebuild, normalize or replace archives under an existing version.
The old source-packing bridge was removed. [Relational value adoption](../../hiring/03-relational-business-state.md)
records current consumer mappings and their verification.

`pnpm prepare:gloaming` verifies the manifest and every package's SHA256 before restore.
`NuGet.Config` maps `Gloaming.*` directly to that retained feed and third-party dependencies to
nuget.org. Selected roots use the same exact version, with committed dependency locks. CI uses
the same archive verifier and locked restore, then performs frozen frontend installs, formatting,
lint, commit-message validation, builds/code generation and isolated integration/browser tests.
Remote CI execution has not been verified locally. A future hosted feed can replace this retained
bundle without repacking the immutable archives; public nuget.org publication is unnecessary.

## Verification and next slice

```bash
# Creates/removes its own disposable PostgreSQL 18.6 container; defaults to podman.
pnpm test:local
# Or use an existing disposable server with CREATE DATABASE rights:
UMBRINE_TEST_POSTGRES='Host=localhost;Database=postgres;Username=postgres;Password=...' \
  pnpm test
```

Focused commands support local and CI selection:

| Command | Coverage and lifecycle |
| --- | --- |
| `pnpm test:unit` | Inference/provider/evaluator tests and fixture graph recovery; no database or paid inference |
| `pnpm test:architecture` | Module dependency boundaries; no infrastructure |
| `pnpm test:integration` | Module/HTTP/database tests with an owned disposable PostgreSQL container |
| `pnpm test:integration:external` | Same module suite using an explicitly supplied disposable `UMBRINE_TEST_POSTGRES` |
| `pnpm test:local` | All .NET suites with an owned disposable PostgreSQL container |
| `pnpm test` | All .NET suites using supplied disposable PostgreSQL, as in CI |
| `pnpm test:tooling` | Native evaluation profile, budget and paid-run selection policy tests |
| `pnpm test:all` | Tooling, disposable-database .NET suites, offline evals and isolated browser journeys |

Dotnet-based commands forward normal test arguments, for example
`pnpm test:unit --no-build` or `pnpm test --configuration Release --no-build --no-restore`.
Browser selection uses native environment options, for example
`pnpm test:e2e --environment Playwright__Test=tests/e2e/roles-and-hr.spec.ts`.
Use `Playwright__Grep` or `Playwright__Project` for those Playwright filters.
Hosted eval/browser/configuration tests are explicitly selected; ordinary solution tests
leave them unselected and run their profile-policy tests without starting an AppHost.
See the [inference guide](03-inference-evals-implementation.md#evaluation-runners-and-commands)
for offline/live evaluation and judge-calibration commands and their budgets. No test aggregate
implicitly performs paid inference.

Set `CONTAINER_ENGINE=docker` when using Docker. Tests run the actual finite migrator,
use the restricted runtime role, exercise module and HTTP boundaries, and fail if PostgreSQL
is unavailable. Architecture checks enforce contracts/implementation/HTTP dependency direction
and module-private persistence/operation types. The HTTP fixture authenticates test principals;
real OIDC registration/login/logout is a separate browser check.

Playwright Test owns the organization, personal-invitation, Personnel, provider-SSO and record-UI browser journeys in `tests/e2e/`:

```bash
pnpm test:e2e:install
pnpm test:e2e
```

An explicit xUnit test uses `Aspire.Hosting.Testing` to own the separate `orchestration/e2e`
AppHost with a fresh database, Keycloak realm and key storage. Native randomized endpoints
allow the developer AppHost to stay running. Aspire starts Playwright as a finite resource,
and the xUnit test fails if it exits unsuccessfully. Async disposal cleans up the owned stack
on completion, failure or cancellation; no JavaScript lifecycle or shared ownership lock remains.
See [orchestration](../../../orchestration/README.md) for manual versus automated endpoint behavior.
The organization journey checks native sign-in/sign-out and account reuse, organization creation/rename/history,
equal-version cached navigation, slug changes, historical links, restoring an old slug,
method-preserving alias writes, responsive layout, suspension and access to the second organization.
The invitation journey adds separate administrator, wrong-account and intended-recipient sessions, emailed invitation links, explicit acceptance, replay/suspension and revocation. Only the development HTTPS certificate is ignored. The superseded ad hoc browser script was removed.

Local verification refreshed on 27 October 2026:

- Frozen pnpm/npm installs, TypeScript checking (including shared UI/shell), production web build, formatting, type-aware lint/deprecation scan and generated-client drift check. Vite transform inspection confirms React Compiler output for the application, shared shell and UI controls.
- Locked .NET restore and full Debug/Release solution builds with zero warnings/errors. Earlier foundation verification also covered an initially empty package cache.
- All **51 automated checks**: forty-eight PostgreSQL/module/HTTP integration cases and three architecture checks; no skips. Slug coverage includes concurrent claims, audit-failure rollback, alias admission/redirects, restricted runtime grants and GUID-address rejection. Seventeen invitation/delivery checks add recipient proof, lifecycle, authority, replay/concurrency, protected outbox enqueue, worker dispatch/retry/suppression, credential separation, SMTP error redaction and local-policy restrictions. Audit compatibility checks cover retained V1 payloads and unknown versions without rewriting history. Fourteen Personnel/grant/catalog cases add profile drafts/application, grant separation/revocation, audit rollback, both save guards, restricted host credentials, equal-ID tenant isolation, startup catalog validation and HTTP enforcement. The disposable-container test command also completed cleanup.
- All five Playwright journeys through their isolated E2E AppHost and Vite/API proxy, including native OIDC login/logout, CSRF, generated client, suspension, the Personnel grant/draft/read-only/revocation path fresh-cookie provider SSO through both portals and a separate record UI review with captured desktop/mobile layouts. The record UI check covers tabs, app discovery, compact account menus, shared audit and draft preservation, including 320px/390px widths. The earlier startup/restart check proved persistent cookies, accounts and organization data.
- Two independent 24-library Gloaming builds produced identical canonical archive hashes. Fresh review findings about account caches, organization forms and package reproducibility were resolved.

- A separate Git fixture proved staged-blob checks reject staged formatting errors despite an unstaged fix, and accept clean staged code despite unfinished unstaged edits. A workspace-package fixture also proved staged dependency exports are checked rather than their unstaged replacements. Capitalized Dependabot-style commit subjects pass; malformed messages fail.
- EF reports no pending model changes after moving mappings into configurations.
- SDK-style local/E2E AppHosts and the shared orchestration library are included in the solution and compile with no warnings/errors. The converted local AppHost reaches a healthy `organization-portal` and mounts the original database with existing account, organization, membership and history records.

The local AppHost reached a healthy worker and organization portal against the existing database. Its persisted Keycloak realm now has verification disabled; all five existing accounts were preserved, with no pending verification actions to clear. Fresh imports select the same policy. The Personnel portal and migration also reached healthy local status; the existing customer client now permits both portals’ exact sign-in/logout callbacks, with S256 PKCE and all five accounts verified intact.

The shared topology now composes `Umbrine.Worker` alongside Server and Migrator. `Umbrine.Hosting` owns the shared Data Protection adapter and worker SMTP adapter; Access owns typed audit payloads, the protected outbox contract, migrations, grants and delivery rules. Local/E2E Keycloak verification is disabled; the explicit Development-only email trust policy leaves production Entra mapping deferred. Existing persisted realms follow the [documented setup](../../../orchestration/README.md#local-email-and-existing-realms).

Account-link verification on 28 October 2026 passed all **59 integration/architecture checks**
(56 PostgreSQL/module/HTTP cases and three architecture checks) and all **nine browser journeys**,
with the new account-link journey rerun after final UI refinements. Type checks, type-aware lint,
formatting, web production builds, generated-client drift checks and EF model/migration comparison
also passed. The local Migrator and Server were rebuilt through their resource commands to apply
the additive migration and expose the feature without restarting the full AppHost.

## Feedback for Gloaming

The [historical consumer feedback](../../handoffs/archive/2026-10-29-gloaming-consumer-feedback.md) records the
first slice's package-distribution observations and tooling/scaffolding defaults. Its archival
status does not establish completion of every item. No library API blocker was found in that
bounded foundation slice. The current [native MAF implementation request](../../handoffs/2026-10-29-gloaming-agent-persistence.md)
separately asks Gloaming to deliver consumable libraries for the later agent-persistence work.

Role/responsible-HR verification on 28 October 2026 passed all **71 integration/architecture
checks** (68 PostgreSQL/module/HTTP cases and three architecture checks), including twelve
new role/responsibility/security cases. All **ten browser journeys** passed through the isolated
E2E AppHost. The new journey exercises organization-defined role editing/member assignment,
HR responsibility, mobile layouts, read-only authority and live revocation. Existing direct-grant
journeys use the secondary Direct grants tab. TypeScript/E2E type checks, production portal
builds, formatting, type-aware lint and generated-client drift checks also passed.

The contextual people-picker follow-up on 28 October 2026 passed **74 integration/architecture
checks** (71 PostgreSQL/module/HTTP cases and three architecture checks) and **eleven browser
journeys**. Three additional backend cases cover real HR relationships, scoped/live role labels,
relationship removal and absence of inferred authority/identity. The new browser case exercises
role and connection filters, factual relationship reasons, explicit selection reset, revocation of
relationship hints and the shared mobile picker. Existing account-linking and role-member flows
also pass using the shared component. Native OpenAPI/client generation, web/E2E type checks,
production builds, formatting and type-aware lint passed. The local backend was refreshed after
the contract change; this follow-up adds no persistence migration.

### Persistent local migration verification correction

A later local-log investigation on 28 October 2026 found that the role/HR migrations had not
actually run in the persistent developer database, despite the successful migrator rebuild.
The old finite-process completion log and connection-health result were insufficient evidence.
The running Server reported missing `access.business_role_memberships` and
`personnel.people.ResponsibleHrUserIds`; both role tables and the HR column were absent in a
read-only schema probe. Server and Migrator targeted the same database. The migrator's actual
execution timestamp preceded the migration additions, while only its build helper had run later.

Explicitly starting the completed migrator applied the migrations and exited zero. The same
schema probe then passed, and read-only role/Personnel queries passed using the customer runtime
login. Existing data was retained. This corrects the earlier claim of local schema readiness;
the fresh-database integration/browser results remain valid. The [running-stack migration
procedure](../../../orchestration/README.md#applying-new-migrations-to-a-running-local-stack)
now requires a new execution, its actual completion and schema/runtime-query verification.
There was no application query or Gloaming library change in this correction.

Remote CI, Azure deployment, customer federation and the broader v1 workflows have not been executed.

Pending foundation work includes production email configuration and delivery retention/operations, membership reactivation and
administration policy, grant-authority delegation/removal and finer resource permissions, automated Personnel
linking, customer federation/configuration and the remaining Operator workflows. The [first workforce host and allowance portal](../../operator/03-first-administration-slice.md) are now implemented. These remain linked
from the existing acceptance map; this slice proves only its delivered operations. Explicit [Personnel/account linking](../../personnel/03-people-implementation.md#explicit-personnelaccount-linking)
and [responsible-HR assignments](../../personnel/03-people-implementation.md#responsible-hr-assignments) are now implemented alongside [organization-defined permission roles](03-business-roles.md). Continue with the selected Hiring journey; process-specific HR permissions remain part of their owning slices.

### Shared UI review follow-up

The subsequent review centralizes editor registration/leave confirmation, query-error fallback
and root-route recovery. It splits picker state/option display, Personnel profile presentation
and role-member presentation, consolidates active-role queries, renames Personnel's audit staging
helper to `StageHistoryEntry`, and uses Tailwind's canonical `wrap-break-word` spelling. The
[UI guide](../03-ui-and-calendar.md#shared-navigation-and-error-feedback) owns the shared contracts
and editor/Markdown verification details. The [terminology note](../../organization/03-terminology-research.md)
clarifies the already planned organization/project hierarchy without selecting blanket renames.

Review verification passed all 74 PostgreSQL/module/HTTP and architecture checks, all thirteen
browser journeys (with focused reruns after guard/feedback corrections), native and editor
TypeScript checks, production web builds, generated-client drift, source formatting and MD060
lint. The two new browser cases exercise organization edits/tab persistence, one leave decision,
unowned request notifications, inline validation without duplicate toasts and render-error reload.

The local backend refresh encountered an external Aspire launch-runner timeout before a Server
process was created. A normal stop/start of only the local AppHost recovered it, reusing the
persistent volumes. Server and both portals subsequently passed Aspire readiness checks. No
volume deletion or database reset was used.

### First Hiring authoring increment

The [criterion implementation](../../hiring/03-criterion-authoring-implementation.md) now delivers
the third portal, server-paged library/history, manual autosave, immutable published revisions
and editor-local AI drafting/refinement/application. Shared assistant presentation belongs to
`@umbrine/assistant`; native MAF graph/checkpoint integration and business adoption remain in
Hiring. Shared persisted allowance policy and accounting own a separate `inference` schema.
The owning report records setup, privacy, deployment-alias pinning and execution limits.
