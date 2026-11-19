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

Keep retained-checkpoint compatibility tests: current graph identities/state must restore real
saved contracts. Keep the production restored-conversation compaction test: it catches unbounded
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
| `pnpm test:unit --no-build` | Deterministic policy/provider/evaluation/graph tests |
| `pnpm test:web:unit` | Frontend business/state utilities and React preference hooks with Happy DOM |
| `pnpm test:architecture --no-build` | Contracts and module dependency rules |
| `pnpm test:integration --no-build` | Module and HTTP cases with disposable PostgreSQL |
| `pnpm test:tooling --no-build` | Hosted-run selection and paid-run budget policy |
| `pnpm evals:offline` | Fixture-based native reports without model calls |
| `pnpm test:e2e --no-build --environment Playwright__Grep=@smoke` | PR browser coverage with the disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build` | Complete browser suite with the disposable Aspire topology |
| `pnpm test:e2e --no-build --environment Playwright__Test=interview-preparation.spec.ts` | Selected journey using its own disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build --environment Playwright__Test=authenticated-routes.spec.ts --environment Playwright__RepeatEach=3` | Repeat an affected journey without automatic retries |

Build the matching projects first, with `-m:1`. Commands forward native filters; see
[engineering tools](../../eng/README.md), [browser verification](implementation/03-browser-review-workflow.md)
and [inference commands](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands).
Serialize builds, Roslyn formatting, database suites and hosted E2E/evals. Follow the
[shared-VM resource rules](../../orchestration/README.md#shared-vm-verification-resources);
never stop the developer stack or unrelated projects without authorization.

## Continuous integration

The stable `CI / foundation` required check reconciles selection, repository checks and every
selected browser batch. It runs after its dependencies even when they fail or skip. A failed
selector, failed/cancelled selected job, unexpected skip, missing report or incomplete browser
coverage fails that gate. Feature-branch pushes do not duplicate the PR workflow; concurrency
cancels superseded runs for the same PR or branch.

`eng/ci/plan.mjs` compares the PR base with the execution revision through their merge base.
Main pushes compare against the last successful push of this CI workflow, so changes from
failed or cancelled intervening runs remain in scope. An unavailable lookup, a current-head
fallback or a non-ancestor baseline requests full event-eligible coverage. PRs retain their
PR base; the push selector never substitutes the preceding push's `event.before` value.
Git's rename detection is disabled for this inventory so moves include the removed and added
paths. Missing comparison history requests full coverage. The plan artifact records the
comparison, changed paths, reasons, workspace checks, complete browser files and batch matrix.
The job summary shows comparison/counts and any fallback reason; full path-by-path diagnostics
remain in the downloadable `ci-plan` artifact.
Use `pnpm ci:plan --base origin/main` locally, or preview a specific change with
`pnpm ci:plan --path apps/help/src/features/help/content/en/growth/planning.md`.
Local base comparisons also include staged, unstaged and untracked inputs without changing them.

The initial selection policy is conservative:

| Changed input | Selected verification |
| --- | --- |
| Known human documentation under `docs/`, README or agent instructions | Repository formatting/lint and selector checks; no hosted stack or backend suite |
| Portal source or Help article Markdown | Nx affected workspace checks/builds and journeys using the affected portal UIs |
| Individual browser spec | Its complete Nx journey project plus the common baseline, including non-smoke tests |
| Shared frontend source | Nx affected frontend consumers and their portal journeys |
| Shared browser helpers | Full browser coverage and frontend checks |
| Backend, migrations, contracts, hosting/portal build configuration, manifests/locks, CI tooling or unknown inputs | Full backend, frontend and browser coverage |

Each directory under `tests/e2e/` is an ordinary Nx project tagged `type:e2e`. Its `project.json`
declares portal UI dependencies through `implicitDependencies`; Nx follows their shared-package
consumers transitively. The common project depends on the other journey projects, making it
an affected baseline whenever another group changes. It verifies protected-route/recovery,
prepared-session contracts and cross-portal SSO. Selection does not intersect affected cases
with `@smoke`.

Every discovered spec must belong to exactly one journey project, and every portal must have
an E2E project dependency. New specs inside an existing group are included automatically;
new groups need their own project configuration. Regression checks verify actual UI navigation
against those dependencies. API-only fixture calls do not create a frontend dependency;
UI-driven setup, including workforce sign-in, does. Backend provider changes stay broad until
finer runtime ownership is accepted.
Shared helpers and configuration directly under `tests/e2e/` are inputs to every browser project.

Repository checks always run. Backend selection retains locked restore, serialized Release build,
generated-client drift, C# formatting, unit/architecture/PostgreSQL suites and deterministic
offline evaluations. Hosted offline evaluations remain disabled for post-merge pushes.
Portal-only changes skip those backend test suites; browser batches still execute the complete
native host. Frontend checks follow declared workspace dependencies, and global
inputs select all packages. NuGet/pnpm download caches remain; test outcomes are never replayed.

Nx runs the existing frontend package scripts through `pnpm check:web`, `pnpm build:web` and
the CI web runner. Frontend target discovery is scoped to `apps/` and `packages/`; it cannot
accidentally include backend compilation. Package `check` and Vite `build` tasks cache locally;
inputs include transitive workspace source, shared configuration, the dependency lock, Node/pnpm
versions and OS/architecture. Build inputs also include dotenv files, including ignored local
files, and a fingerprint of public `VITE_*` variables and build environment settings. Cache hits
restore generated route trees and production `dist` outputs. Generated route trees are excluded
from source inputs. Route-only generation, backend tasks, browser journeys and evaluations remain
uncached. Execution defaults to one task
at a time, without a background daemon or Nx Cloud. The root command scripts are excluded from
Nx discovery so backend and hosted commands cannot inherit frontend cache settings.

Nx supplies the planner's frontend project inventory, resolved targets and affected projects,
including transitive consumers. Project-level affected selection also retains portal checks for
generated route edits, even though generated outputs are excluded from cache inputs. Shared and
global fallback policies can still request every frontend target.

The official `@nx/dotnet` plugin discovers .NET projects, references, SDK/import inputs and test
targets. Its compilation targets are named `compile` and `compile:release`; all use `-m:1`, run
serially and remain uncached. `pnpm build:dotnet` runs the whole Release solution through the
`repository:build-dotnet` target. SDK setup and locked NuGet restore precede the frozen pnpm
install and Nx discovery in each CI graph execution job: test-project detection needs restored imports.
Frontend-only changes still skip backend build/test suites, while their graph discovery needs
the .NET SDK and restore. Aspire continues to own runtime resources, readiness, endpoints and cleanup.

CI builds Release binaries once per workflow run when backend checks or browser journeys are
selected. Backend coverage builds the full solution; browser-only coverage builds the AppHost test
project and its dependencies. Checks and browser jobs restore that run's artifact and execute native
commands with `--no-build`. The archive contains project `bin/Release` and `obj` directories and
generated OpenAPI documents needed for the client drift check; tar
preserves executable permissions and links. Official GitHub artifact actions transfer the archive
without another zip layer and fail on a digest mismatch. Consumers download the producer's exact
artifact ID within the same workflow run, revision, runner image and pinned SDK. A checkout-path
check precedes extraction because Aspire generates project paths into compiled metadata. Every consumer still does
locked NuGet restore, so a package-download cache miss does not make the artifact unusable.
Hosted-test consumers also run the selected AppHost's `ResolveAspireCliBundlePaths` MSBuild target
before execution. This prepares DCP and the Aspire bundle through the pinned SDK without compiling;
`--no-build` cannot install these runtime dependencies, which live outside project outputs.
The foundation gate requires a successful selected build, including on backend-only runs.
Build artifacts are retained for one day and shared only within their producing workflow run.
Nx result caching stays local; this handoff does not replay test outcomes or transfer `.nx` caches.

`eng/ci/selection.mjs` retains CI policy and plan generation. Nx selects affected journey
projects directly; the planner adds conservative full-coverage overrides and serializes their
complete file inventories for Playwright and the coverage gate. Backend changes select every
group. Backend narrowing requires a separate reviewed decision.

The eight projects are `e2e-common`, `e2e-cross-portal`, `e2e-organization`, `e2e-personnel`,
`e2e-hiring`, `e2e-growth`, `e2e-operator` and `e2e-help`. They share one `batch` implementation
in `nx.json`: uncached and serial, compiling the Release AppHost test project before delegating
to `pnpm test:e2e --configuration Release --no-build`. Each project supplies its own
`Playwright__Test` directory filter. Aspire owns the full runtime; Playwright owns file execution
and sharding. No custom discovery plugin or per-file targets are needed.

Run `pnpm exec nx run e2e-hiring:batch` for one group, or
`pnpm exec nx affected --target=batch --parallel=1 --base=origin/main` for native affected groups.
Use `pnpm ci:plan --base origin/main` to preview CI's additional policy overrides and fallback.
Planned batches forward their own `Playwright__TestList`, `Playwright__Shard` and
`Playwright__PlanId` from the plan artifact. Each group has a separate list under `browser-tests/`;
`browser-tests.txt` retains the complete selected inventory for local use. CI uses
`--excludeTaskDependencies` only after its matching serialized Release build; local callers retain
the compilation prerequisite. `pnpm test:e2e` remains the native entry point for a complete suite
in one host, using an explicitly selected build configuration.

Use `pnpm exec nx graph` to inspect frontend and journey dependencies. Browser portal ownership
is explicit in each journey project's configuration because URL navigation cannot be inferred
from package imports. `pnpm check:editor` aliases the discovered frontend checks, and
`pnpm generate:routes` discovers every package's route-generation target. CI does not transfer
the local task cache between machines; remote caching remains a separate change.

Nightly and default manual dispatch select every browser project. Manual dispatch also offers
`smoke` (complete projects tagged `suite:smoke`) and `affected`; unavailable comparison history
still falls back to full. Post-merge pushes retain the existing policy of skipping browsers.
Group-level selection deliberately runs every spec in an affected project. For example, a
Personnel UI edit selects the whole Growth group because some Growth journeys use Personnel.
Shared baseline cases execute once. CI runs one shard per selected group, each with a fresh
complete AppHost and one Chromium worker. Local verification serializes batches under the
shared-VM resource rules. No portals are removed from Aspire's topology. Every selected group
pays the full runtime startup cost, so hosted timings should guide further sharding.

Local plans accept `--shards-per-group 2` (1 to 16) to split each group further without changing
coverage. Playwright shards a group's own list, and the matrix records the group and shard together.
Domain journeys using prepared accounts opt into `UMBRINE_REVIEW_FIXTURE_PORTAL`: real Keycloak
sign-in returns to that portal's BFF session endpoint and fixture APIs use the same BFF. This avoids
exercising unrelated portal UIs as setup. The common prepared-session journey explicitly retains
full portal sign-in checks; direct registrations and workforce UI setup keep their real dependencies.

Each batch retains its own JSON report and HTML/trace diagnostics. The final gate requires every
planned group/shard exactly once, matching test-list/plan/revision metadata, files only from the
correct group, all selected files, no duplicate cases, no skipped/failed/expected-failing cases,
and one passing attempt per case. It publishes
`ci-coverage` separately from the native reports. Run `pnpm test:ci` for selection/gate regression
checks and `pnpm ci:verify` to reconcile locally retained batch results. When the verifier runs,
it writes a fresh `coverage.json` with `status: passed` or `status: failed`; failed jobs, missing
reports and invalid input still exit unsuccessfully. Artifact upload runs only when that file
exists, so failures before verification preserve their original error without a missing-file
upload error.

### Opt-in browser runner

Build the isolated AppHost test project and run the pilot on Linux, macOS, or WSL:

```sh
dotnet build tests/Umbrine.AppHostTests/Umbrine.AppHostTests.csproj --configuration Release -m:1
pnpm test:e2e:pilot operator/workforce.spec.ts hiring/candidate-brief.spec.ts
```

Aspire starts the disposable stack, then the supervisor hands its loopback endpoints to
Playwright. The supervisor detects an early runtime exit or failed teardown and records
the failing phase in `e2e-diagnostics/phases.jsonl`. Required CI uses the existing runner.

The disposable environment preflight logs each portal check. If the font probe fails, its
trace is available in `test-results/browser-environment-trace.zip`.

### Browser deadlines

Repository and browser jobs each have a forty-minute budget. The hosted browser test has a thirty-five-minute overall
deadline, including its three-minute startup deadline. Playwright uses the same defaults locally
and in CI: one worker, no automatic retries, a thirty-minute suite budget and stopping after the first failure. Exclusive tests are
rejected in both environments. The Playwright deadline leaves time for report writing
and native AppHost cleanup before the outer test deadline. A canceled or timed-out run is incomplete.

The default whole-journey budget is sixty seconds, including test-owned browser setup and cleanup.
Actions, navigation and retrying UI assertions share one fifteen-second operation budget. Longer business journeys declare their own
explicit test timeout. Diagnose a whole-test timeout against total journey work and an assertion
timeout against the awaited state; keep individual journey budgets separate from the suite deadline
and retain zero retries.

Use `expectScreen(page, destination, landmark)` from `tests/e2e/readiness.ts` after navigation.
It gives the transition one fifteen-second budget for its address, the shared shell's resolved
route and initial-read state, and a visible destination landmark. The shell's `main` exposes
`data-route`, `data-route-state`, `data-pending-queries` and `aria-busy`. A lazy route can leave
the old screen visible after the address changes; a resolved route can still be waiting for data.
Active first reads block readiness until success, error or unmount. Cached refreshes, disabled
queries and inactive prefetches do not block. Declare `meta: { screenReadiness: 'background' }`
only for optional reads that do not determine the usable screen. The landmark establishes which
feature is ready; background polling is not a readiness signal.
Use `expectAddress` only for address behavior itself, such as an identity redirect, an anchor or
prevented navigation. Synchronous value assertions remain immediate; latency thresholds belong to the performance suite.

Use `createOrganization(page, name)` from `tests/e2e/organizations.ts` for shared UI setup.
It returns the new slug after the detail screen passes `expectScreen`. The delayed-detail
regression calls this same helper without an earlier HTTP-response wait, so it exercises the
boundary used by domain journeys. CI rejects direct creation clicks in other test files and
checks file-relative runtime module URLs, including paths affected by moving specs.

Before leaving an edited form, use `expectSaved(editor)` when the next action requires save
acknowledgement. It checks every visible `SaveStatus` in that scope through `data-save-state`, including autosave completion; an API
response or disabled save button alone does not establish that the editor acknowledged it.
Use a specific editor scope when several editors are visible. The shared query client announces
successful writes after asynchronous success/settled callbacks finish, so a slow awaited refresh
cannot consume the saved feedback window while the mutation is still pending. Editor acknowledgement
must also cover newer edits made during an in-flight save.
Use `openPopup` and `closePopup` for shared menus and navigation sheets so assertions about their
contents run after expansion or dismissal. `pnpm test:ci` guards against direct URL waits and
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

Local runs retain the same reports under `playwright-report/` and `test-results/`; GitHub annotations
are the only reporter added in Actions. `test-results/environment.json` records the OS, runner image,
Node/package-manager/Playwright/Chromium versions, run selection, viewport, locale, timezone,
scrollbars and actual rendered fonts. Global setup verifies the disposable environment first,
then checks that all four portals load bundled Inter, including Latin and Ukrainian characters.
The font is served by the application; no external font service or system installation is required.
CI pins Ubuntu 26.04. Browser locale, timezone and initial color scheme are explicit in Playwright.
Both environments install Chromium and its OS dependencies through `pnpm test:e2e:install`.

For CI-only failures, compare the environment artifact before calling a local pass equivalent.
Repeat the affected journey with `Playwright__RepeatEach=3`; every repetition runs and must pass,
with no retry hiding a failure. Keep repeated selections small enough for the normal suite budget.
The authentication-recovery and content-library journeys intentionally hold their real API
responses for six seconds to exercise readiness beyond the former five-second assertion timeout.
The common UI-contract journey also holds first reads after route resolution and edits a real
autosaved record during an in-flight save, with six-second acknowledgement refreshes. Fast frontend
regressions use real TanStack Query observers and its mutation lifecycle, with a fake clock for
the saved-feedback display window.
The candidate journey delays its first destination route module for eight seconds and verifies
that the shell remains busy on the previous resolved route before the destination becomes ready.
Layout assertions must wait for fonts and compare document width with the visible client width,
which excludes the scrollbar. A passing related probe must be reported separately from an exact
reproduction of the original CI failure.

Before hosted checks, CI installs the Linux certificate trust tools and uses
`dotnet dev-certs https --trust`. `SSL_CERT_DIR` includes the native development certificate trust
directory and the existing system certificate directory for subsequent steps. This lets Aspire
HTTPS health probes validate the local endpoints on a fresh runner; an `UntrustedRoot` health
failure otherwise prevents the portals from starting.

Dependabot version proposals follow the [Gloaming release-age policy](https://github.com/oxface/gloaming/blob/main/.github/dependabot.yml):
weekly Monday checks, seven-day minimum release age, thirty days for major updates and thirty days
for GitHub Actions. It covers NuGet, the .NET SDK, the root pnpm workspace, the independently npm-locked
Aspire CLI and Actions. Related dependency families are grouped; other dependencies stay individual,
with at most three open version PRs per update entry. Security updates are not delayed by cooldowns.
Minor/patch NuGet updates group Agent Framework and AI Evaluation separately from .NET servicing;
the servicing group includes the framework-versioned cryptography packages. Aspire and OpenTelemetry
retain their own groups. Major upgrades remain individual proposals with the longer cooldown.
Review Aspire SDK/integration/CLI compatibility together and preserve the explicit Gloaming bundle
adoption process. This policy controls automated proposals, not developer install commands.

Release Please and automatic application version bumps remain deferred. Before enabling them,
choose the shared application version/release convention and bot authentication that allows
release PRs to trigger normal required CI checks.

## Backend performance baseline

The bounded k6 suite runs the real Release API, PostgreSQL, Keycloak and Azurite through
`orchestration/performance`. It reuses module migrations, runtime grants and the disposable E2E
customer realm. It hosts no Vite processes, email worker or workforce API. Chromium establishes
normal OIDC cookie/CSRF sessions before seeding, then closes before measurement. The API uses
Development configuration for local identity/email trust and the guarded E2E marker; this is not
a production security/configuration benchmark. No provider credentials or paid inference are used.

```bash
pnpm test:e2e:install
# Serialize compilation and hosted suites on the shared VM.
dotnet build tests/Umbrine.AppHostTests/Umbrine.AppHostTests.csproj --configuration Release -m:1
pnpm test:performance --no-build
pnpm test:performance:baseline --no-build --environment Performance__Workflows=hiring-criteria
pnpm test:performance:steady --no-build --environment Performance__Dataset=large --environment Performance__Workflows=personnel-profiles
pnpm test:performance:unit
```

`Performance__Workflows` selects `all` (default), `hiring-criteria`, `personnel-profiles`, or a
comma-separated subset. `Performance__Profile` selects `smoke` (default), `baseline` or `steady`;
`Performance__Dataset` selects `small` (default) or `large`. The named pnpm profile commands set
only the profile; other native .NET test options are forwarded. Unknown/duplicate selectors fail
before seeding or load. Workflows own fixtures, HTTP behavior and persisted-state checks in
`eng/performance/workflows/`; the shared harness owns topology admission, identity, scheduling,
process outcomes and reporting. Add business workflows to this registry instead of creating
an AppHost per portal.

| Workflow | Measured behavior | Post-load proof |
| --- | --- | --- |
| Hiring criteria | Filtered/sorted pages, draft detail/autosave, older revision and deeper audit page, publication | Every acknowledged save persists; audit authorship/counts, immutable original rubric and all publications |
| Personnel profiles | Complete directory, profile detail/autosave, retained history, Apply profile | Every acknowledged save persists; recorded profiles stay unchanged by autosave; audit authorship and all applications |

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

Selected workflows run concurrently within each phase; `all` therefore doubles the listed
virtual-user count. Five-second gaps allow preceding iterations to finish. Each authoring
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
Independent invocations never reuse developer data. Cookies/CSRF state stay under a private
artifact directory, removed in the runner's `finally`; force-kills may leave `private/` to remove
manually. Never upload those files as reports.

The explicit xUnit test runs finite preparation, native `k6-warmup` and `k6-measured` containers,
then persisted-state verification. It captures actual native exit states and samples the exact
owned API PID through .NET process metrics. Finalization and private-file cleanup run even after
a load failure. Async disposal owns the complete topology lifecycle.
Startup/overall deadlines are three/twenty minutes. In this shared VM, admit a run with at least
9 GiB available, bound its native-process scope to 5 GiB/no swap/600 tasks/two CPUs, and stop the
run if available memory drops below 5 GiB or user tasks exceed 3,200. Container processes may
have separate cgroups, so monitor VM headroom as well as the native scope. Preserve developer
and unrelated hosts; defer when headroom is insufficient. These are verification budgets, not
application sizing recommendations.

`CommunityToolkit.Aspire.Hosting.k6` is pinned to 13.6.1 and the container image to
`grafana/k6:1.6.0`. No host k6 install, archive downloader or subprocess launcher is needed.
The integration's `WithScript` leaves VU/duration overrides unset, preserving script-owned
scenarios. Scripts are mounted read-only; only this run's artifact directory is writable. Native
endpoint translation supplies a container-reachable API address while browser login and
verification use the loopback origin. The container uses its root identity to read the host user's
0600 disposable credential fixture; it is not privileged and no developer data is mounted.
Each k6 container is limited to two CPUs, 512 MiB, no swap and 128 tasks. The current ownership/
resource probe uses Linux `/proc`; the complete harness currently targets Linux.

The suite uses k6's
[built-in web dashboard HTML exporter](https://grafana.com/docs/k6/latest/results-output/web-dashboard/),
with no browser auto-open and one-second aggregation. The automated default uses
`K6_WEB_DASHBOARD_PORT=-1`, exporting self-contained reports without a listener, Grafana server
or reporting plugin. For a live native dashboard, add
`--environment Performance__LiveDashboard=true` to a performance command, preferably `baseline`
or `steady` so there is time to open it. Aspire exposes a dynamic `dashboard` endpoint for each
k6 resource. Its URL is written to `<phase>-dashboard.json` as that phase starts and included
in test output (terminal runners may hide successful-test output). Close any live dashboard browser tabs after
load: k6 waits for dashboard clients to disconnect before exiting. The same run still exports
native HTML. k6's control API has its own separate integration endpoint. HTTP summary JSON is
retained through native `handleSummary()`; Umbrine does not generate HTML reports.

Artifacts under `.artifacts/performance/<run-id>/` include:

- `warmup.html` / `measured.html`: native interactive k6 time-series reports, separately from their JSON summaries.
- `metadata.json`: selected workload, exact dataset counts, revision/dirty state, harness SHA256, runtime versions, machine/CPU affinity, actual native cgroup limits, timestamps and outcome.
- `*-outcome.json`: actual native k6 exit code/state, including unsuccessful completed resources.
- `*-dashboard.json`: optional live native dashboard URL, valid only while its k6 resource is running.
- `verification.json`: persisted save counts, participating authors, attributed audit, completion and tenant isolation checks.
- `api-process.jsonl` / `api-process-summary.json`: exact owned API process RSS, CPU and thread samples during measurement.

Failures retain available native reports and explicitly failed/incomplete metadata; missing
artifacts or pressure cancellations are never a successful run. The native hosted-test result
also covers topology lifecycle. Correctness thresholds require zero unexpected HTTP failures,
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
dependency. CI adoption is deferred until run cost and variance are understood.

## Service extraction

Keep the modular monolith under the [current architecture](03-structure-and-stack.md#extraction-and-resource-pressure).
Use per-process measurements to distinguish application load from test infrastructure. Microsoft's
[microservice design guidance](https://learn.microsoft.com/en-us/dotnet/standard/microservices-architecture/multi-container-microservice-net-applications/microservice-application-design)
describes increased total resource needs and distributed-operation complexity. Extraction should
solve a demonstrated independent scaling/deployment/failure-isolation need, with ownership and
transaction contracts preserved; it is not a substitute for diagnosing resource pressure.
