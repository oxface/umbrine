# Testing and performance

## Test ownership

A test should fail for a meaningful Umbrine regression. Prefer a small number of scenarios that
exercise the owning interface over repeated assertions of framework/library behavior.

| Layer | Owns | Avoid |
| --- | --- | --- |
| Deterministic unit/policy | Business rules, budgets, source preservation, eligibility, clocks and evaluation admission/projection | Repeating the same truth table through every helper or asserting native serializer/gate behavior |
| PostgreSQL integration | Tenant/author isolation, grants, immutable publication, migration/model agreement, concurrency and atomic business/audit/workflow persistence | Testing EF tracking or library stores in isolation without a consumer-specific risk |
| HTTP integration | Real route/security composition, CSRF, error contracts and request/response admission | Repeating every domain rule as another status-code case |
| Playwright | Real business journeys, editor/state races, access changes and desktop/mobile usability | Using the full stack for pure formatting/arithmetic, duplicating setup-only happy paths as separate journeys |
| Offline inference fixtures | Our graph branches, source masks, native human review/recovery and report wiring | Claiming fixtures establish model quality |
| Live inference/judge evals | Source fidelity and semantic quality on the deployed agent/model, with calibrated controls | Unbounded calls or unrelated suite reruns after a UI-only change |

Keep no fixtures or tests of data stored by earlier versions: before 1.0 there is no such
compatibility (maintainer decision 8). Keep the production restored-conversation compaction test: it catches unbounded
nested checkpoints and verifies that visible history survives working-context reduction. Keep
consumer partition/rollback tests and both native save-path guards. These are application proof,
not a second MAF/Gloaming test suite. Library-only tool round trips, standalone reducer behavior
and generic evaluation-gate truth tables belong upstream.

When coverage overlaps, identify its distinct failure path before deleting it. Unit checks of a
rule, an integration check of transactional enforcement and one user journey can all be necessary.
Do not replace several meaningful cases with one opaque all-purpose test merely to lower counts.
Do not use fixed test counts as an acceptance criterion. A failure, pressure cancellation or OOM
leaves the selected run incomplete until its actual native result and cleanup are checked.

## Commands and isolation

| Command | Purpose |
| --- | --- |
| `pnpm verify` | Formatting, lint, type checks, frontend builds and repository tests. Needs no build before it |
| `pnpm test` | The fast suites: every `.Tests` project, the frontend unit tests and the offline evaluations of CI |
| `pnpm test --filter-class Umbrine.ArchitectureTests.ModuleBoundaryTests` | Selected fast .NET tests, without the other two parts |
| `pnpm test:web:unit` | Frontend business/state utilities and React preference hooks with Happy DOM |
| `pnpm test:integration` | Integration tests with the PostgreSQL-only Aspire AppHost |
| `pnpm test:app` | Every browser journey, or one shard of them, as CI runs them |
| `pnpm test:eval` | Run the offline evaluator console through Nx |
| `pnpm perf` | Run k6 and BenchmarkDotNet serially with a shared run ID |
| `pnpm test:e2e --no-build --environment Playwright__Grep=@smoke` | All smoke journeys with the disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build` | Complete browser suite with the disposable Aspire topology |
| `pnpm test:e2e --no-build --environment Playwright__Test=interview-preparation.spec.ts` | Selected journey using its own disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build --environment Playwright__Test=authenticated-routes.spec.ts --environment Playwright__RepeatEach=3` | Repeat an affected journey without automatic retries |

`pnpm test`, `pnpm test:integration` and `pnpm test:app` build the Release solution first, unless
`--no-build` is given or `CI` is set. For the other commands, build the matching projects first, with
`-m:1`. Commands forward native filters; see
[engineering tools](../../eng/README.md), [browser verification](implementation/03-browser-review-workflow.md)
and [inference commands](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands).
Serialize builds, Roslyn formatting, database suites and hosted E2E/evals. Follow the
[shared-machine resource rules](../../orchestration/README.md#shared-machine-verification-resources);
never stop the developer stack or unrelated projects without authorization.

### Test projects and suites

The suffix of a test project selects the command that runs it. It says what the suite starts:

| Suffix | The suite starts | Command |
| --- | --- | --- |
| `.Tests` | Nothing, or at most one database container | `pnpm test` |
| `.IntegrationTests` | The PostgreSQL AppHost | `pnpm test:integration` |
| `.SystemTests` | The whole application, with a browser | `pnpm test:app` |

`Umbrine.PerformanceTests` is the one exception and runs only on demand. An architecture test fails for
a test project without a known suffix, or outside `Umbrine.slnx`. The C# namespaces keep their older
names, such as `Umbrine.InferenceTests` in `Umbrine.Inference.Tests`, and class filters use those.

`pnpm test:integration` and `pnpm test:app` need the [trusted development certificate](#hosted-browser-runner).
With `CI` set, they install it and the Aspire runtime themselves. Every run keeps its reports under
`.artifacts/test-runs/<run-id>/` and copies them to `CI_REPORTS_DIR` when that is set.

### Integration test shards

CI runs the integration tests in two parallel jobs. All of them are in one project, so
[`eng/integration-shards.mjs`](../../eng/integration-shards.mjs) divides the classes: job 1 runs those
that match its patterns, and job 2 runs all others. A new class therefore always runs, and needs no
entry. Any other number of shards fails before a test starts. To run one job's share locally:

```sh
CI_SHARD_INDEX=1 CI_SHARD_TOTAL=2 pnpm test:integration
```

When one job becomes much slower than the other, move a pattern to the other side.

## Continuous integration

Every ready pull request and every push to `main` runs the
[shared CI workflow](https://github.com/oxface/workflows/blob/main/docs/adoption.md) through
[its caller](../../.github/workflows/ci.yml). It runs `verify`, `build`, `test`, `test:integration` and
`test:app` in full, whatever changed, also when only documentation did. The shared guide describes the
jobs, their reports and what each command has to do. Nothing is selected by changed files, retried or
repeated at night, and the [performance suites](#backend-performance-baseline) run on demand only.

`ci / required` is the only required check on `main`. It passes when every other job passed. A draft
runs nothing and does not report it, so mark the pull request ready to get the result. The release pull
request follows the same rule; see [publish a numbered release](03-release-rehearsal.md#publish-a-numbered-release).

CI runs the browser journeys in eight shards. Playwright keeps each file whole and divides the files by
their number of tests, not by time. To run one shard locally:

```sh
CI_SHARD_INDEX=4 CI_SHARD_TOTAL=8 pnpm test:app
```

### Time budget

A whole run, from the start of its first job to the end of `ci / required`, may take 20 minutes.

| Job | Starts | Budget, minutes |
| --- | --- | ---: |
| `ci / build` | At once | 5:00 |
| `ci / checks` | At once | 15:00 |
| `ci / test` | After `build` | 8:00 |
| `ci / integration`, the slower of 2 | After `build` | 9:00 |
| `ci / system tests`, the slowest of 8 | After `build` | 14:30 |
| `ci / required` | Last | 0:30 |
| **Whole run** | | **20:00** |

Only `build`, the slowest `system tests` job and `required` add up. The measured times stand beside the
code that runs `test:app`, in [`eng/run-suites.mjs`](../../eng/run-suites.mjs).

Compare the budget with the median of the last ten successful runs on `main`. A pull request that would
exceed it says what it cuts. This prints the median in minutes:

```sh
gh run list --workflow CI --branch main --status success --limit 10 --json startedAt,updatedAt \
  --jq 'map((.updatedAt | fromdate) - (.startedAt | fromdate)) | sort | (.[4] + .[5]) / 120'
```

### Nx tasks

Nx runs the frontend package scripts through `pnpm check:web` and `pnpm build:web`. Frontend target
discovery is scoped to `apps/` and `packages/`; it cannot
accidentally include backend compilation. Package `check` and Vite `build` tasks cache locally;
inputs include transitive workspace source, shared configuration, the dependency lock, Node/pnpm
versions and OS/architecture. Build inputs also include dotenv files, including ignored local
files, and a fingerprint of public `VITE_*` variables and build environment settings. Cache hits
restore generated route trees and production `dist` outputs. Generated route trees are excluded
from source inputs. Route-only generation, backend tasks, browser journeys and evaluations remain
uncached. Execution defaults to one task
at a time, without a background daemon or Nx Cloud. CI does not transfer the local cache between
machines. The root command scripts are excluded from
Nx discovery so backend and hosted commands cannot inherit frontend cache settings.

The official `@nx/dotnet` plugin discovers .NET projects, references, SDK/import inputs and test
targets. Its compilation targets are named `compile` and `compile:release`; all use `-m:1`, run
serially and remain uncached. `pnpm build:dotnet` runs the whole Release solution through the
`repository:build-dotnet` target. Locked NuGet restore precedes Nx discovery, because test-project
detection needs restored imports. Aspire owns runtime resources, readiness, endpoints and cleanup.

Each directory under `tests/e2e/` is an Nx project tagged `type:e2e`: `e2e-common`, `e2e-cross-portal`,
`e2e-organization`, `e2e-personnel`, `e2e-hiring`, `e2e-growth`, `e2e-projects`, `e2e-operator` and
`e2e-help`. They share one `batch` implementation in `nx.json`, which compiles the browser test project
and runs the journeys of that directory through its `Playwright__Test` filter. Run
`pnpm exec nx run e2e-hiring:batch` for one group, or
`pnpm exec nx affected --target=batch --parallel=1 --base=origin/main` for the groups that a change
affects. These groups are for local runs; CI divides the journeys by shard.

Each journey project declares the portals it uses through `implicitDependencies`, because Nx cannot infer
URL navigation from package imports. Add a project for a new directory and a dependency for a newly used
portal. API-only fixture calls need none; UI-driven setup, including workforce sign-in, does. The common
project depends on the other journey projects, so it is affected whenever one of them changes. Use
`pnpm exec nx graph` to inspect the dependencies.

Domain journeys using prepared accounts opt into `UMBRINE_REVIEW_FIXTURE_PORTAL`: real Keycloak
sign-in returns to that portal's BFF session endpoint and fixture APIs use the same BFF. This avoids
exercising unrelated portal UIs as setup. The common prepared-session journey explicitly retains
full portal sign-in checks; direct registrations and workforce UI setup keep their real dependencies.

### Hosted browser runner

`Umbrine.Browser.SystemTests` uses `DistributedApplicationTestingBuilder` to start the E2E AppHost
with its portals stopped. Once Aspire has allocated the public origins, the runner builds the
selected portals serially into a private run directory. The native Vite preview servers serve
those bundles over the same HTTPS endpoints and API/OIDC proxies as before; a browser never
triggers development module transforms. The interactive E2E and developer AppHosts still use
Vite's development server. No deployment or publication is involved.

Browser regressions should not assume Vite dev-server source URLs or generated chunk filenames.
Hold script requests by origin and resource type when exercising a pending route or startup.
Personnel's test-only locale fixture is included only in the E2E build to exercise the mounted
portal's locale instance without exposing it in normal builds.

The runner starts the selected portals, waits for their health checks and the worker, and then
launches native Playwright. Backend-backed portals must also pass an environment-marker health
check through their public proxy. The runner requires a successful exit and a native report
containing at least one passing journey, and it fails when a journey was skipped or is expected to
fail. It owns process, build-directory and AppHost cleanup.
Each project or shard uses its own disposable application data.

```sh
pnpm test:certs
pnpm exec nx run e2e-personnel:batch
# For a focused local application graph after a matching build:
pnpm test:e2e --no-build --environment Playwright__Portals=personnel,growth,operator --environment Playwright__Test=personnel/probation.spec.ts
```

For the full Hiring to Personnel handoff, enable the acceptance variant. It copies both
published assessments to a local mock candidate record, completes the employee's onboarding
activity, and continues through formal probation.

```sh
pnpm test:e2e --no-build \
  --environment UMBRINE_E2E_HIRE_THROUGH_PROBATION=1 \
  --environment Playwright__Portals=personnel,hiring,growth,employee,operator \
  --environment Playwright__Test=personnel/probation.spec.ts
```

The disposable environment preflight verifies the environment marker and matches the served asset
version and revision to the checkout metadata over HTTPS. `test-results/portal-setup.json` records
each check, elapsed time, HTTP status when available, and a failure category without response
bodies. If AppHost startup, portal asset builds or resource readiness fail, `browser-startup.json`
records the phase and the last resource states and health checks. Per-portal `build-*.log` files
distinguish bundling failures from startup or browser navigation failures. A failed font probe
retains a Playwright trace.

### Browser deadlines

The native browser test has thirty-five minutes. Asset builds count against it, and host
start and portal readiness have separate three-minute limits. Playwright gets at most thirty
minutes of the remaining time, reserving fifteen seconds for report finalization and forty-five
seconds for native AppHost cleanup. Both environments use one worker, reject exclusive tests,
disable retries and stop after the first failure. A canceled or timed-out run is incomplete.

The default whole-journey budget is sixty seconds, including test-owned browser setup and cleanup.
Actions, navigation and retrying UI assertions share one fifteen-second operation budget. Longer business journeys declare their own
explicit test timeout. Diagnose a whole-test timeout against total journey work and an assertion
timeout against the awaited state; keep individual journey budgets separate from the suite deadline
and retain zero retries.

Use `expectDestination(page, destination, landmark)` when the journey needs specific visible
content, not all of the screen's initial reads. Use `expectScreen(page, destination, landmark)`
when those initial reads are part of the behavior under test or are needed by the next action.
Both give the transition one fifteen-second budget for its address, settled route and destination
landmark. `expectScreen` also requires `aria-busy="false"`. The shell's `main` exposes
`data-route`, `data-route-state`, `data-pending-queries` and `aria-busy`. A lazy route can leave
the old screen visible after the address changes; a resolved route can still be waiting for data.
Active first reads block readiness until success, error or unmount. Cached refreshes, disabled
queries and inactive prefetches do not block. Declare `meta: { screenReadiness: 'background' }`
only for optional reads that do not determine the usable screen. The landmark establishes which
feature is ready; background polling is not a readiness signal.
Use `expectAddress` only for address behavior itself, such as an identity redirect, an anchor or
prevented navigation. Synchronous value assertions remain immediate; latency thresholds belong to the performance suite.

Use `createOrganization(page, name)` from `tests/e2e/organizations.ts` for shared UI setup.
It returns the new slug once the organization details render. The regression holds the real
details response to verify the loading state, then holds the independent history request to show
that it need not block creation. CI rejects direct creation clicks in other test files and
checks file-relative runtime module URLs, including paths affected by moving specs.

When multiple journeys use the same inbox, match mail on recipient, subject and a link specific
to the current record. Use the matched message ID when opening Mailpit's preview; subjects are
not unique even within one disposable AppHost.

Before leaving an edited form, use `expectSaved(editor)` when the next action requires save
acknowledgement. It checks every visible `SaveStatus` in that scope through `data-save-state`, including autosave completion; an API
response or disabled save button alone does not establish that the editor acknowledged it.
Use a specific editor scope when several editors are visible. The shared query client announces
successful writes after asynchronous success/settled callbacks finish, so a slow awaited refresh
cannot consume the saved feedback window while the mutation is still pending. Editor acknowledgement
must also cover newer edits made during an in-flight save.
Use `openPopup` and `closePopup` for shared menus and navigation sheets so assertions about their
contents run after expansion or dismissal. `pnpm test:repository` guards against direct URL waits and
unacknowledged shared-menu opening in journeys. Delayed-response regressions exercise these
boundaries without automatic retries or sleeps used as readiness checks.
Use `chooseOption(trigger, option)` when selecting from a popup before interacting with another
overlay. It waits for the controlled popup to finish dismissal; an exiting child popup can otherwise
consume Escape intended for a dirty parent dialog. The Growth framework journey stretches that exit
to two seconds to exercise the boundary deterministically.
Popup helpers bind to the trigger's `aria-controls`, so another menu's exit animation cannot
make the destination ambiguous. The SSO journey exercises overlapping menu dismissal and opening.

Native host output reports startup, readiness and browser execution phases. Playwright's line
reporter prints the current test and failures as they occur; GitHub annotations remain enabled.
CI uploads HTML reports, JSON timing/results and retained failure traces/screenshots on both
successful and failed hosted runs. Use these measurements before removing overlapping coverage
or widening parallelism; a test count alone is not a runtime estimate.

Journeys import the native `test` from `tests/e2e/fixtures.ts`; actor contexts use `newAppContext`.
These add diagnostics without changing action or waiting semantics. Unexpected failures attach
`ui-state` JSON with recent route, initial-read, editor-save and activity transitions plus pending
and recent API request timings/statuses. Closed actor contexts retain their observations. Request
bodies, headers, query strings, invitation credentials and form values are excluded. Use this with
the trace to distinguish routing, first reads, mutations and acknowledgement failures. CI guards
the fixture/context boundary and rejects translated “Draft saved” completion assertions.

Local and CI runs retain native HTML and JSON under `.artifacts/test-runs/<run-id>/browser/`.
Set `UMBRINE_TEST_RUN_ID` to correlate reports across suites. Session files stay in a private
temporary directory outside the report tree. `test-results/environment.json` records the OS, runner image,
Node/package-manager/Playwright/Chromium versions, run selection, viewport, locale, timezone,
scrollbars and actual rendered fonts. Global setup verifies the disposable environment first,
then checks that the selected application portals load bundled Inter, including Latin and Ukrainian characters.
The font probe records the document response, stylesheet and bundled font rendering separately;
it does not wait for the unrelated window `load` event. Compare these phases with AppHost health
logs before classifying a setup failure as a journey failure.
The font is served by the application; no external font service or system installation is required.
Browser locale, timezone and initial color scheme are explicit in Playwright.
Both environments install Chromium and its OS dependencies through `pnpm test:e2e:install`.

For CI-only failures, compare the environment artifact before calling a local pass equivalent.
Repeat the affected journey with `Playwright__RepeatEach=3`; every repetition runs and must pass,
with no retry hiding a failure. Keep repeated selections small enough for the normal suite budget.
The content-library journey intentionally holds its real API response for six seconds to
exercise readiness beyond the former five-second assertion timeout.
The common UI-contract journey holds first reads after route resolution and edits a real
autosaved record during an in-flight save. The History tab fetches its own audit data when
opened, and its refresh does not delay profile autosave acknowledgement. Fast frontend
regressions use real TanStack Query observers and its mutation lifecycle, with a fake clock for
the saved-feedback display window.
The candidate journey holds the first destination route module while it verifies that the
shell stays busy on the previous resolved route, then releases the module and waits for the
destination to settle.
Layout assertions must wait for fonts and compare document width with the visible client width,
which excludes the scrollbar. A passing related probe must be reported separately from an exact
reproduction of the original CI failure.

Before hosted checks, install the Linux NSS tooling and run `pnpm test:certs`. On Linux this
initializes Chromium's per-user NSS trust directory before installing the development certificate.
It uses an existing legacy database or Chromium's XDG data location on a fresh runner.
The shared suite launcher supplies the .NET trust directory for OpenSSL and exports the public
development certificate for Node. Aspire supplies trust for Vite's outgoing API proxy, and the
k6 container mounts the same public certificate. These clients verify the endpoint hostname and chain.

### Dependency updates

Renovate proposes version updates, and the maintainer reviews and merges each one. The
[shared Renovate guide](https://github.com/oxface/workflows/blob/main/docs/renovate.md) owns the
common policy and [`.github/renovate.json`](../../.github/renovate.json) holds Umbrine's own rules.
Review Aspire SDK/integration/CLI compatibility together and apply the
[Gloaming upgrade checks](implementation/03-gloaming-adoption.md) to its package updates.

CI on an update pull request runs every suite except the performance tests. Container versions in C# carry a
`// renovate:` comment so that Renovate reads them: run the affected suite before merging an update
of one. For k6 that is `pnpm test:performance:smoke`, which CI does not cover.

### NuGet lock maintenance

Renovate refreshes the affected `packages.lock.json` files in the update's own pull request.

For local dependency updates, refresh and check the complete solution:

```bash
pnpm deps:nuget:refresh
pnpm deps:nuget:check
```

Review the complete solution's lock changes with the package pins. Refresh leaves the index
unchanged. CI and local setup restore in locked mode and fail on a stale lock file; an ordinary
restore rewrites it instead. The Evaluation, Quality and Reporting package pins share
`AIEvaluationVersion` so a family update cannot leave the base package pinned to an older release.

## Backend performance baseline

The bounded k6 suite runs the real Release API, PostgreSQL, Keycloak and Azurite through
`orchestration/performance`. It reuses module migrations, runtime grants and the disposable E2E
customer realm. It hosts no Vite processes, email worker or workforce API. Chromium establishes
normal OIDC cookie/CSRF sessions before seeding, then closes before measurement. The API uses
Development configuration for local identity/email trust and the guarded E2E marker; this is not
a production security/configuration benchmark. No provider credentials or paid inference are used.

```bash
pnpm test:e2e:install
# Serialize compilation and hosted suites on a shared machine.
dotnet build tests/Umbrine.PerformanceTests/Umbrine.PerformanceTests.csproj --configuration Release -m:1
pnpm test:performance --no-build
pnpm test:performance:baseline --no-build --environment Performance__Workflows=hiring-criteria
pnpm test:performance:steady --no-build --environment Performance__Dataset=large --environment Performance__Workflows=personnel-profiles
pnpm test:repository # includes the performance configuration tests
```

`Performance__Workflows` selects `all` (default), `hiring-criteria`, `personnel-profiles`,
`growth-reviews`, or a comma-separated subset. Growth covers draft assessment autosave,
submission, consolidation, approval and published skill standing. `Performance__Profile` selects `smoke` (default), `baseline` or `steady`;
`Performance__Dataset` selects `small` (default) or `large`. The named pnpm profile commands set
only the profile; other native .NET test options are forwarded. Unknown/duplicate selectors fail
before seeding or load. Workflows own fixtures, HTTP behavior and persisted-state checks in
`eng/performance/workflows/`; the shared harness owns topology admission, identity, scheduling,
process outcomes and reporting. Use `pnpm perf:k6` to compile and run the default load profile. Add business workflows to this registry instead of creating
an AppHost per portal.

| Workflow | Measured behavior | Post-load proof |
| --- | --- | --- |
| Hiring criteria | Filtered/sorted pages, draft detail/autosave, older revision and deeper audit page, publication | Every acknowledged save persists; audit authorship/counts, immutable original rubric and all publications |
| Personnel profiles | Complete directory, profile detail/autosave, retained history, Apply profile | Every acknowledged save persists; recorded profiles stay unchanged by autosave; audit authorship and all applications |
| Growth reviews | Draft assessment autosave, submission, consolidation, approval and skill standing | Every acknowledged save persists, approvals publish the expected skill levels and a second tenant stays isolated |

Personnel currently returns the whole directory; the workload intentionally measures that API
shape rather than pretending it supports server pagination. Each virtual user uses an independent
record and one of three real organization-member accounts. A fourth account in a second tenant
checks isolation before and after load. Permission checks use normal organization business roles.
Separate same-record conflict/race tests remain integration-test responsibilities.

| Profile | Virtual users per workflow | Measured phases |
| --- | --- | --- |
| Smoke | 3 | 15 seconds, then 9 publications/applications per workflow |
| Baseline | 1 / 4 / 8 / 4 | 20 / 30 / 30 / 60 seconds, then completion operations |
| Steady | 1 / 6 / 3 | 20 / 300 / 30 seconds, then completion operations |

Selected workflows run concurrently within each phase, with the listed virtual-user count
applied to each workflow. Five-second gaps allow preceding iterations to finish. Each authoring
iteration pauses one second after its requests. A separate ten-second warm-up precedes the
measured process. These are paced normal-load measurements, with no configured stress/spike/
breakpoint profile. Five minutes is useful for observing steady behavior but is not a long soak.

| Dataset | Initially published criteria | Base Personnel records | Historical records per workflow | Criterion revisions / saved edits per later revision | Personnel saved edits per historical record |
| --- | --- | --- | --- | --- | --- |
| Small | 200 | 100 | 5 | 3 / 5 | 5 |
| Large | 500 | 1,000 | 20 | 6 / 12 | 12 |

Only selected workflows seed their data. Each also creates independent VU editing records and
nine completion records; the exact totals depend on selected scenarios and are recorded in run
metadata. Rubrics have five levels with multi-sentence descriptions. All seed writes use business
HTTP APIs, including publishing historical revisions. These synthetic sizes exercise cardinality
and retained history; they are not a forecast of customer traffic or data distribution.

Each invocation creates a fresh disposable database and realm. k6 itself does not reset either:
[lifecycle setup/teardown](https://grafana.com/docs/k6/latest/using-k6/test-lifecycle/) runs once
per test. Warm-up, measured scenarios and post-load verification share the seeded environment.
Independent invocations never reuse developer data. Cookies and CSRF state stay in a private
temporary directory outside the report tree. The runner disposes that directory at the end of
each run. A force-kill can leave the temporary directory for manual cleanup.

The explicit xUnit test runs finite preparation, native `k6-warmup` and `k6-measured` containers,
then persisted-state verification. It captures actual native exit states and samples the exact
owned API PID through .NET process metrics. Finalization and private-file cleanup run even after
a load failure. Async disposal owns the complete topology lifecycle.
Startup/overall deadlines are three/twenty minutes. On a shared machine, admit a run only with
measured memory headroom, bound its native-process scope (memory, no swap, tasks and CPUs), and
stop the run when available memory or the user's task count approaches its limit. Container
processes may have separate cgroups, so monitor machine headroom as well as the native scope. Preserve developer
and unrelated hosts; defer when headroom is insufficient. These are verification budgets, not
application sizing recommendations.

The xUnit performance test registers two explicit-start `AddK6` containers on the same
API-only test host, with the image pinned to `grafana/k6:1.6.0`. Aspire resolves the HTTPS
endpoint on its container network. k6 verifies the actual endpoint hostname and trusts the
read-only public development certificate. The script and private fixture are mounted read-only.
Each phase has a writable mount for its reports and is limited to two CPUs, 512 MiB, no swap,
and 128 tasks. The native process sampler requires Linux.

The suite uses k6's
[built-in web dashboard HTML exporter](https://grafana.com/docs/k6/latest/results-output/web-dashboard/),
with no browser auto-open and one-second aggregation. The automated default uses
`K6_WEB_DASHBOARD_PORT=-1`, exporting self-contained reports without a listener, Grafana server
or reporting plugin. For a live native dashboard, add
`--environment Performance__LiveDashboard=true` to a performance command, preferably `baseline`
or `steady` so there is time to open it. Aspire publishes a dynamic host port for the measured
phase. Discover its URL in `measured-dashboard.json` under the run's report directory. Close live dashboard tabs
before the phase ends so k6 can exit. Both phases export native HTML and use `handleSummary()`
for JSON.

Artifacts under `.artifacts/test-runs/<run-id>/performance/k6/<attempt-id>/` include:

- `warmup.html` / `measured.html`: native interactive k6 time-series reports, separately from their JSON summaries.
- `metadata.json`: selected workload, exact dataset counts, revision/dirty state, harness SHA256, runtime versions, machine/CPU affinity, limits of the API process's own cgroup (`null` where the file does not exist; a parent cgroup can be stricter), timestamps and outcome.
- `host-outcome.json`: attempt ID, host stage and overall result, including startup and cleanup.
- `*-outcome.json`: actual native k6 exit code, or null when no completed process result was available.
- `measured-dashboard.json`: optional live native dashboard URL while k6 is running.
- `verification.json`: persisted save counts, participating authors, attributed audit, completion and tenant isolation checks.
- `api-process.jsonl` / `api-process-summary.json`: exact owned API process RSS, CPU and thread samples during measurement.

Failures retain available native reports and explicitly failed/incomplete outcomes. A reused outer
run ID groups attempts but never reuses their reports. The k6 launcher records an incomplete
startup outcome and prints its attempt directory before cleanup, build or certificate setup.
The hosted test uses that same attempt (or creates one when run directly) and marks it passed
only after both native phases, API sampling, persisted-state verification and host cleanup
succeed. A launch that stops before reaching the hosted test may have only `host-outcome.json`.
Missing artifacts or pressure cancellations are never a successful run.
Correctness thresholds require zero unexpected HTTP failures,
all checks passing and activity in every selected phase. Post-load version deltas must equal the
successful autosave counters across warm-up and measurement. No latency SLO or automatic
cross-run regression gate is asserted yet. Compare reports only with matching workload, dataset,
source/runtime and resource conditions. RSS is not managed heap; a short increase is not leak proof.

The next scenarios to extend beyond this baseline are:

- Organization membership and grouped permission lookup/editing under realistic member counts.
- Candidate and interview-content queries with realistic distributions and larger retained histories.
- Independent interview-note autosaves across several authors/sessions, checking persisted data
  and intended optimistic conflicts rather than treating every conflict as a transport failure.
- Assessment publication and published-result reads, including a larger retained rubric/history.
- Controlled inference concurrency using deterministic latency, then recovery after cancellation
  or provider failure. Keep actual model latency/quality/cost measurements in bounded evals.

The existing ServiceDefaults registers ASP.NET Core, HTTP-client and runtime OpenTelemetry
metrics. Extend diagnostics with managed heap/allocation/GC, thread-pool behavior, DB
connection/lock/query waits and workflow checkpoint growth when investigating those paths.
Microsoft's [dotnet-counters](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters)
can observe `System.Runtime` on the exact API PID without frontend tooling. A whole-stack memory
peak or averaged latency cannot identify the bottleneck.

Treat initial results as measurements; agree operation-specific latency/error SLOs before adding
performance gates. k6 [scenarios](https://grafana.com/docs/k6/latest/using-k6/scenarios/) describe
load and [thresholds](https://grafana.com/docs/k6/latest/using-k6/thresholds/) control pass/fail.
Longer soaks, larger datasets, independent authors and repeatable dedicated-runner measurements
are needed before capacity/leak conclusions. Larger stress runs require a separate resource and
workload agreement. The pinned k6 container is verification tooling, not an application runtime
dependency. The Performance workflow is opt-in so its measurements can be reviewed separately from required CI checks.

`pnpm perf:bdn` runs the BenchmarkDotNet console. The first benchmark expands Growth review
coverage for three- and eight-level skills and exports native HTML, Markdown, and JSON to
`.artifacts/test-runs/<run-id>/performance/bdn/`. A benchmark that calls the product API can
reuse the API-only AppHost and start it outside the measured operation.

`pnpm perf` invokes both Nx performance targets serially under a single run ID. Set k6
configuration through environment variables on a combined run, such as
`Performance__Profile=baseline` or `Performance__Workflows=growth-reviews`.
The manually dispatched Performance workflow uploads the run directory as one CI artifact.

## Service extraction

Keep the modular monolith under the [current architecture](03-structure-and-stack.md#extraction-and-resource-pressure).
Use per-process measurements to distinguish application load from test infrastructure. Microsoft's
[microservice design guidance](https://learn.microsoft.com/en-us/dotnet/standard/microservices-architecture/multi-container-microservice-net-applications/microservice-application-design)
describes increased total resource needs and distributed-operation complexity. Extraction should
solve a demonstrated independent scaling/deployment/failure-isolation need, with ownership and
transaction contracts preserved; it is not a substitute for diagnosing resource pressure.
