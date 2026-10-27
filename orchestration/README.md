# Orchestration

`local/` owns the C# development AppHost and an independent npm-locked Aspire CLI.
Install it with `npm ci --prefix orchestration/local`, then use `pnpm dev` from the
repository root. Application dependencies remain in the pnpm workspace; the AppHost
runs the Vite resource with pnpm installation disabled after the root install.

`shared/UmbrineTopology.cs` wires the selected resources for both C# AppHosts, included
using the native SDK `#:include` directive. `local/` persists PostgreSQL, Keycloak,
Azurite and generated secret parameters, and includes pgAdmin; open its dynamically
assigned endpoint from the Aspire dashboard. Existing explicit volume names preserve
data across the earlier AppHost move; they are development identities, not deployment names.

`e2e/` owns a disposable stack for Playwright Test: its own PostgreSQL container and
`umbrine_e2e` database, Keycloak realm import, Azurite/keyring and generated secrets.
It uses the same finite migrator and application wiring without persistent volumes or
pgAdmin. The development stack can remain running while tests execute.

| Endpoint | Local | E2E |
| --- | --- | --- |
| Frontend HTTPS | 17443 | 18443 |
| Backend HTTPS | 17444 | 18444 |
| Keycloak HTTP | 17081 | 18081 |
| Aspire dashboard HTTPS | 17208 | 18208 |

After the normal repository/tool installation:

```bash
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
npm --prefix orchestration/local run aspire -- stop --apphost ../e2e/apphost.cs --non-interactive
```

A future Azure publishing AppHost belongs alongside these hosts. It is not implemented yet.
