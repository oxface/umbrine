# Orchestration

`local/` owns the C# development AppHost and an independent npm-locked Aspire CLI.
Install it with `npm ci --prefix orchestration/local`, then use `pnpm dev` from the
repository root. Application dependencies remain in the pnpm workspace; the AppHost
runs the Vite resource with pnpm installation disabled after the root install.

The repository root [aspire.config.json](../aspire.config.json) selects the local AppHost by
default. The two former AppHost-local selection files were redundant and have been removed.
An explicit `--apphost` argument overrides the default; Playwright always supplies the E2E
project path, so automated tests never switch to developer resources because of this default.

The shared [.vscode/launch.json](../.vscode/launch.json) uses the Aspire extension's debugger:

- **Aspire: Launch default AppHost** starts from the workspace root and follows the root config.
- **Aspire: Launch E2E AppHost** selects the E2E project explicitly for manual debugging.

Install the Microsoft Aspire extension to use these F5 entries. The extension discovers its
CLI installation; the repository's npm scripts use the separately pinned npm CLI. Project
`Properties/launchSettings.json` files retain dashboard/telemetry ports and environment values.
The editor launch file selects a host; it does not duplicate those runtime profiles. Use
`pnpm test:e2e` for automated journeys, which own the disposable stack and lifecycle lock.

Both AppHosts are SDK-style C# projects in `Umbrine.slnx`, under the `orchestration`
solution folder, with standard `Properties/launchSettings.json` files. Open that solution
in VS Code/C# Dev Kit for project-aware editing and navigation. Runnable backend projects
are explicit AppHost project references; the SDK generates their typed `Projects.*` metadata.
The npm CLI still owns start/stop, DCP and dashboard versions. Aspire CLI 13.6.4 requires
a plain central `Aspire.Hosting.AppHost` version (`13.6.4`); exact-range syntax such as
`[13.6.4]` builds but fails CLI version parsing. Dependency locks fix the resolved version.

`packages.lock.json` remains required for both AppHosts and the shared library. These are
current NuGet dependency locks regenerated for the SDK projects, not file-based remnants.
They inherit `RestorePackagesWithLockFile` from `Directory.Build.props`; CI validates them
with `dotnet restore Umbrine.slnx --locked-mode`. Central package versions specify direct
requirements, while each project's lock also records the resolved transitive graph and hashes.

`shared/Umbrine.Orchestration.csproj` is a regular class library shared by both hosts,
marked `IsAspireProjectResource="false"` so Aspire does not treat it as a runnable service.
Its wiring is split into:

- `UmbrineTopology.cs`: explicit composition of the current application graph.
- `Infrastructure.cs`: PostgreSQL, pgAdmin, runtime credentials and Azurite.
- `CustomerApplications.cs`: finite Migrator, customer backend and Organization portal.
- `Identity.cs`: Keycloak and the portal's OIDC callbacks.
- `AppHostProfile.cs`: local/E2E ports, database name and persistence choices.

The frontend resource is named **`organization-portal`**. Local commands and Playwright
readiness checks use that name. To add another portal, add its application-specific wiring
and compose it explicitly in `UmbrineTopology`, allocate local/E2E ports in the profile,
and configure its identity client/callbacks. Add new runnable .NET projects as AppHost project
references; keep shared library references marked as libraries.

`local/` persists PostgreSQL, Keycloak, Azurite and generated secret parameters, and includes
pgAdmin; open its dynamically assigned endpoint from the Aspire dashboard. Existing explicit
volume names and UserSecrets IDs preserve development state across project/layout changes.
They are development identities, not deployment names.

`e2e/` owns a disposable stack for Playwright Test: its own PostgreSQL container and
`umbrine_e2e` database, Keycloak realm import, Azurite/keyring and generated secrets.
It uses the same finite migrator and application wiring without persistent volumes or
pgAdmin. The development stack can remain running while tests execute.

| Endpoint | Local | E2E |
| --- | --- | --- |
| Organization portal HTTPS | 17443 | 18443 |
| Backend HTTPS | 17444 | 18444 |
| Keycloak HTTP | 17081 | 18081 |
| Aspire dashboard HTTPS | 17208 | 18208 |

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
`pnpm exec playwright install --with-deps chromium`. Playwright starts the E2E AppHost,
waits for the frontend, runs against the real OIDC provider and stops its owned stack
on completion or startup failure. Traces and screenshots are retained on failure;
CI uploads them. PostgreSQL integration/architecture checks remain xUnit-MTP tests.

An exclusive `.artifacts/e2e-run.lock/owner.json` records the owning process and AppHost.
A second run refuses the lock or occupied E2E ports; it never reuses developer data.
If an interrupted process leaves a lock, inspect its owner, verify the process has ended,
and stop that exact E2E AppHost before removing the stale lock. Failed stop operations
retain the lock. When managing a host manually, always target it explicitly, for example:

```bash
npm --prefix orchestration/local run aspire -- stop --apphost ../e2e/Umbrine.E2E.AppHost.csproj --non-interactive
```

A future Azure publishing AppHost belongs alongside these hosts. It is not implemented yet.
