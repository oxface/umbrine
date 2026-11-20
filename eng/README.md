# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

`project.json` exposes uncached, serialized repository targets and evaluation presets through Nx.
Root pnpm commands remain the entry points for common work; agent-specific evaluation settings
are Nx configurations on `repository:evals-{offline,smoke,regression,calibrate}`.

- `gloaming.json`, `prepare-gloaming.mjs`: version/manifest pin and SHA256 verification of the immutable Gloaming delivery retained in `vendor/gloaming/`. No source build or archive rewriting.
- `check-staged.mjs`: checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `run-suites.mjs`: shared Nx entry point for .NET tests, affected browser batches, direct evals, and the combined performance run. Aspire manages disposable PostgreSQL through the integration test fixture.
- `ci/`: CI coverage policy, native Nx affected journey projects, selected workspace checks and required-job/browser-result reconciliation. Eight `e2e-*` projects share the uncached `batch` target implementation in `nx.json` and delegate to the native Aspire runner. PRs run affected smoke cases and manual dispatch can run complete journeys. Run `pnpm test:ci` for regressions, `pnpm ci:plan --path <repository-relative-path>` to preview and `pnpm ci:verify` to reconcile retained reports. The [testing guide](../docs/architecture/03-testing-and-performance.md#continuous-integration) owns scope, task caching and fallback policy.
- `performance/`: selectable business workflows/load profiles, synthetic HTTP fixtures, native HTML reports and persisted-outcome verification. The performance test project controls k6 phases. Aspire manages the pinned k6 image, API and infrastructure; see [testing and performance](../docs/architecture/03-testing-and-performance.md#backend-performance-baseline).
- `dev-https.mjs`: shared certificate provisioning and verified TLS environment for hosted suite commands.
- The Playwright journeys live in `tests/e2e/` and execute through `Umbrine.BrowserTests`.
- `Umbrine.HostedEvalTests` owns the hosted evaluation lifecycle and profile tests. The native evaluator remains in `Umbrine.InferenceEvals`.
- `browser-review/`: E2E browser login, disposable business fixtures, environment/session checks and a Playwright CLI opener. Aspire owns lifecycle; requested local reviews use manual sign-in in a separate browser. See the [browser workflow](../docs/architecture/implementation/03-browser-review-workflow.md).

Local setup and CI use the same retained package archives and dependency locks. A sibling Gloaming checkout is not required.
See the [implementation guide](../docs/architecture/implementation/03-foundation-implementation.md) for commands.
