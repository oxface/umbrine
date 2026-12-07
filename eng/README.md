# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

`project.json` exposes uncached, serialized repository targets and evaluation presets through Nx.
Root pnpm commands remain the entry points for common work; agent-specific evaluation settings
are Nx configurations on `repository:evals-{offline,smoke,regression,calibrate}`.

- `build-info.ts`: reads the product version from `Version.props`, stamps portal HTML/build manifests and checks release inputs. `pnpm version:check` prints identity; `pnpm test:version` compares it with native .NET metadata. `pnpm release:check` requires a committed candidate or stable product version; see [version handling](../docs/architecture/implementation/03-version-handling.md).
- `hooks/`: Lefthook scripts. `pre-commit/check-staged.mjs` checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot; `pre-push/commit-history.mjs` checks the pushed commit range with commitlint.
- `nuget-lockfiles.mjs`: shared solution-wide lock refresh/check and bounded Dependabot repair. `pnpm deps:nuget:refresh` refreshes then verifies locks without staging; `pnpm deps:nuget:check` requires the committed dependency graph. The [testing guide](../docs/architecture/03-testing-and-performance.md#nuget-lock-maintenance) owns automation and trust boundaries.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `run-suites.mjs`: shared Nx entry point for .NET tests, affected browser batches, direct evals, and the combined performance run. Aspire manages disposable PostgreSQL through the integration test fixture.
- `ci/`: CI coverage policy, native Nx affected journey projects, selected workspace checks and required-job/browser-result reconciliation. PRs use affected type checks, frontend unit tests and Debug architecture smoke tests. Manual dispatch handles Release builds and hosted journeys through the eight native Aspire browser projects. Run `pnpm test:ci` for regressions, `pnpm ci:plan --path <repository-relative-path>` to preview and `pnpm ci:verify` to reconcile retained reports. The [testing guide](../docs/architecture/03-testing-and-performance.md#continuous-integration) owns scope, task caching and fallback policy.
- `performance/`: selectable business workflows/load profiles, synthetic HTTP fixtures, native HTML reports and persisted-outcome verification. The performance test project controls k6 phases. Aspire manages the pinned k6 image, API and infrastructure; see [testing and performance](../docs/architecture/03-testing-and-performance.md#backend-performance-baseline).
- `dev-https.mjs`: shared certificate provisioning and verified TLS environment for hosted suite commands.
- The Playwright journeys live in `tests/e2e/` and execute through `Umbrine.BrowserTests`.
- `Umbrine.HostedEvalTests` owns the hosted evaluation lifecycle and profile tests. The native evaluator remains in `Umbrine.InferenceEvals`.
- `browser-review/`: E2E browser login, disposable business fixtures, environment/session checks and a Playwright CLI opener. Aspire owns lifecycle; requested local reviews use manual sign-in in a separate browser. See the [browser workflow](../docs/architecture/implementation/03-browser-review-workflow.md).

Local setup and CI restore published NuGet packages using committed dependency locks.
See the [implementation guide](../docs/architecture/implementation/03-foundation-implementation.md) for commands.
