# Orchestration

For prepared interactive E2E Playwright accounts and requested local review with manual sign-in, see
the [browser review workflow](../docs/architecture/implementation/03-browser-review-workflow.md).
Automated regression journeys continue to use only the disposable E2E AppHost.

The [Inference/eval guide](../docs/architecture/implementation/03-inference-evals-implementation.md) covers the
separate `evals` AppHost, native per-AppHost parameters and explicitly started offline/live
runs with optional model judges and Microsoft HTML/JSON reports.

`local/` owns the C# development AppHost and an independent npm-locked Aspire CLI.
Install it with `npm ci --prefix orchestration/local`, then use `pnpm dev` from the
repository root. Application dependencies remain in the pnpm workspace; the AppHost
runs the Vite resource with pnpm installation disabled after the root install.

The repository root [aspire.config.json](../aspire.config.json) selects the local AppHost by
default. The two former AppHost-local selection files were redundant and have been removed.
An explicit `--apphost` argument overrides the CLI default. Automated eval/browser tests use
`Aspire.Hosting.Testing` with a project reference to their specific AppHost; they do not consult
the CLI selection file or attach to a running developer host.

The shared [.vscode/launch.json](../.vscode/launch.json) uses the Aspire extension's debugger:

- **Aspire: Launch local AppHost** is listed first and explicitly selects the local project.
- **Aspire: Launch E2E AppHost** selects the E2E project explicitly for manual debugging.
- **Aspire: Launch evals AppHost (explicit start)** selects the separate evaluation dashboard.

Choose **local** for product/manual testing. Evals only hosts explicitly started evaluators;
its fixed resource-service endpoint is port 19018, whereas local uses 22018. A second instance
of the same AppHost cannot bind its fixed dashboard/resource-service ports. Reuse the running
instance or stop that exact host before starting it from another launcher.

Install the Microsoft Aspire extension to use these F5 entries. The extension discovers its
CLI installation; the repository's npm scripts use the separately pinned npm CLI. Project
`Properties/launchSettings.json` files retain dashboard/telemetry ports and environment values.
The editor launch file selects a host; it does not duplicate those runtime profiles. Use
`pnpm test:e2e` for automated journeys, where an explicitly selected xUnit test owns and
disposes the disposable stack.

All three AppHosts are SDK-style C# projects in `Umbrine.slnx`, under the `orchestration`
solution folder, with standard `Properties/launchSettings.json` files. Open that solution
in VS Code/C# Dev Kit for project-aware editing and navigation. Runnable backend projects
are explicit AppHost project references; the SDK generates their typed `Projects.*` metadata.
Manual sessions use the pinned npm CLI; automated tests use the matching native testing package. Aspire CLI 13.6.4 requires
a plain central `Aspire.Hosting.AppHost` version (currently `13.6.5`); exact-range syntax
failed CLI version parsing in the observed 13.6.4 run. Dependency locks fix the resolved version.

`packages.lock.json` remains required for the AppHosts, native test project and shared library. These are
current NuGet dependency locks regenerated for the SDK projects, not file-based remnants.
They inherit `RestorePackagesWithLockFile` from `Directory.Build.props`; CI validates them
with `dotnet restore Umbrine.slnx --locked-mode`. Central package versions specify direct
requirements, while each project's lock also records the resolved transitive graph and hashes.

`shared/Umbrine.Orchestration.csproj` is a regular class library shared by the hosts,
marked `IsAspireProjectResource="false"` so Aspire does not treat it as a runnable service.
Its wiring is split into:

- `UmbrineTopology.cs`: explicit composition of the current application graph.
- `Infrastructure.cs`: PostgreSQL, pgAdmin, runtime credentials and Azurite.
- `CustomerApplications.cs`: finite Migrator, customer backend, Organization/Personnel/Hiring/Growth portals and public Help frontend.
- `Identity.cs`: Keycloak and each portal's exact OIDC callbacks.
- `Mail.cs`: shared Mailpit inbox, application SMTP settings and trusted portal origins.
- `AppHostProfile.cs`: stable local ports, dynamic E2E endpoints, database name and persistence choices.

`e2e/BrowserReview.cs` owns prepared review accounts and fixtures. The local AppHost has no
browser-review resource or user-credential parameters.

The frontend resource is named **`organization-portal`**. Local commands and Playwright
readiness checks use that name. To add another portal, add its application-specific wiring
and compose it explicitly in `UmbrineTopology`, allocate stable local ports in the profile,
and configure its identity client/callbacks. `AddViteApp` creates one endpoint named `http`;
`WithHttpsDeveloperCertificate` upgrades that endpoint to HTTPS. Set its stable port with
`WithEndpoint("http", ...)`, and reference that same endpoint for callbacks, app links and
invitation origins. Adding a separate HTTPS endpoint advertises an unused second port: Vite
only listens on one. Each portal should advertise exactly one HTTPS URL in the dashboard.
Add new runnable .NET projects as AppHost project
references; keep shared library references marked as libraries.

`local/` persists PostgreSQL, Keycloak, Azurite and generated secret parameters, and includes
pgAdmin at `http://localhost:17033`. Existing explicit
volume names and UserSecrets IDs preserve development state across project/layout changes.
They are development identities, not deployment names.

`e2e/` owns a disposable stack for Playwright Test: its own PostgreSQL container and
`umbrine_e2e` database, Keycloak realm import, Azurite/keyring and generated secrets.
It uses the same finite migrator and application wiring without persistent volumes or
pgAdmin. It also declares an explicitly started Playwright executable resource. The development
stack can remain running while tests execute.

Local application and infrastructure ports are stable, independently of Full Party’s 6100 range.
Manual and native-hosted E2E resources receive dynamic ports and pass native endpoint references
to proxies, portal links, identity imports, email and browser fixtures. Discover manual E2E URLs
through its dashboard or `aspire describe`; never assume local addresses. Its manual dashboard
retains a separate launch-profile port, while native test hosting disables the dashboard.

| Endpoint | Local | E2E application resources |
| --- | --- | --- |
| Organization portal HTTPS | 17443 | Dynamic |
| Backend HTTPS / HTTP | 17444 / 17080 | Dynamic |
| Personnel portal HTTPS | 17445 | Dynamic |
| Hiring portal HTTPS | 17446 | Dynamic |
| Growth portal HTTPS | 17449 | Dynamic |
| Employee portal HTTPS | 17451 | Dynamic |
| Projects portal HTTPS | 17452 | Dynamic |
| Public Help portal HTTPS | 17450 | Dynamic |
| Keycloak (HTTPS with Aspire developer certificate) | 17081 | Dynamic |
| Keycloak management | 17082 | Dynamic |
| PostgreSQL | 17032 | Dynamic |
| pgAdmin HTTP | 17033 | Omitted |
| Mailpit HTTP inbox / SMTP | 17025 / 17026 | Dynamic |
| Azurite blob / queue / table | 17010 / 17011 / 17012 | Dynamic |
| Aspire dashboard HTTPS | 17208 | 18208 for manual CLI/editor; disabled in native tests |

Only public resource ports are pinned locally. Aspire owns proxy target/process ports and
container networking; consumers always use endpoint references. The retained volume names and
secret stores are unchanged, so applying this port setup does not require a data reset.

## Shared-VM control-port audit

Checked 29 October 2026 against Umbrine’s AppHosts and Full Party’s checked-in local/E2E
AppHosts, run profiles and browser graph. Their fixed listeners do not overlap. Full Party
owns `6100–6199` locally, `6200–6299` for E2E and reserves `6300–6399` for future evaluations;
optional OTLP HTTP uses `6113`/`6213`. Its public service ports are `6101–6104` and `6201–6204`;
dashboard/control ports are `6110–6114` and `6210–6214`.

Umbrine’s resource ports are listed above; all AppHost control listeners are included here.
The HTTP/HTTPS profiles of one AppHost are alternatives, not simultaneous instances.

| AppHost profile | Dashboard HTTPS / HTTP | OTLP gRPC | Resource service |
| --- | --- | --- | --- |
| Local HTTPS | 17208 / 15080 | 21190 | 22018 |
| Local HTTP | — / 15080 | 19021 | 20020 |
| Manual E2E HTTPS | 18208 / 16080 | 22190 | 23018 |
| Manual E2E HTTP | — / 16080 | 20021 | 21020 |
| Manual evals HTTPS | 19208 / 26080 | 32190 | 19018 |

The eval resource-service port moved from `33018` to `19018`: the former was inside this VM’s
outbound ephemeral range (`32768–60999`). This removes an avoidable overlap with transient
outbound sockets; it does not establish the cause of the earlier bind failure. Public portal,
identity, database and dashboard HTTPS addresses are unchanged.

The owner also approved disjoint automatic process/proxyless ranges across both repositories:

| AppHost | Automatic process / proxyless ports |
| --- | --- |
| Full Party local | 10000–10999 |
| Full Party E2E | 11000–11999 |
| Full Party future evals | 12000–12999 reserved |
| Umbrine local | 24000–24999 |
| Umbrine E2E | 25000–25999 |
| Umbrine evals | 27000–27999 |

`ASPIRE_PROXYLESS_ENDPOINT_PORT_RANGE` is a default in each Umbrine C# entrypoint, so native
hosted tests use it too. Full Party configures the native guest host through its run-profile
environment. None of these ranges includes either repository’s fixed listeners or this VM’s
outbound ephemeral range. Public E2E proxy ports remain dynamically allocated. Native Aspire
[port allocation](https://github.com/microsoft/aspire/blob/v13.6.4/src/Aspire.Hosting/Dcp/DcpOptions.cs#L64-L82)
keeps container-internal and automatically allocated executable ports separate from public URLs.
Explicit environment/CLI overrides should retain this disjoint allocation.

The running Full Party local host was preserved; its next normal restart activates its new
range. Container-internal ports may repeat in separate networks, and dynamic OS-assigned proxy
ports still use availability checks. Per-AppHost allocation is not an OS-wide lease. Run one
manual fixed-port instance of each AppHost; parallel native E2E runs obtain free ports.

Verification: all 46 configured fixed listeners are distinct across both repositories and all
six automatic/reserved ranges are disjoint. Umbrine local/evals started alongside the existing
Full Party local host with observed process ports in their assigned ranges; all three portal
login challenges succeeded. The complete isolated browser suite, native offline evals, solution
build, formatting and lint passed. Temporary Umbrine hosts were stopped afterward; Full Party
remained healthy and its staged review snapshot was preserved.

If `dotnet watch` reports that the inotify-instance limit was reached on a shared VM, use
`DOTNET_USE_POLLING_FILE_WATCHER=1 pnpm dev` for that launch. This changes only its watcher;
it does not raise machine limits or require stopping unrelated projects. Observed on
1 November 2026 with the default-watch local AppHost.

## Shared-VM verification resources

This VM also hosts unrelated development. Serialize solution builds, Roslyn formatting,
integration suites and Aspire-hosted browser/eval runs. Build with `-m:1`, then test the matching
artifacts with `--no-build`. Select affected browser journeys; starting the full topology already
adds APIs, Vite servers, a worker, identity/database/storage containers and Chromium.

Before heavy work inspect VM available memory, user-slice tasks and running hosts. Preserve the
user's developer host, unrelated projects and persistent volumes. Compiler/build-server shutdown
affects shared caches and needs coordination. Do not infer a safe budget from CPU affinity alone.

```bash
free -h
systemctl show user-1000.slice -p TasksCurrent -p TasksMax -p MemoryCurrent
cat /sys/fs/cgroup/user.slice/user-1000.slice/pids.events
cat /sys/fs/cgroup/user.slice/user-1000.slice/memory.events
npm --prefix orchestration/local run aspire -- ps --format json
```

Use an owned transient scope with bounded memory/tasks, zero swap and two-CPU affinity for hosted
tests on this VM. A preparation journey has required roughly 5–8 GiB for its entire scope; that
is not one backend process or a guaranteed bound. Admit current full browser runs only with at
least 14 GiB VM availability, an 8 GiB scope and 1000-task cap, then monitor continuously. Keep
at least 5 GiB VM availability and user tasks below 3200; stop only the owned scope on pressure.
Ordinary disposable-PostgreSQL integration runs have used a 4 GiB/600-task scope with at least
8 GiB initial VM availability. Reassess these measured operating limits when topology changes.

An OOM or task-limit refusal makes the run incomplete. Check the completed native result,
`memory.events`, `pids.events` and scope success; a launcher returning zero is insufficient.
Clean up verified owned resources and establish new headroom before retrying. Do not silently
mark unrun tests successful or repeatedly raise limits beside the same developer workload.
Record evidence under ignored artifacts, not append-only documentation. Attribute API RSS/heap,
frontend/compiler/browser and container memory separately before changing service boundaries.

Use `DOTNET_USE_POLLING_FILE_WATCHER=1` for this launch if native watchers exhaust shared inotify
limits. If a forwarded URL becomes inaccessible, compare Aspire resource readiness and direct
VM reachability with client forwarding before resetting tunnels. Capture the failing path; a
forwarding symptom alone establishes neither a database failure nor a memory leak.

## Applying new migrations to a running local stack

The commands below run from the repository root; npm resolves the AppHost relative to
`orchestration/local` because of `--prefix`.

The finite `migrator` runs at AppHost startup. When migration code changes while the AppHost
stays running, build and explicitly run it again before considering the updated backend ready:

```bash
npm --prefix orchestration/local run aspire -- resource migrator rebuild --apphost Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- resource migrator start --apphost Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- describe --apphost Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- logs migrator --apphost Umbrine.Local.AppHost.csproj --non-interactive
```

In the observed Aspire 13.6.4 local run, `rebuild` compiled the completed resource but did not
execute it again. A successful rebuild response therefore did not mean migrations had run.
`start` also acknowledges launch before the finite process finishes. Verify a **new** migrator
start/finish timestamp, `Finished` with exit code zero, and completion of that run. An old
completion line or an already-finished state is insufficient. Aspire `wait` supports healthy/up/down,
not a completed-migration target; inspect the actual finite-process result.

For a schema change, confirm its migration-history entry and the expected table/column using
pgAdmin or a read-only database check. Verify the affected queries using the customer runtime
login so schema grants are checked as well. The backend's connection health check only proves
database connectivity; it does not certify that all module migrations have been applied.
Fresh-database integration/E2E success does not prove a running persistent local database was
updated. Never delete developer volumes as a migration fix. Once any persistent database records
a migration, retain its ID and operations; make subsequent changes in a new forward migration.
Before replacing a supposedly unapplied migration, inspect the actual history and schema of the
persistent local database. A fresh test database cannot establish that it is unapplied elsewhere.

A separate failure observed on 1 November 2026 left a restarted resource at `Starting` with PID
zero, then `FailedToStart`: its log timed out waiting for `/run_session` after 120 seconds.
That run never executed the Migrator. Inspect AppHost/resource logs before retrying; when the
host's run-session coordinator is unresponsive, restart the exact local AppHost with
`pnpm dev:stop` then `pnpm dev` from the repository root, retaining volumes. Do not increase the timeout or
reset the database to address this symptom. Confirm a fresh successful migration and runtime
schema reads after recovery.

After successful migration verification, rebuild the affected backend resource if needed:

```bash
npm --prefix orchestration/local run aspire -- resource server rebuild --apphost Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- wait server --timeout 60 --apphost Umbrine.Local.AppHost.csproj --non-interactive
```

## Local email and existing realms

Both AppHosts include a separate `worker`, using the module outbox and its restricted database role. The server and worker share the Azurite customer keyring so protected invitation payloads survive restarts. The finite migrator owns schema changes and provisions both runtime credentials before either host starts. No broker is needed for this SMTP delivery path.

Mailpit receives application invitations, Growth, planned leave and probation notifications. Open `http://localhost:17025` locally or the `mail` resource in the dashboard; E2E receives a dynamic inbox URL through its endpoint reference. No external mail delivery/forwarding is configured. The worker receives `Email` settings for host/port, TLS, credentials, sender and trusted HTTPS portal origin. Queueing is confirmed immediately; SMTP failures retry without failing the already committed invitation. The server uses the same Mailpit relay for workflow notifications and receives the Growth, Employee and Personnel portal origins for links. The E2E host shortens the notification scan interval to two seconds.

Keycloak registration collects profile and password without a verification email. Local/E2E explicitly select `Oidc:TrustLocalEmail`: a single email from the configured issuer is accepted as recipient proof in Development only. The application rejects this setting outside Development. Production Entra mapping remains deferred; local trust does not configure it. The `profile` and `email` scopes remain required.

A persisted realm is **not** updated by a new JSON import. For a realm from the earlier verification-enabled slice, select `umbrine` in the Keycloak admin console, disable **Verify email** under Realm settings → Login, and clear its Email/SMTP settings. If an account has an explicitly retained `VERIFY_EMAIL` required action, remove that action for the local test account. Sign out and back in to refresh claims. Keep the existing accounts and business data.

After the normal repository/tool installation:

```bash
pnpm dev
# Wait for the Organization portal using the explicitly targeted local host.
npm --prefix orchestration/local run wait
pnpm dev:stop

pnpm test:e2e:install
pnpm test:e2e
```

On a clean Linux runner, install Chromium system dependencies with `pnpm test:e2e:install`
and trust the .NET development certificate with `pnpm test:certs`. The explicit xUnit test in
`Umbrine.BrowserTests` starts Aspire, waits for healthy portals and the worker, then invokes
Playwright directly. Failure status and native reports come from Playwright. Async disposal
cleans up the disposable host on success, failure and cancellation. Browser reports are under
`.artifacts/test-runs/<run-id>/browser/`. See the [testing guide](../docs/architecture/03-testing-and-performance.md#hosted-browser-runner).

The disposable browser and performance AppHosts wait for Aspire resource cleanup at shutdown.
Stopping an entire systemd test scope can interrupt both the AppHost and Aspire's Podman cleanup.
On Linux with Podman selected, the next `pnpm test:e2e`, `pnpm test:performance`, or
`pnpm browser:e2e:start` reclaims marked, abandoned Umbrine test containers and their anonymous
volumes. Select Podman with `ASPIRE_CONTAINER_RUNTIME=podman` or its Unix socket in
`DOCKER_HOST`. Recovery uses the local Podman store and checks that the AppHost and its Aspire
orchestrator have exited. To recover a marked session without starting a test, run
`node eng/aspire-cleanup.mjs` from the repository root. The local developer AppHost uses retained
named volumes.

Select journeys using native .NET test environment options:

```bash
# PRs select existing critical journeys; scheduled/manual full runs retain all regression coverage.
pnpm test:e2e --environment Playwright__Grep=@smoke
pnpm test:e2e --environment Playwright__Test=tests/e2e/sso.spec.ts
pnpm test:e2e --environment 'Playwright__Grep=organization switcher'
pnpm test:e2e --configuration Release --no-build --environment Playwright__Test=authenticated-routes.spec.ts --environment Playwright__RepeatEach=3
pnpm test:e2e --configuration Release --no-build
```

`Playwright__Project` selects a configured browser project; `Playwright__RepeatEach` forwards native
Playwright repetition without retries. Local and CI runs share the same budget, fail-fast behavior
and retained reports; compare `test-results/environment.json` when diagnosing a CI-only failure.
See the [testing guide](../docs/architecture/03-testing-and-performance.md#continuous-integration).
Test origins are required injected
values (`UMBRINE_E2E_ORGANIZATION_ORIGIN`, `UMBRINE_E2E_PERSONNEL_ORIGIN` and
`UMBRINE_E2E_MAIL_ORIGIN`); there is no fallback to developer URLs. Portal navigation, Vite
proxies, email links and identity callbacks use the same native endpoint references.

The JavaScript AppHost lifecycle and shared ownership lock have been removed. Native hosted
runs own independent resources and can coexist with manual sessions. Hosted eval/browser/
parameter checks are xUnit explicit tests: ordinary solution test runs do not launch them.
Manual debugging still uses the pinned CLI or editor, for example:

```bash
npm --prefix orchestration/local run aspire -- start --apphost ../e2e/Umbrine.E2E.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- resource playwright start --apphost ../e2e/Umbrine.E2E.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- stop --apphost ../e2e/Umbrine.E2E.AppHost.csproj --non-interactive
```

A future Azure publishing AppHost belongs alongside these hosts. It is not implemented yet.

Sign in through a portal URL, rather than the Server URL or an arbitrary Vite port. The OIDC
client accepts the exact portal callbacks above. A direct `/auth/login` request on the backend
port constructs a backend callback and Keycloak rejects it with `Invalid parameter: redirect_uri`;
that is separate from a failed portal sign-in. If only one portal fails, inspect the persisted
client’s exact redirect and post-logout URLs against that portal’s public endpoint. A JSON realm
import does not update an existing realm; add the missing exact callbacks without replacing the
client, changing its secret or deleting accounts/volumes. The 29 October local repair added the
missing Hiring callbacks while preserving the Organization/Personnel callbacks and all data.
Browser preparation now clears only application cookies between portals to verify each real OIDC
round trip; sharing an existing application cookie would hide this configuration error.

## Personnel portal

Open `https://localhost:17445` locally; E2E receives a dynamic portal URL. The Organization portal links to the same selected organization in Personnel. Business-grant administrators assign **View people** or **Manage people** in Organization; these permissions are independent of technical administration. The Server uses one restricted `umbrine_customer` connection across its selected modules; the finite Migrator applies both schemas and module-owned grants before runtime startup. The email Worker keeps a separate restricted login. Orchestration supplies complete connection strings; runtime hosts do not merge passwords separately.

Fresh Keycloak imports allow Organization, Personnel, Hiring, Growth, Employee, and Projects portals. Existing local realms are not updated by import: retain the Organization callback and add `https://localhost:17445/signin-oidc` to the `umbrine-customer` client's valid redirect URIs. Under valid post-logout redirect URIs, retain `https://localhost:17443/signout-callback-oidc` and add `https://localhost:17445/signout-callback-oidc`. Keep the existing client secret and all accounts. Also add `https://localhost:17446/signin-oidc` and `https://localhost:17446/signout-callback-oidc` for Hiring. For Employee, add `https://localhost:17451/signin-oidc` to the same client's valid redirect URIs and `https://localhost:17451/signout-callback-oidc` to its valid post-logout redirect URIs. Both manual and native-hosted E2E inject their allocated endpoint URLs into the disposable realm import.

## Projects portal

Open the Projects workspace from the Apps menu or use `https://localhost:17452` locally. Use
Organization business grants to grant **Manage customer accounts and projects** and **Manage
project assignments** independently.

For a persisted local realm, add `https://localhost:17452/signin-oidc` to the
`umbrine-customer` client's valid redirect URIs and `https://localhost:17452/signout-callback-oidc`
to its valid post-logout redirect URIs. Retain the existing redirect URIs, client secret and accounts.
Fresh disposable E2E realms receive the Projects callbacks automatically.

## Growth portal

Open `https://localhost:17449` locally. Growth uses the shared customer API and identity client;
the Apps menu links to the selected organization. Assign **View Growth framework** or
**Maintain Growth framework** through Organization business grants to read or author skills,
target profiles and tags. Technical administration alone does not grant framework access.

For a persisted local realm, retain its existing callbacks and add
`https://localhost:17449/signin-oidc` to valid redirect URIs and
`https://localhost:17449/signout-callback-oidc` to valid post-logout redirect URIs. Apply the
Growth schema through the finite migrator using the existing migration workflow above.
Fresh disposable E2E realms and databases receive both configurations automatically.
See the [framework implementation](../docs/growth/03-framework-implementation.md) for the
delivered increment and remaining roadmap/PPR boundary.

## Hiring and inference

The shared topology now composes `hiring-portal` beside Organization and Personnel, and passes
all four public origins to their application menus. E2E readiness includes the Hiring portal.
The finite Playwright resource receives its native endpoint reference.

E2E explicitly selects a deterministic inference transport with real persisted allowance enforcement, restricted to
Development. It receives no provider credentials and makes no paid calls. Local does not select
this mode. Real manual assistance uses OpenAI by default, with the `openai-api-key` Aspire
secret parameter and an explicit Server organization allowance. `Inference:Enabled=false`
disables local credential injection; `Inference:Provider=Foundry` selects the retained Azure path,
as described in
[criterion authoring](../docs/hiring/03-criterion-authoring-implementation.md#inference-configuration-and-allowances).
Use the documented finite-migrator execution when updating an existing developer database;
building the migrator alone does not apply the new Hiring/inference schemas.

## Workforce allowance administration

Local orchestration includes the separate [Umbral workforce portal](../docs/operator/03-first-administration-slice.md)
at <https://localhost:17447> and Operator host (HTTPS 17448 / HTTP 17090). The customer Apps menu
omits this portal. The separate `umbrine-workforce` realm disables public registration; the finite
local bootstrap user is `workforce-admin`, with its generated/persisted `workforce-admin-password`
Aspire parameter. Realm import does not rotate existing credentials.

The separate `operator-runtime-password` provisions `umbrine_operator` with only safe organization
lookup, policy administration and append-only policy history grants. The workforce key ring uses
its own `operator-keys` container and application name. Provider secrets are not forwarded to it.
E2E adds disposable staff admin/reader/outsider accounts and dynamically allocated endpoints;
the workforce browser tests and Hiring funding helper use the real staff host, not SQL grants.

### Realm imports with persisted Keycloak data

Local Keycloak mounts the current realm JSON directory read-only at `/opt/keycloak/data/import`,
separately from its persisted `/opt/keycloak/data` volume. Aspire's copy-based `WithRealmImport`
can leave new files hidden behind an already populated data volume. This caused workforce
OIDC discovery to return 404 and `/auth/login` to return 500 even though Keycloak was healthy.
The independent bind mount makes new realm definitions visible on restart; Keycloak skips
existing realms and imports missing ones without resetting customer identities. Disposable
E2E retains the native copy-based import. A model-only regression check inspects the local
composition without starting containers or opening the developer database.

Realm discovery for both customer and workforce is part of the identity resource's native HTTP
health checks. Dependent APIs/portals must wait for those checks rather than treating Keycloak's
process readiness as proof of imported realms. CI checks import filenames against declared realm
names and verifies the persistent local import mount without starting developer containers.
Fresh E2E browser checks remain separate from that persisted-local composition check.

## PostgreSQL integration host

`orchestration/integration` starts one disposable PostgreSQL server for the xUnit collection.
The fixture creates the test database and runs the production migrator. Focused HTTP tests
use `WebApplicationFactory`. `pnpm test:integration` selects the Nx integration target.
An existing disposable PostgreSQL server can be supplied through `UMBRINE_TEST_POSTGRES`.

## Backend performance host

`orchestration/performance` is a disposable backend-only AppHost with dynamic endpoints and
its own automatic process-port range, 28000–28999. It starts the customer API, migrator,
PostgreSQL, Azurite and the E2E customer identity realm; the direct backend callback is valid
only in this topology. It starts no portal dev servers or email worker. Run it through
`pnpm test:performance --no-build` after a Release build. The test project prepares OIDC
fixtures, explicitly starts the pinned Aspire-managed k6 containers, and verifies persisted
outcomes. The default smoke profile runs Hiring criteria, Personnel profiles and Growth reviews.
Select workload, profile and data size through the native test environment. The optional live
dashboard uses an Aspire-allocated host port during measurement, and both phases export native
HTML. Enable the Aspire dashboard separately with `Performance__AspireDashboard=true`. See the
[performance guide](../docs/architecture/03-testing-and-performance.md#backend-performance-baseline)
for reports and resource limits.
