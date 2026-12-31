# Foundation implementation

This guide describes the current runnable foundation and host composition. Implementation does
not establish completion of the [v1 foundation acceptance map](../../platform/02-foundation-acceptance.md)
or the [release scope](../../release-scope.md).

## Delivered boundary

The Organization application can sign in/register through native OIDC, list admitted
organizations, create an organization, update its name and public slug, inspect memberships/history,
email/revoke personal invitations, accept them with trusted recipient proof, and suspend a
membership. A global account can exist without an organization or Personnel record.
Suspension blocks subsequent access to that organization while preserving the global account
and other active memberships. Immediate and scheduled suspensions preserve
[administrative continuity](../../platform/02-organizations-and-access.md#administrative-continuity).

**Access** owns the pre-admission global account/external identity registry, organizations,
memberships, invitations, business grants/roles, organization structure and availability controls.
The Organization application presents customer administration; the separate Operator application
presents workforce operations. No Personnel record is synthesized during sign-in or invitation
acceptance. The [invitation increment](03-invitations-implementation.md) records its bounded
lifecycle, recipient proof and delivery limits.

| Project | Responsibility |
| --- | --- |
| `src/Modules/Access/Umbrine.Access.Contracts` | Public operation contracts and results, with no HTTP/persistence dependency |
| `src/Modules/Personnel/Umbrine.Personnel`, `.Contracts` | Tenant-owned people/drafts/history and explicit module contracts |
| `apps/hiring` | Hiring definitions, candidate/interview work and internal hiring workflows |
| `packages/assistant` | Shared assistant conversation, instruction and proposal-review presentation |
| `src/Modules/Hiring/Umbrine.Hiring`, `.Contracts` | Hiring definitions, candidates, interviews, workflow progression, private native MAF authoring and audit |
| `src/Modules/Growth/Umbrine.Growth`, `.Contracts` | Framework, development, mentoring, experience and performance reviews |
| `src/Modules/Projects/Umbrine.Projects`, `.Contracts` | Customer/project context, teams, participation and expert engagement |
| `src/Modules/TimeReporting/Umbrine.TimeReporting`, `.Contracts` | Reported work, review, overtime, month closure and corrections |
| `src/Modules/Handbook/Umbrine.Handbook`, `.Contracts` | Handbook drafts, publication and organization readership |
| `src/Umbrine.Inference` | Shared inference clients, persisted usage and organization allowance controls |
| `src/Umbrine.Contracts` | Shared pagination request/result contracts |
| `apps/personnel` | Separate Personnel portal with draft autosave and profile application |
| `packages/auth` | Shared customer session loading and account context; query/cache instances belong to each portal |
| `packages/api-client` | Shared generated customer and Operator OpenAPI types and transport |
| `src/Modules/Access/Umbrine.Access` | Admission, account mapping, organization operations, owned `access` schema and migrations |
| `src/Umbrine.Server` | Customer HTTP/BFF composition, native cookie/OIDC, actor/tenant establishment, CSRF, native OpenAPI and health |
| `src/Umbrine.Worker` | Invitation outbox dispatch and SMTP delivery under a separate restricted credential |
| `src/Umbrine.Operator` | Separate workforce HTTP host, staff authentication and restricted operational projections |
| `src/Umbrine.Hosting` | Shared native Data Protection and SMTP host adapters |
| `src/Umbrine.Migrator` | Finite schema migration and explicit local/runtime-role provisioning; no HTTP service |
| `src/Umbrine.ServiceDefaults` | Shared telemetry and health composition |
| `orchestration/local`, `orchestration/e2e`, `orchestration/shared` | SDK-style development and browser-test AppHost projects in the solution, npm-local Aspire CLI, shared orchestration class library |
| `apps/organization` | React Organization views, business query/mutation hooks and route composition |
| `apps/growth`, `apps/projects`, `apps/employee` | Dedicated customer workspaces sharing the customer host/session |
| `apps/operator` | Separate workforce portal and staff session |
| `apps/help` | Global product Help catalogue and reader |
| `packages/ui` | Shared shadcn Base UI controls and Tailwind theme/source scanning, consumed through pnpm source exports |
| `packages/app-shell` | Private pnpm shell package: generic presentation slots plus shared customer welcome/session composition; application routes and business state remain local |

Source is compiled as package consumers of Gloaming, without sibling source project references.
Invitation delivery now uses a separate Worker and the Access transactional outbox. Kafka enters
when broker/event-stream integration is needed; direct SMTP delivery does not require it.
The separate Operator host implements the accepted [host boundary](../adr/0005-separate-operator-host.md).
The customer Server also hosts optional workflow-notification email scanning, with live recipient
and source checks, durable delivery receipts and organization email preferences.

## Identity, admission and accountable writes

Native ASP.NET Core validates OIDC and issues a secure HttpOnly cookie that carries only a random
session key; the authentication ticket is stored server-side in `access.customer_sessions`
([ADR 0014](../adr/0014-server-side-customer-sessions.md)). Access maps the validated issuer and
subject to a global user ID, without email-based identity linking. Only the ID token is retained
in the protected stored ticket for native RP-initiated logout; access and refresh tokens are not
retained. The SPA receives a user summary and CSRF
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
administration and business-grant authority are separate stored facts; neither grants access to
private Personnel/Hiring/Growth data. Effective business permissions combine explicit direct grants
and assigned active organization-defined roles. Each authority has its own write path and audit.
Administration changes take an organization row lock before locking the actor and target membership.
The authoritative continuity check then sees committed changes to other members, including scheduled cutoffs.
[Membership rules](../../platform/02-organizations-and-access.md#administrative-continuity)

Access is a global registry needed before an organization is admitted. Its context deliberately
uses explicit organization/user predicates rather than a tenant filter or PostgreSQL RLS. This
does not change the tenant filters, save guards and owned persistence used by business modules.

Organization creation commits the organization, creator membership and two audit entries in
one PostgreSQL transaction. Name/address changes and suspension persist attributable accepted-change history in
the same transaction. Membership history includes active/admin/grant-authority state. Organization and
membership versions reject stale changes; rejected writes do not append accepted-change audit.
History reads currently show the latest 100 organization entries; pagination is future work.

### Daily write limits

[Platform limits](../../platform/02-organizations-and-access.md#daily-write-limits) are enforced by
Access in `access.daily_write_usage`, keyed by limit kind, subject and UTC calendar day from the
injected clock. Organization creates (including demos), renames and address changes count against the
acting account (five per day); invitation creates count against the organization (50 per day). Just
before saving an accepted change, the operation upserts the day's row inside its own transaction with
`ON CONFLICT ... WHERE "Count" < limit RETURNING`. No returned row rejects the write with
`AccessLimitExceededException`, which the host maps to HTTP 429 and the problem type
`urn:umbrine:problem:organization.change-limit` or `urn:umbrine:problem:invitation.daily-limit`.
The row lock serializes concurrent writers until commit, and a rolled-back write, including a
slug-collision retry, releases its increment. No-op, stale and pre-checked conflicting changes
return before the upsert. The customer role can select, insert and update usage rows but not delete
them; no cleanup job prunes old days yet.

The defaults are the approved limits. `AccessWriteLimits` lets a host bind other positive values from
`Access:WriteLimits` (`OrganizationChangesPerAccount`, `InvitationsPerOrganization`), and startup
validation rejects zero or negative values. Only the isolated E2E AppHost overrides the organization
limit, because each fixture-backed journey seeds its own organization with the shared review owner.

### Working calendar size budget

[Working calendars](../../organization/02-behavior.md#working-calendar) have a size budget.
`WorkingCalendarLimits` binds from `Access:WorkingCalendarLimits`:

| Option | Default | Counts |
| --- | --- | --- |
| `HolidaysPerList` | 400 | Holidays in the shared list or in one location's list |
| `HolidaysPerOrganization` | 4000 | Holidays across the shared list and every location list |

A holiday with an observed day off is one entry. A country typically has 10 to 20 public holidays
a year, so a list at the default holds about 20 years. The organization default fits the full
shared list plus 30 locations, each with 8 years of 15 local holidays. Startup validation requires
a positive list limit and an organization limit at least as large as one list.

`SaveWorkingCalendarAsync` counts the lists right after the administrator check. When the request
omits location holidays, the stored location lists count instead. The check runs before entry,
observed-date and location validation. An over-budget save throws `AccessValidationException`
without changing the calendar, version or audit history. The host maps it to HTTP 422 with
`urn:umbrine:problem:organization.working-calendar.holiday-limit` (organization total) or
`urn:umbrine:problem:organization.working-calendar.list-holiday-limit` (one list). The save endpoint
also sets a request body limit of 16 KiB plus 1.5 KiB per allowed holiday: an entry whose name has
every character JSON-escaped still fits. No host overrides these defaults.

The finite Migrator explicitly composes Access, Personnel, Hiring, Handbook, Growth, Projects,
Time Reporting and inference persistence setup. Modules own their migrations and schema/table
grants. The host creates/updates the customer, invitation-worker and Operator logins when
`Runtime:CustomerPassword`, `Runtime:AccessWorkerPassword` and `Runtime:OperatorPassword` are
supplied; omitted credentials/grants require external provisioning. Operator provisioning selects
restricted Access, inference and Handbook operations. The Handbook migration installs the published
support-page projection after the Access migrations, regardless of login provisioning. When
provisioning the Operator externally, grant it `USAGE` on `handbook` and `EXECUTE` on
`handbook.read_support_page(uuid, uuid, text, text)`, not direct access to Handbook tables.
Rolling back the projection migration drops the function and its grants. Restore it through
Operator provisioning before serving approved support reads from the previous version.
Shared Azurite setup remains host infrastructure.

The Server receives one complete `ConnectionStrings:Customer` value for `umbrine_customer`.
Selected modules retain their own contexts, schema ownership and migrations; there is one native
`Aspire.Npgsql` connectivity/readiness registration. Orchestration composes complete password-bearing
connection expressions, so neither Server nor Worker reconstructs credentials. Native Aspire
secret handling still applies. Module registration owns EF and migration-history configuration.

The Migrator receives the setup credential. The customer runtime can use the selected modules'
business tables, with append/read history grants. It cannot alter schemas,
update/delete history, dispatch queued work or rewrite/delete address claims. The Worker keeps
its separate `umbrine_access_worker` credential, with outbox select/update, invitation and
organization-availability read access and no Personnel access. The [delivery implementation](03-invitations-implementation.md#transactional-email-delivery)
owns its full boundary. Cloud storage/identity and production provisioning remain deployment work.

Using a credential per module within one trusted Server did not provide a process security
boundary and duplicated secrets, connection reconstruction and health checks. One restricted
credential per host keeps the meaningful setup/runtime/worker separation. Module isolation
still relies on explicit contracts, owned persistence, tenant filters/save guards and permission
checks; the customer login deliberately spans the selected module schemas. Existing local databases
may retain previously provisioned module logins; this composition no longer supplies them to
Server or uses them for runtime operations.

Data Protection uses the `customer-keys/key-ring.xml` blob in persistent Azurite locally.
The customer application's replicas must share one keyring and application discriminator;
only the customer Server holds it. Production uses `DataProtection:BlobUri` with managed
identity, in storage isolated from local, test and other environments. Operator uses its own
`operator-keys/key-ring.xml` blob and `Umbrine.Operator` application name, separate from the
`Umbrine.Customer` keyring discriminator. Queued invitation content uses a third ring,
`Umbrine.Invitations`, in `invitation-keys/key-ring.xml` (`ConnectionStrings:InvitationProtection`
or `InvitationProtection:BlobUri`), which the customer Server and the invitation Worker share.
The AppHosts give the Worker only that store. Only test hosts and native build-time OpenAPI use
ephemeral keys. Production key wrapping, per-container storage permissions and provisioning
remain deployment work.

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
The Organization route replaces the browser URL with the canonical slug returned by the admitted
API and preserves validated settings search, such as the People coverage period and date.

The module-owned `Init` migration creates the slug column and address table. There
is no GUID-link compatibility path. The [migration lifecycle](../03-coding-conventions.md#migration-lifecycle)
defines fresh baseline setup and preservation of existing developer databases. [The ADR](../adr/0008-public-slugs-and-stable-identities.md)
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

Prerequisites: .NET SDK from `global.json`, Node from `.node-version` (24.21.0), pnpm 12.4.1, npm and Python 3,
and a working Docker-compatible container engine. Aspire CLI 13.6.5 is pinned locally in
`orchestration/local/package.json`; no global CLI is required. Configure Aspire to use your
engine. Trust the local .NET/Aspire development certificate as required by your operating system.

From the repository root:

```bash
dotnet restore Umbrine.slnx --locked-mode --disable-parallel
pnpm install --frozen-lockfile
npm ci --prefix orchestration/local
pnpm hooks:install
pnpm build:dotnet
pnpm generate:api
pnpm dev
npm --prefix orchestration/local run wait
```

Nx discovers frontend and .NET targets after restore. `pnpm build:dotnet` performs a serialized,
uncached Release solution build; `pnpm build:web` discovers frontend builds separately.
`pnpm exec nx run Umbrine.ArchitectureTests:test` uses the native .NET test target.
`pnpm exec nx run e2e-hiring:batch` compiles and runs the Hiring journey group through the native
Aspire test host. Hosted browser and evaluation entry points retain Aspire lifecycle ownership; see the
[testing guide](../03-testing-and-performance.md#continuous-integration).

On a shared machine, `dotnet watch` can exhaust the user's inotify watcher limit. The local start
script enables `DOTNET_USE_POLLING_FILE_WATCHER=1` for its process without changing system
limits or developer volumes.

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
AppHosts explicitly reference the Server, Migrator, Worker and Operator projects and use
SDK-generated typed project metadata; the shared library is marked as a non-resource project reference.
`UmbrineTopology` composes separate infrastructure, backend/portal and identity setup.
Customer portal resources are `organization-portal`, `personnel-portal`, `hiring-portal`,
`growth-portal`, `employee-portal` and `projects-portal`; `operator-portal` and `help-portal` have
separate named wiring. Each authenticated portal has its own endpoints and identity callback
configuration; the local wait script targets `organization-portal`.
Local/E2E database, port and persistence choices live in `AppHostProfile`.

The local AppHost uses persistent PostgreSQL, Keycloak and Azurite volumes and generated secret
parameters in its user-secret store. Explicit volume names preserve existing data across its
move from `src/Umbrine.AppHost` to `orchestration/local` and conversion into SDK projects.
UserSecrets IDs remain stable too. Organization portal HTTPS is 17443, backend HTTPS
is 17444 and local identity is 17081. Stable public issuer/callback addresses preserve account
mappings and imported client configuration across restarts. Realm imports do not reconcile an
already persisted realm; client/realm changes need an explicit local identity migration or
intentional reset. Isolated E2E, evaluation and performance AppHosts live alongside `local/`;
Azure publishing remains future work. Local pgAdmin
is available through its Aspire dashboard resource endpoint. See [orchestration](../../../orchestration/README.md)
for shared wiring, separate E2E ports/storage/identity and lifecycle ownership.

## Tooling and API contracts

The [Foundry/eval bootstrap](03-inference-evals-implementation.md) adds an explicitly started
eval AppHost, native Aspire parameters, a MAF criterion agent/review graph, checkpoint recovery
proof and deterministic/judge evaluation with Microsoft's native reports. Customer workflows
use private native MAF assistance with explicit human adoption and persisted allowance admission.
Bounded live evaluations provide evidence for selected workflows; usefulness across all assistants,
real-world acceptance and production provider readiness remain separate verification work.

Native .NET OpenAPI runs during backend build and writes ignored `.artifacts/openapi/umbrine.json`.
Its mock-server generation is identified by the native `GetDocument.Insider` entry assembly,
so schema generation needs no runtime secrets, PostgreSQL or Azure connection, following
[Microsoft's native build-time generation guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0#customize-runtime-behavior-during-build-time-document-generation). Normal startup
still requires runtime configuration. The runtime OpenAPI endpoint is development-only.
Named API operations declare their route parameters and success/problem responses; browser
login/logout redirects are excluded from the JSON client contract.

`pnpm generate:api` uses `openapi-typescript` to produce the reviewed
`packages/api-client/src/generated/api.d.ts` and `operator.d.ts`. The `openapi-fetch` clients
consume those types;
DTOs are not copied into handwritten TypeScript. TanStack Query keeps account-scoped caching
and mutation ownership. `pnpm generate:api:check` checks drift without rewriting files.

React Compiler is enabled for the Vite applications with the stable `babel-plugin-react-compiler`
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
CSharpier and `dotnet-ef` are local tools pinned in `.config/dotnet-tools.json`;
`pnpm hooks:install` restores them. Every CI run checks CSharpier formatting. Dependabot skips
CSharpier because a formatter upgrade reformats sources, so it lands deliberately with that
reformat in the same PR. C# IDE2003 also requires blank lines after completed control blocks;
Roslyn style checking needs the compiled solution and runs with backend CI coverage. `else`/`catch`/`finally` remain attached. The root [agent guidance](../../../AGENTS.md)
requires logical grouping where tools cannot infer intent. Run .NET restore before formatting checks.
The installed React declarations deprecate `FormEvent`; submit handlers use
`SubmitEvent<HTMLFormElement>`. EF mappings use individual `IEntityTypeConfiguration` classes.
Host endpoints and module-specific `IExceptionHandler` adapters live under `Endpoints/{Module}`. Module handlers decline unowned exceptions; the generic HTTP fallback runs last, sanitizes unexpected errors and retains native failure diagnostics. Business assemblies remain HTTP-free. Native [ordered handler registration](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-10.0#iexceptionhandler) supplies the chain.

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

### Git hooks

This section owns local hook behaviour; other guides link here.
Run `pnpm hooks:install` after installing dependencies and when the repository adds a hook.
Lefthook checks each proposed message in `commit-msg` using `@commitlint/config-conventional`
with `subject-case` disabled, including Dependabot's capitalized subjects. Its pre-push hook
checks branch history against the remote's locally tracked default branch. When that ref is
unavailable, it uses the current destination tip for an existing branch and checks full history
for a first push of a branch. Pull request CI checks the entire PR range independently of local
hooks.

The pre-commit check exports staged blobs to temporary storage, reuses installed external
dependencies and redirects workspace package links to staged sources before running checks there.
It passes every staged file to Prettier (`--check --ignore-unknown`, honoring the staged
`.prettierignore` like `prettier --check .`), lints staged Markdown with markdownlint, checks staged
C#/project XML with CSharpier and staged JavaScript/TypeScript with Oxlint. Prettier skips the
dependency manifests that package managers and Dependabot write in their own layout
(`.config/dotnet-tools.json`, `global.json` and `package.json` files), so automated version bumps
don't fail formatting. Tools run without the
hook's `GIT_*` variables. It neither formats/re-stages files nor validates unfinished working-tree
edits in place of the reviewed snapshot. Hook scripts live in `eng/repository/hooks/<hook>/` (Lefthook's
`source_dir`); script jobs run even when a push carries no file changes.

Hooks export `GIT_DIR`, `GIT_INDEX_FILE` and related variables. Repository tests that create or
query Git repositories import `eng/repository/git-fixture.mjs` first, which removes every `GIT_*`
variable, so a test run from a hook cannot rewrite the repository being committed. A regression
test reruns those files against a sentinel repository. `eng/` contains repository
engineering/test/codegen helpers; see its [inventory](../../../eng/README.md).

## Package distribution and CI

Umbrine consumes Gloaming **0.3.0** from nuget.org. `Directory.Packages.props` pins selected
package roots exactly; each project's `packages.lock.json` retains the resolved graph and content
hashes. `NuGet.Config` selects nuget.org for all dependencies. Normal setup requires no separate
Gloaming checkout, archive bootstrap or repository credentials.

Local setup and CI use native `dotnet restore --locked-mode --disable-parallel`, followed by
frozen frontend installs, formatting, lint, builds/code generation and isolated tests. Package
updates refresh solution-wide locks and include consumer acceptance; the
[Gloaming integration guide](03-gloaming-adoption.md) owns those obligations and installation
of the published repository-local agent guidance.
[Version handling](03-version-handling.md) owns Umbrine product/build identity.

## Verification

Use the [testing guide](../03-testing-and-performance.md) for suite ownership, selection and capacity checks.
Use the [browser workflow](03-browser-review-workflow.md) for prepared disposable accounts.
Production Entra, Azure ingress/key storage, managed broker hosting and deployment recovery require
separate environment verification; local success does not establish those guarantees.
