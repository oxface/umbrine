# Repository engineering

`eng/` contains repository build, verification and maintenance scripts.

`project.json` exposes uncached, serialized repository targets and evaluation presets through Nx.
Root pnpm commands remain the entry points for common work; agent-specific evaluation settings
are Nx configurations on `repository:evals-{offline,smoke,regression,calibrate}`.

- `gloaming.json`, `prepare-gloaming.mjs`: version/manifest pin and SHA256 verification of the immutable Gloaming delivery retained in `vendor/gloaming/`. No source build or archive rewriting.
- `check-staged.mjs`: checks staged blobs and staged workspace dependencies in scratch storage without modifying the review snapshot.
- `generate-api.mjs`: frontend API types from native .NET OpenAPI; `--check` detects drift without writing.
- `test-integration.mjs`: local integration wrapper for disposable PostgreSQL, including cleanup of its anonymous volume. The .NET test project owns cases and results.
- `ci/`: CI coverage policy, native Nx affected journey projects, selected workspace checks and required-job/browser-result reconciliation. Eight `e2e-*` projects share the uncached `batch` target implementation in `nx.json` and delegate to the native Aspire runner. Backend changes retain the full suite. Run `pnpm test:ci` for regressions, `pnpm ci:plan --path <repository-relative-path>` to preview and `pnpm ci:verify` to reconcile retained reports. The [testing guide](../docs/architecture/03-testing-and-performance.md#continuous-integration) owns scope, task caching and fallback policy.
- `performance/`: selectable business workflows/load profiles, synthetic HTTP fixtures, native HTML reports and persisted-outcome verification. Aspire owns the pinned k6 containers; no host binary installation. The native performance AppHost owns lifecycle; see [testing and performance](../docs/architecture/03-testing-and-performance.md#backend-performance-baseline).
- `e2e/`: opt-in supervisor for direct Playwright execution. Aspire testing in `tests/Umbrine.AppHostTests` owns the application graph. See the [testing guide](../docs/architecture/03-testing-and-performance.md#opt-in-browser-runner).
- Native automated eval lifecycle and profile-policy tests live in `tests/Umbrine.AppHostTests`.
- Browser journeys now live in `tests/e2e/` and run through Playwright Test; the superseded one-off `browser-smoke.js` was removed.
- `browser-review/`: E2E browser login, disposable business fixtures, environment/session checks and a Playwright CLI opener. Aspire owns lifecycle; requested local reviews use manual sign-in in a separate browser. See the [browser workflow](../docs/architecture/implementation/03-browser-review-workflow.md).

Local setup and CI use the same retained package archives and dependency locks. A sibling Gloaming checkout is not required.
See the [implementation guide](../docs/architecture/implementation/03-foundation-implementation.md) for commands.
