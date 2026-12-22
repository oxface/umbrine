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
| `pnpm test:unit --no-build` | Deterministic policy/provider/evaluation/graph tests |
| `pnpm test:web:unit` | Frontend business/state utilities and React preference hooks with Happy DOM |
| `pnpm test:architecture --no-build` | Contracts and module dependency rules |
| `pnpm test:integration --no-build` | Nx integration target using the PostgreSQL-only Aspire AppHost |
| `pnpm test:affected` | Run affected .NET and browser suites through Nx |
| `pnpm test:eval` | Run the offline evaluator console through Nx |
| `pnpm perf` | Run k6 and BenchmarkDotNet serially with a shared run ID |
| `pnpm test:tooling --no-build` | Hosted-run selection and paid-run budget policy |
| `pnpm test:e2e --no-build --environment Playwright__Grep=@smoke` | All smoke journeys with the disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build` | Complete browser suite with the disposable Aspire topology |
| `pnpm test:e2e --no-build --environment Playwright__Test=interview-preparation.spec.ts` | Selected journey using its own disposable Aspire topology |
| `pnpm test:e2e --configuration Release --no-build --environment Playwright__Test=authenticated-routes.spec.ts --environment Playwright__RepeatEach=3` | Repeat an affected journey without automatic retries |

Build the matching projects first, with `-m:1`. Commands forward native filters; see
[engineering tools](../../eng/README.md), [browser verification](implementation/03-browser-review-workflow.md)
and [inference commands](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands).
Serialize builds, Roslyn formatting, database suites and hosted E2E/evals. Follow the
[shared-machine resource rules](../../orchestration/README.md#shared-machine-verification-resources);
never stop the developer stack or unrelated projects without authorization.

## Continuous integration

The [Validate pull requests and main workflow](../../.github/workflows/ci.yml) validates ready PRs, `main` pushes and
the `ci` dispatch used by Dependabot lock repair. Draft events allocate no CI runners;
marking a draft ready starts validation, and returning it to draft cancels superseded work.
Use the exact GitHub Actions check `Repository integrity` as the merge signal on `main`. The workflow does
not configure branch protection. The check fails when selection or a selected check fails,
is cancelled or is unexpectedly skipped.

`eng/repository/ci/plan.mjs` compares the PR base with the execution revision through their merge base.
Main pushes compare against the last successful push of this CI workflow, so changes from
failed or cancelled intervening runs remain in scope. An unavailable lookup, a current-head
fallback or a non-ancestor baseline requests full event-eligible coverage. PRs retain their
PR base; the push selector never substitutes the preceding push's `event.before` value.
Git's rename detection is disabled for this inventory so moves include the removed and added
paths. Missing comparison history on a PR selects all fast checks. The plan artifact records the
comparison, changed paths, reasons, workspace checks, browser selection and batch matrix.
The job summary shows comparison/counts and any fallback reason; full path-by-path diagnostics
remain in the downloadable `ci-plan` artifact.
Use `pnpm ci:plan --base origin/main` locally, or preview a specific change with
`pnpm ci:plan --path apps/help/src/features/help/content/en/growth/planning.md`.
Local base comparisons also include staged, unstaged and untracked inputs without changing them.

Ordinary pull requests and pushes select repository checks, affected frontend checks, and Debug
module-boundary smoke tests for backend changes. Release Please opens its release PR as a draft,
so refreshes after each `main` push defer validation like any draft. Marking the same-repository
release PR into `main` ready selects the full suite under the same `Repository integrity` check.
Merging it publishes the release without retesting the merge; the Release workflow refuses to
publish unless the merged release PR's head has that successful ready-PR run. See
[publish a numbered release](03-release-rehearsal.md#publish-a-numbered-release).

The [Full validation (nightly and manual) workflow](../../.github/workflows/extended-validation.yml)
runs `full` nightly at 04:23 UTC and accepts `full`, `smoke` or `affected`
through **Actions → Full validation (nightly and manual) → Run workflow**. A scheduled run first
looks up, through the Actions API alone, whether an earlier scheduled run of the same `main`
commit passed `Extended validation`. If one did, that night allocates only the lookup job and
reports `Extended validation` as skipped; a new commit, a failed or cancelled earlier night, or an
unavailable lookup runs the full validation. Manual dispatch always validates. Both workflows call the
[shared validation graph](../../.github/workflows/validation.yml): selection, Release build,
repository checks, repository tests, browser batches and a final coverage verification. Each
caller keeps its own concurrency group and reports its gate from its own job, because checks from
inside a reusable workflow carry the caller job's prefix. The extended run reports
`Extended validation` and cannot cancel or satisfy the PR gate. Performance stays on demand.
Every uploaded CI artifact keeps at most 7 days; the Release build archive keeps 1 day.

| Changed input | Selected verification |
| --- | --- |
| Known human documentation under `docs/`, README or agent instructions | Repository formatting/lint and selector checks; no hosted stack or backend suite |
| Portal source or Help article Markdown | Nx affected type checks and frontend unit tests |
| Individual browser spec | Browser test type check |
| Shared frontend source | Nx affected consumer type checks and frontend unit tests |
| Shared browser helpers | Browser test types and all frontend checks |
| Backend, migrations, contracts, hosting/portal build configuration, manifests/locks, CI tooling or unknown inputs | Debug architecture smoke and all frontend checks |

The release PR always runs the full suite. The main push after its merge receives ordinary fast
coverage for its release metadata changes.

Each directory under `tests/e2e/` is an ordinary Nx project tagged `type:e2e`. Its `project.json`
declares portal UI dependencies through `implicitDependencies`; Nx follows their shared-package
consumers transitively. The common project depends on the other journey projects, making it
an affected baseline whenever another group changes. Its smoke cases verify protected routes,
session recovery and cross-portal SSO.

Every discovered spec must belong to exactly one journey project, and every portal must have
an E2E project dependency. New specs inside an existing group are included automatically;
new groups need their own project configuration. Regression checks verify actual UI navigation
against those dependencies. API-only fixture calls do not create a frontend dependency;
UI-driven setup, including workforce sign-in, does. Backend provider changes stay broad until
finer runtime ownership is accepted.
Shared helpers and configuration directly under `tests/e2e/` are inputs to every browser project.

Repository checks always run. The repository tooling tests (`pnpm test:repository`, every
`eng/**/*.test.mjs`) run once per validation in their own job beside selection and the Release
build; the gate requires their result. Automatic backend smoke builds the architecture test project
and its module references in Debug, then runs the existing boundary tests without Aspire.
Manual backend verification retains locked restore, the serialized Release build, generated-client
drift checks, C# formatting, and the selected .NET and deterministic evaluation suites.
Frontend checks follow declared workspace dependencies, and global inputs select all packages.
NuGet/pnpm download caches remain, and deterministic web unit tests can use Nx's local task cache.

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

The release and extended workflows build Release binaries once per selected run. Backend coverage builds the
full solution.
Browser-only coverage builds the AppHost test project and its dependencies. Checks and browser
jobs restore that run's artifact and execute native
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
The extended aggregate requires a successful selected build and complete reports from every
selected browser batch. Missing, incomplete or stale reports fail that job.
Build artifacts are retained for one day and shared only within their producing workflow run.
Nx result caching stays local; this handoff does not replay test outcomes or transfer `.nx` caches.

`eng/repository/ci/selection.mjs` owns CI selection policy. Nx selects affected journey projects, and native
Playwright discovery identifies the cases tagged `@smoke`. The planner writes exact case
selectors for manual `smoke` runs and complete file selectors for `full` or `affected`
runs. Nx scopes the .NET test projects separately.

The nine projects are `e2e-common`, `e2e-cross-portal`, `e2e-organization`, `e2e-personnel`,
`e2e-hiring`, `e2e-growth`, `e2e-projects`, `e2e-operator` and `e2e-help`. They share one `batch` implementation
in `nx.json`: uncached and serial, compiling the Release AppHost test project before delegating
to the native browser test runner. Each project supplies its own
`Playwright__Test` directory filter. Aspire owns the full runtime; Playwright owns file execution
and sharding. No custom discovery plugin or per-file targets are needed.

Run `pnpm exec nx run e2e-hiring:batch` for one group, or
`pnpm exec nx affected --target=batch --parallel=1 --base=origin/main` for native affected groups.
Use `pnpm ci:plan --base origin/main` to preview CI's additional policy overrides and fallback.
Planned batches forward their own `Playwright__TestList`, `Playwright__Shard` and
`Playwright__PlanId` from the plan artifact. Each group has a separate list under `browser-tests/`;
`browser-tests.txt` retains the complete selected inventory for local use. CI uses
`--excludeTaskDependencies` only after its matching serialized Release build; local callers retain
the compilation prerequisite. `pnpm test:e2e` runs the complete suite through the Nx browser target
in one host using Release builds.

Use `pnpm exec nx graph` to inspect frontend and journey dependencies. Browser portal ownership
is explicit in each journey project's configuration because URL navigation cannot be inferred
from package imports. `pnpm check:web` runs the discovered frontend checks, and
`pnpm generate:routes` discovers every package's route-generation target. CI does not transfer
the local task cache between machines; remote caching remains a separate change.

Manual dispatch of extended validation offers `smoke`, `affected` and `full`, and defaults to
`full`, which selects every browser project and the complete backend and frontend suites.
`affected` runs all journeys in affected projects,
and `smoke` runs every tagged smoke case.
An affected project with no smoke cases, such as cross-portal, runs its complete journeys
on manual dispatch. Shared baseline cases execute once. CI runs one shard per selected group, each with a fresh
AppHost and one Chromium worker. Local verification serializes batches under the shared-machine
resource rules. A group can specify `Playwright__Portals` when its journey dependencies are
known. Aspire still allocates application endpoints and starts the required portals.

The Linux CI launcher streams batch output and limits smoke batch execution to 15 minutes
and complete batch execution to 32 minutes. A hung process gets 30 seconds to exit after
termination is requested. The batch fails and the workflow can upload the diagnostics written
before the timeout.

Local plans accept `--shards-per-group 2` (1 to 16) to split each group further without changing
coverage. Playwright shards a group's own list, and the matrix records the group and shard together.
Domain journeys using prepared accounts opt into `UMBRINE_REVIEW_FIXTURE_PORTAL`: real Keycloak
sign-in returns to that portal's BFF session endpoint and fixture APIs use the same BFF. This avoids
exercising unrelated portal UIs as setup. The common prepared-session journey explicitly retains
full portal sign-in checks; direct registrations and workforce UI setup keep their real dependencies.

Each batch retains its own JSON report and HTML/trace diagnostics. The final gate requires every
planned group/shard exactly once, matching test-list/plan/revision metadata, files only from the
correct group, all selected files and every planned smoke case. It rejects duplicate,
skipped, failed or expected-failing cases and requires one passing attempt per case. It publishes
`ci-coverage` separately from the native reports. Run `pnpm test:repository` for selection/gate regression
checks and `pnpm ci:verify` to reconcile locally retained batch results. When the verifier runs,
it writes a fresh `coverage.json` with `status: passed` or `status: failed`; failed jobs, missing
reports and invalid input still exit unsuccessfully. Artifact upload runs only when that file
exists, so failures before verification preserve their original error without a missing-file
upload error.

### Hosted browser runner

`Umbrine.BrowserTests` uses `DistributedApplicationTestingBuilder` to start the E2E AppHost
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
containing at least one passing journey. It owns process, build-directory and AppHost cleanup.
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

Repository and browser jobs each have a forty-minute budget. The native browser test uses the CI
batch deadline, or thirty-five minutes when run locally. Asset builds count against it, and host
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
CI pins Ubuntu 26.04. Browser locale, timezone and initial color scheme are explicit in Playwright.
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

Dependabot version proposals follow the [Gloaming release-age policy](https://github.com/oxface/gloaming/blob/main/.github/dependabot.yml):
weekly Monday checks, seven-day minimum release age, thirty days for major updates and thirty days
for GitHub Actions. It covers NuGet, the .NET SDK, the root pnpm workspace, the independently npm-locked
Aspire CLI and Actions. Related dependency families are grouped; other dependencies stay individual,
with at most three open version PRs per update entry. Security updates are not delayed by cooldowns.
Minor/patch NuGet updates group Agent Framework and AI Evaluation separately from .NET servicing;
the servicing group includes the framework-versioned cryptography packages. Gloaming is pre-1.0, so
Dependabot proposes only its patch updates; a minor or major release is adopted manually on a separate
adaptation card once it publishes. Aspire and OpenTelemetry
retain their own groups. Major upgrades remain individual proposals with the longer cooldown.
Review Aspire SDK/integration/CLI compatibility together and apply the
[Gloaming upgrade checks](implementation/03-gloaming-adoption.md) to its package updates. This policy controls automated proposals, not developer install commands.

### NuGet lock maintenance

Dependabot can miss downstream `ProjectReference` lock files; see
[issue #13950](https://github.com/dependabot/dependabot-core/issues/13950). The
`Repair Dependabot NuGet locks` workflow refreshes the complete solution on same-repository
Dependabot NuGet proposals when locked restore reports `NU1004`. It verifies locked restore
again before publishing. Network failures, unavailable packages and unsatisfiable version
constraints remain errors; the workflow does not choose replacement package versions.

Restore runs in a separate job with read-only contents permission, no secrets, persisted
credentials or shared cache. Restore can still execute PR-controlled MSBuild logic, so the write
job treats the uploaded locks as untrusted. It executes only trusted base-branch code and reads
the PR's merge base and head from the GitHub API, never from the artifact. It publishes a repair
only when:

- every path is a known tracked `packages.lock.json` in NuGet's canonical JSON form with the
  complete lock schema: known fields only, NuGet package ids without case-variant duplicates,
  versions and ranges, and SHA-512 content hashes;
- every centrally managed package carries its central version at the PR head and resolves the
  lowest version that range allows, as NuGet does;
- each changed or added package is one whose central version changed between the merge base and
  the PR head, or a dependency reachable from such a package in the new graph; each removed
  package was reachable from one in the PR head's lock; project entries change only their
  requests for changed central packages;
- no other package moves to a lower version, and every version satisfies all requests recorded for
  it. A package without a central version resolves the lowest version of a request that follows
  from the direct packages and projects; packages cannot justify a version by requesting
  themselves or each other;
- the lock version and the spelling of existing package ids do not change;
- each package version that any tracked lock at the PR head or on `main` records keeps its
  recorded content hash and declares exactly its recorded dependencies. It may omit only one that
  the lock never contained, because the shared framework provides it.

Dependency edges are therefore accepted from the artifact only for package versions new to the
repository, whose authors already control what those versions depend on. NuGet's locked restore
verifies content hashes (`NU1403`) but resolves from package metadata and honors lock pins
without checking the recorded edges, so these rules, not CI, bind the edges.

Any other change fails the job without writing; refresh such a proposal locally and review it.
The job also checks the PR author/repository and original head, and updates only its Dependabot
branch without force. Concurrent PR updates leave the newer head intact. A failed CI dispatch
can be retried without another repair commit.

The writer dispatches CI's `ci` mode on the repaired branch, preserving the ordinary automatic
frontend/Debug smoke policy and strict locked restore. Explicit Release/browser modes retain
their separate opt-in policy. This avoids depending on approval-gated CI events from
`GITHUB_TOKEN` pushes. The automation becomes active after its trusted workflow and helper
are merged into `main`; it requires no additional bot credentials. Repository Actions policy
must permit the workflow's scoped contents/actions write permissions.

For local dependency updates, use the same native restore implementation:

```bash
pnpm deps:nuget:refresh
pnpm deps:nuget:check
```

Review the complete solution's lock changes with the package pins. Refresh leaves the index
unchanged. CI and ordinary builds continue to enforce locked dependencies; refresh is an
explicit maintenance operation. The Evaluation, Quality and Reporting package pins share
`AIEvaluationVersion` so a family update cannot leave the base package pinned to an older
release.

`Directory.Packages.props` enables central transitive pinning: a central version also applies
wherever its package arrives transitively, so a security servicing pin needs no direct
`PackageReference` in the hosts that receive the package. The repository suite fails when any
tracked lock resolves a centrally managed package to anything but the lowest version its central
range allows, or any other package to a version that no package requests; both are what NuGet
selects. Regression coverage
includes a real offline NuGet/CPM fixture with a stale downstream consumer lock, repeatable
refresh, publication races, rejection of unrelated artifact paths, and rejection of repairs that
change unrelated packages, substitute known package hashes or leave a central version.

## Backend performance baseline

The bounded k6 suite runs the real Release API, PostgreSQL, Keycloak and Azurite through
`orchestration/performance`. It reuses module migrations, runtime grants and the disposable E2E
customer realm with its Mailpit verification relay. It hosts no Vite processes, email worker or
workforce API. Chromium establishes
normal OIDC cookie/CSRF sessions before seeding, then closes before measurement. The API uses
Development configuration and the guarded E2E marker; this is not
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
- `metadata.json`: selected workload, exact dataset counts, revision/dirty state, harness SHA256, runtime versions, machine/CPU affinity, actual native cgroup limits, timestamps and outcome.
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
