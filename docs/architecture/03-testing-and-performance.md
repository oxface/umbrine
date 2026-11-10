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
| `pnpm test:web:unit` | Pure shared frontend business/state utilities |
| `pnpm test:architecture --no-build` | Contracts and module dependency rules |
| `pnpm test:integration --no-build` | Module and HTTP cases with disposable PostgreSQL |
| `pnpm test:tooling --no-build` | Hosted-run selection and paid-run budget policy |
| `pnpm evals:offline` | Fixture-based native reports without model calls |
| `pnpm test:e2e --no-build --environment Playwright__Test=interview-preparation.spec.ts` | Selected journey using its own disposable Aspire topology |

Build the matching projects first, with `-m:1`. Commands forward native filters; see
[engineering tools](../../eng/README.md), [browser verification](implementation/03-browser-review-workflow.md)
and [inference commands](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands).
Serialize builds, Roslyn formatting, database suites and hosted E2E/evals. Follow the
[shared-VM resource rules](../../orchestration/README.md#shared-vm-verification-resources);
never stop the developer stack or unrelated projects without authorization.

## Backend performance direction

Performance verification is recommended before customer workload, but no load suite, production
baseline or pass/fail SLO is implemented. Start with a small HTTP load suite using k6 against a
Release API, real PostgreSQL, synthetic tenant-scoped data and pre-established test identities.
Reuse the disposable identity/security setup; verify an E2E-only environment marker before writes.
Run the API and load generator independently of browsers, frontend dev servers and .NET watch.
Do not load-test developer data or issue paid inference requests.

Representative first scenarios:

- Paged/filterable criteria, candidates and interview-content queries at representative data sizes.
- Independent interview-note autosaves across several authors/sessions, checking persisted data
  and intended optimistic conflicts rather than treating every conflict as a transport failure.
- Assessment publication and published-result reads, including a larger retained rubric/history.
- Controlled inference concurrency using deterministic latency, then recovery after cancellation
  or provider failure. Keep actual model latency/quality/cost measurements in bounded evals.

The existing ServiceDefaults already registers ASP.NET Core, HTTP-client and runtime OpenTelemetry
metrics. Use those per-process measurements rather than adding another telemetry stack. For an
explicit diagnostic window, Microsoft's [dotnet-counters](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/dotnet-counters)
can observe `System.Runtime` on the exact API PID without involving frontend tooling.

Capture per-operation p50/p95/p99 latency and unexpected failures, achieved throughput, API
RSS/managed heap and allocation/GC, CPU/thread pool, DB connection/lock/query waits and workflow
checkpoint growth. A single averaged latency or whole-stack memory peak does not locate a bottleneck.
Include assertions for response admission, persisted outcomes and per-tenant/author separation.

Begin with a short low-concurrency baseline, then step concurrency up and run a bounded steady
period. End with a short soak for memory/checkpoint growth. Treat initial results as measurements;
set operation-specific thresholds from agreed workload/SLOs and repeatable baselines. Do not claim
customer capacity from shared-VM numbers. Larger/nightly runs need a dedicated runner or explicit
shared-VM headroom; a lightweight smoke can join CI after its cost and variance are understood.

k6 [scenarios](https://grafana.com/docs/k6/latest/using-k6/scenarios/) describe load; named
[thresholds](https://grafana.com/docs/k6/latest/using-k6/thresholds/) can make failed latency/error
budgets return a nonzero exit status. [API load-testing guidance](https://grafana.com/docs/k6/latest/testing-guides/api-load-testing/)
explains the HTTP-focused approach. This is a proposed verification direction, not adoption of
another runtime dependency or permission to launch a stress run on this VM.

## Service extraction

Keep the modular monolith under the [current architecture](03-structure-and-stack.md#extraction-and-resource-pressure).
Use per-process measurements to distinguish application load from test infrastructure. Microsoft's
[microservice design guidance](https://learn.microsoft.com/en-us/dotnet/standard/microservices-architecture/multi-container-microservice-net-applications/microservice-application-design)
describes increased total resource needs and distributed-operation complexity. Extraction should
solve a demonstrated independent scaling/deployment/failure-isolation need, with ownership and
transaction contracts preserved; it is not a substitute for diagnosing resource pressure.
