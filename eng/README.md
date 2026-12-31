# Repository engineering

`eng/` holds repository build, verification and maintenance tooling. Policy lives in
[testing and performance](../docs/architecture/03-testing-and-performance.md); local setup and
hook behaviour live in the [foundation guide](../docs/architecture/implementation/03-foundation-implementation.md#git-hooks).
`project.json` exposes uncached, serialized repository targets and evaluation presets through Nx
(`repository:evals-{offline,smoke,regression,calibrate}`); root pnpm scripts remain the entry points.

| Tooling | Responsibility | Entry point |
| --- | --- | --- |
| `repository/ci/` | CI selection, Nx affected journey projects, workspace checks, browser batches and required-job/browser-report reconciliation. The [CI policy](../docs/architecture/03-testing-and-performance.md#continuous-integration) owns scope and fallbacks. | `pnpm ci:plan --path <path>`, `pnpm ci:verify` |
| `repository/hooks/` | Lefthook scripts: staged-snapshot checks and pushed commit history. See [Git hooks](../docs/architecture/implementation/03-foundation-implementation.md#git-hooks). | `pnpm hooks:install` |
| `repository/workflows/` | Workflow policy tests: action pins, release workflow and the shared validation gate. | `pnpm test:repository` |
| `repository/build/` | Product version and source identity for portals and .NET, and the frontend build-environment fingerprint. See [version handling](../docs/architecture/implementation/03-version-handling.md). | `pnpm version:check` |
| `repository/git-fixture.mjs` | Removes inherited `GIT_*` variables for tests that create or query Git repositories. | Imported first by those tests |
| `run-suites.mjs`, `run-eval.mjs`, `run-offline-evals.mjs`, `run-benchmarks.mjs` | Entry points for the .NET suites, affected browser batches, evaluations and the combined performance run. In CI they also prepare the runner for a hosted suite. | `pnpm test`, `pnpm test:integration`, `pnpm test:app`, `pnpm test:affected`, `pnpm test:e2e`, `pnpm test:eval`, `pnpm perf` |
| `integration-shards.mjs` | Divides the integration tests between the [two CI jobs](../docs/architecture/03-testing-and-performance.md#integration-test-shards). | `pnpm test:integration` |
| `performance/` | Business workflow load profiles, synthetic HTTP fixtures, native reports and persisted-outcome verification. See the [performance baseline](../docs/architecture/03-testing-and-performance.md#backend-performance-baseline). | `pnpm test:performance` |
| `browser-review/` | E2E browser login, disposable fixtures, session checks and a Playwright CLI opener. See the [browser workflow](../docs/architecture/implementation/03-browser-review-workflow.md). | `pnpm browser:open` |
| `dev-https.mjs` | Certificate provisioning and verified TLS environment for hosted suites. | `pnpm test:certs` |
| `aspire-cleanup.mjs` | Removes containers that earlier disposable Aspire test sessions abandoned when their owner process ended. | `pnpm test:e2e`, `pnpm test:performance` |
| `generate-api.mjs` | Frontend API types from native .NET OpenAPI; `--check` detects drift without writing. | `pnpm generate:api`, `pnpm generate:api:check` |

`pnpm test:repository` runs every `eng/**/*.test.mjs`. The older CI workflows select affected type checks,
frontend unit tests and Debug architecture smoke tests; the ready release PR, the nightly run and
manual Full validation run Release builds and hosted journeys through the nine native Aspire
browser projects in `tests/e2e/`, executed by `Umbrine.Browser.SystemTests`. `Umbrine.HostedEvals.Tests`
owns the hosted evaluation lifecycle; the native evaluator remains in `Umbrine.InferenceEvals`.
Local setup and CI restore NuGet packages from committed dependency locks.
