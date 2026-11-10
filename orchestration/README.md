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
a plain central `Aspire.Hosting.AppHost` version (`13.6.4`); exact-range syntax such as
`[13.6.4]` builds but fails CLI version parsing. Dependency locks fix the resolved version.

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
- `CustomerApplications.cs`: finite Migrator, customer backend and Organization/Personnel/Hiring portals.
- `Identity.cs`: Keycloak and each portal's exact OIDC callbacks.
- `Mail.cs`: shared Mailpit inbox, application SMTP settings and configured invitation-link origin.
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

Run one resource-heavy verification operation at a time. Solution compilation, Roslyn formatting,
full integration suites and Aspire-hosted browser/evaluation tests share the VM's task and memory
budget with developer hosts, language servers and other repositories. Finish a build before
starting hosted tests so their running binaries also remain stable. Use `-m:1` for solution builds
and `--no-build` for test runs after the corresponding build. Independent lightweight reads can
still run together. Check active hosts before starting another temporary stack, preserve other
projects and dispose the temporary host owned by a completed test.

The isolated E2E database, realm, resource identities and allocated endpoints are independent of
local development. A dedicated test window is a resource-budget measure, not a requirement to
release shared local ports. The current hosted journey starts the full topology even when only
Hiring is selected; future narrower resource profiles could reduce that cost. Stopping the
developer host requires the user's authorization. A failed local startup must be diagnosed from
its own error and current port/process state rather than attributed to E2E without evidence.

On 10 November, an ordinary local CLI startup reproduced an independent watcher failure before
the AppHost ran: `dotnet watch` reported the configured inotify-instance limit of 128 (or an open
file-descriptor limit). Passing `DOTNET_USE_POLLING_FILE_WATCHER=1` to the outer CLI process
allowed startup, healthy Hiring/Server readiness and successful migration completion with the
same data and ports. The variable in the AppHost's launch profile was too late to configure that
outer watcher. The npm `start`/`aspire` scripts now use `cross-env`, and VS Code Aspire launch
configurations set the same variable. Hot reload remains enabled; polling can delay detection
slightly. This uses [.NET's documented polling watcher](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-watch#environment-variables)
without changing shared kernel limits. The diagnostic local host was stopped normally afterward,
retaining all volumes. A VS Code debugger-attached run still requires manual confirmation.

The user's clarified symptom is an inaccessible forwarded URL that recovers after removing port
forwarding and restarting, with no visible startup exception. The reproduced watcher failure does
not establish the cause of that symptom. Remote-agent logs contain `ECONNREFUSED` for dashboard
port 17208 while local Umbrine was stopped; that is insufficient evidence of a stale tunnel.
At the next failure, compare Aspire resource readiness and direct VM reachability with the
client-side forwarded address before resetting forwarding. Check its actual local port as well:
[VS Code can choose another local port when the requested one is occupied](https://code.visualstudio.com/docs/remote/ssh#temporarily-forwarding-a-port).
Keep this forwarding issue unresolved until the failing path is captured; no tunnel repair or
database reset has been verified as a fix.

On 5 November 2026, the user slice had `TasksMax=3746`, a peak of 3747 tasks, and a cumulative
`pids.events` maximum counter of 779. The same slice recorded no memory-cgroup OOM events or
OOM kills, and the readable kernel journal had no OOM-killer entry. The Aspire extension log
at 09:55:39 UTC recorded `System.OutOfMemoryException` in `Thread.StartCore` for a Full Party
E2E `describe --follow` process. An Aspire guest-host log at 09:52:48 UTC also recorded
`Out of memory` and `Win32Exception (11)` while starting npm (`Resource temporarily unavailable`).
These are consistent with the observed shared task-limit exhaustion, not evidence of an
Umbrine business-process heap leak. Umbrine verification overlapped other work during that window.
The user later stopped the local VS Code debug session; its disappearance was not a confirmed
kernel kill.

Memory pressure was substantial too: the user slice's recorded memory peak was about 22.4 GiB
on a VM with 23.3 GiB RAM; almost all 3.8 GiB swap remained occupied after the incident. These
are host-wide/slice observations, not measured memory attribution to a single test or application.

Read current limits/counters and the debug exception before treating an OOM report as heap growth:

```bash
systemctl show user-1000.slice -p TasksCurrent -p TasksMax -p MemoryCurrent -p MemoryPeak
cat /sys/fs/cgroup/user.slice/user-1000.slice/pids.events
cat /sys/fs/cgroup/user.slice/user-1000.slice/memory.events
free -h
```

Counters are cumulative; compare before/after values when investigating a later occurrence.
VS Code/Aspire logs distinguish thread-creation failures from managed heap allocation failures.
Reduce overlapping verification first. Coordinate any machine-limit changes or shared compiler
shutdown with the user; those affect other repositories. A managed `OutOfMemoryException` alone
does not establish that the kernel killed an application.

On 6 November, an agent-owned hosted browser run also aborted with `Out of memory`. A nearby
snapshot showed about 19 GiB RAM in use, nearly full swap and 3467 tasks. The cumulative task-limit
refusal counter was 3096, while memory-cgroup OOM/kill counters remained zero; these observations
do not identify the exact allocation or thread creation that failed. Smaller browser selections
with two-CPU affinity passed afterward. This is a mitigation, not evidence of a safe memory bound.
The aborted run left an orphaned E2E Operator process, subsequently identified by its executable,
E2E environment marker and endpoints, and terminated gracefully. Developer processes were retained.

An OOM or task-limit refusal is a stop condition for further hosted verification. Inspect and
clean up only the failed run's verified resources, then defer another stack until adequate
headroom is established. Do not repeatedly retry full hosts alongside active developer stacks.
Even a single serialized E2E run adds four Vite servers, APIs, a worker, identity/database/storage
containers and Chromium. `DOTNET_PROCESSOR_COUNT=2` does not bound the whole stack's memory or its
non-.NET processes. CPU affinity alone is not a resource-admission policy. Continue lightweight
checks where safe and report deferred browser verification explicitly; never stop another
project or the developer host to make room without authorization.

A subsequent isolated preparation attempt enforced a transient test scope budget of 5 GiB RAM,
no swap, 800 tasks and two CPUs. That budget was insufficient for the current full E2E stack:
the scope reported `oom-kill` before the journey completed. Monitored VM-wide available memory
stayed above 5.35 GiB and the developer stack was retained. The scope launcher nevertheless
returned zero. Verification must require a completed native/browser test result and a successful
scope result; a launcher's exit code alone cannot establish a pass. Record this attempt as failed,
clean up the owned scope and defer further runs until a dedicated window or lighter profile is
available. Do not raise budgets and repeat beside the same active developer stack.

The preparation journey subsequently completed in a dedicated window after the user stopped
Umbrine's local developer host. A transient scope enforced 8 GiB RAM, zero swap, 1000 tasks and
two CPUs; the native test reported one success and zero failures. Its observed scope peak was
5.41 GiB, monitored VM-wide available memory stayed above 11.71 GiB, and the user slice peaked at
2087 tasks during monitoring. No scope OOM, task-limit refusal or pressure cancellation occurred.
The test scope became inactive and temporary containers exited. Full Party was retained. This is
one measured preparation journey, not a guaranteed budget for all E2E/evaluation suites. Retain
VM-pressure monitoring and verify completed native results alongside scope status.

On 7 November the extended preparation/session workspace journey completed in an isolated native
host with the same 8 GiB/zero-swap/1000-task/two-CPU scope. Its recorded scope peak was 7.68 GiB;
monitored VM availability stayed above 8.15 GiB and user tasks peaked at 2048. Native completion
and scope success were confirmed, with no observed OOM or task-limit refusal. This higher peak
supersedes using the earlier 5.41 GiB observation to estimate this journey's current needs; neither
measurement is a guaranteed bound. Keep pressure monitoring and admit later runs against current
headroom. No manually running AppHosts were reported before this run.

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

Mailpit receives application invitations only. Open `http://localhost:17025` locally or the `mail` resource in the dashboard; E2E receives a dynamic inbox URL through its endpoint reference. No external mail delivery/forwarding is configured. The worker receives `Email` settings for host/port, TLS, credentials, sender and trusted HTTPS portal origin. Queueing is confirmed immediately; SMTP failures retry without failing the already committed invitation.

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

On a clean Linux runner, install browser system dependencies with
`pnpm exec playwright install --with-deps chromium`. The explicit xUnit test builds and starts
the E2E AppHost through `Aspire.Hosting.Testing`, waits for portal/worker readiness and starts
the finite `playwright` resource. Native resource notifications supply its terminal exit code;
a failing Playwright process fails the xUnit test. Async disposal cleans up that instance on
success, failure or cancellation. Traces/screenshots remain under `test-results/`; CI's HTML
report remains under `playwright-report/` and is uploaded on failure.

Select journeys using native .NET test environment options:

```bash
pnpm test:e2e --environment Playwright__Test=tests/e2e/sso.spec.ts
pnpm test:e2e --environment 'Playwright__Grep=organization switcher'
pnpm test:e2e --configuration Release --no-build
```

`Playwright__Project` selects a configured browser project. Test origins are required injected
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

Fresh Keycloak imports allow Organization, Personnel and Hiring portals. Existing local realms are not updated by import: retain the Organization callback and add `https://localhost:17445/signin-oidc` to the `umbrine-customer` client's valid redirect URIs. Under valid post-logout redirect URIs, retain `https://localhost:17443/signout-callback-oidc` and add `https://localhost:17445/signout-callback-oidc`. Keep the existing client secret and all accounts. Also add `https://localhost:17446/signin-oidc` and `https://localhost:17446/signout-callback-oidc` for Hiring. Both manual and native-hosted E2E inject their allocated endpoint URLs into the disposable realm import.

## Hiring and inference

The shared topology now composes `hiring-portal` beside Organization and Personnel, and passes
all three public origins to their application menus. E2E readiness includes the Hiring portal.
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
