# Orchestration

The [Foundry/eval guide](../docs/architecture/implementation/03-inference-evals-implementation.md) covers the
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

- **Aspire: Launch default AppHost** starts from the workspace root and follows the root config.
- **Aspire: Launch E2E AppHost** selects the E2E project explicitly for manual debugging.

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
- `AppHostProfile.cs`: local/E2E ports, database name and persistence choices.

The frontend resource is named **`organization-portal`**. Local commands and Playwright
readiness checks use that name. To add another portal, add its application-specific wiring
and compose it explicitly in `UmbrineTopology`, allocate local/E2E ports in the profile,
and configure its identity client/callbacks. `AddViteApp` creates one endpoint named `http`;
`WithHttpsDeveloperCertificate` upgrades that endpoint to HTTPS. Set its stable port with
`WithEndpoint("http", ...)`, and reference that same endpoint for callbacks, app links and
invitation origins. Adding a separate HTTPS endpoint advertises an unused second port: Vite
only listens on one. Each portal should advertise exactly one HTTPS URL in the dashboard.
Add new runnable .NET projects as AppHost project
references; keep shared library references marked as libraries.

`local/` persists PostgreSQL, Keycloak, Azurite and generated secret parameters, and includes
pgAdmin; open its dynamically assigned endpoint from the Aspire dashboard. Existing explicit
volume names and UserSecrets IDs preserve development state across project/layout changes.
They are development identities, not deployment names.

`e2e/` owns a disposable stack for Playwright Test: its own PostgreSQL container and
`umbrine_e2e` database, Keycloak realm import, Azurite/keyring and generated secrets.
It uses the same finite migrator and application wiring without persistent volumes or
pgAdmin. It also declares an explicitly started Playwright executable resource. The development
stack can remain running while tests execute.

The following ports apply to manual CLI/editor launches. Native test hosting randomizes ports
and injects the resulting portal/mail origins into Playwright; the test dashboard is disabled.

| Endpoint | Local | Manual E2E |
| --- | --- | --- |
| Organization portal HTTPS | 17443 | 18443 |
| Backend HTTPS | 17444 | 18444 |
| Personnel portal HTTPS | 17445 | 18445 |
| Hiring portal HTTPS | 17446 | 18446 |
| Keycloak HTTP | 17081 | 18081 |
| Mailpit HTTP inbox | 17025 | 18025 |
| Aspire dashboard HTTPS | 17208 | 18208 |

## Applying new migrations to a running local stack

The finite `migrator` runs at AppHost startup. When migration code changes while the AppHost
stays running, build and explicitly run it again before considering the updated backend ready:

```bash
npm --prefix orchestration/local run aspire -- resource migrator rebuild --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- resource migrator start --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- describe --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- logs migrator --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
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
updated. Never delete developer volumes as a migration fix.

After successful migration verification, rebuild the affected backend resource if needed:

```bash
npm --prefix orchestration/local run aspire -- resource server rebuild --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
npm --prefix orchestration/local run aspire -- wait server --timeout 60 --apphost orchestration/local/Umbrine.Local.AppHost.csproj --non-interactive
```

## Local email and existing realms

Both AppHosts include a separate `worker`, using the module outbox and its restricted database role. The server and worker share the Azurite customer keyring so protected invitation payloads survive restarts. The finite migrator owns schema changes and provisions both runtime credentials before either host starts. No broker is needed for this SMTP delivery path.

Mailpit receives application invitations only. Open `http://localhost:17025` locally or the `mail` resource in the dashboard; E2E uses port 18025. No external mail delivery/forwarding is configured. The worker receives `Email` settings for host/port, TLS, credentials, sender and trusted HTTPS portal origin. Queueing is confirmed immediately; SMTP failures retry without failing the already committed invitation.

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
that is separate from a failed portal sign-in. To diagnose a recurrence, correlate the Server
error with the identity resource's `PUSHED_AUTHORIZATION_REQUEST_ERROR` and its `redirect_uri`.

## Personnel portal

Open `https://localhost:17445` locally; E2E owns port 18445. The Organization portal links to the same selected organization in Personnel. Business-grant administrators assign **View people** or **Manage people** in Organization; these permissions are independent of technical administration. The Server uses one restricted `umbrine_customer` connection across its selected modules; the finite Migrator applies both schemas and module-owned grants before runtime startup. The email Worker keeps a separate restricted login. Orchestration supplies complete connection strings; runtime hosts do not merge passwords separately.

Fresh Keycloak imports allow Organization, Personnel and Hiring portals. Existing local realms are not updated by import: retain the Organization callback and add `https://localhost:17445/signin-oidc` to the `umbrine-customer` client's valid redirect URIs. Under valid post-logout redirect URIs, retain `https://localhost:17443/signout-callback-oidc` and add `https://localhost:17445/signout-callback-oidc`. Keep the existing client secret and all accounts. Also add `https://localhost:17446/signin-oidc` and `https://localhost:17446/signout-callback-oidc` for Hiring. The equivalent manual E2E addresses use 18443/18445/18446; native hosted tests inject randomized endpoints into their disposable realm import.

## Hiring and inference

The shared topology now composes `hiring-portal` beside Organization and Personnel, and passes
all three public origins to their application menus. E2E readiness includes the Hiring portal.
The finite Playwright resource receives its native endpoint reference.

E2E explicitly selects a deterministic inference client/allowance double, restricted to
Development. It receives no Foundry credentials and makes no paid calls. Local does not select
this mode. Real manual assistance needs `Foundry:Enabled=true`, the existing local Aspire
Foundry parameters and an explicit Server organization allowance, as described in
[criterion authoring](../docs/hiring/03-criterion-authoring-implementation.md#inference-configuration-and-allowances).
Use the documented finite-migrator execution when updating an existing developer database;
building the migrator alone does not apply the new Hiring/inference schemas.
