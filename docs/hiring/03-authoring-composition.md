# Shared Hiring authoring composition

Implemented 1 November 2026. Criterion, Opening type and Opening authoring compose the same
`CriterionDraftingSteps`. This replaces the nested `DraftCriterion` tool, in-memory result
cache, modified output schemas and response-rewriting middleware.

## Ownership and typed flow

```mermaid
flowchart TD
    Criterion[Criterion editor input] --> Draft[Criterion drafting steps]
    Type[Opening type planner] --> Prepare[Prepare criterion tasks]
    Opening[Opening planner] --> Prepare
    Prepare --> Batch[Sequential criterion batch]
    Batch --> Draft
    Draft --> Results[Typed criterion results]
    Results --> Assemble[Assemble owning proposal]
    Assemble --> Review[Human review]
    Review -->|Refine| Type
    Review -->|Refine| Opening
    Review -->|Apply| Business[Authorized atomic business adoption]
```

The diagram summarizes three separate graphs; it does not broadcast a review to both planners.
The standalone Criterion graph wraps the shared drafting steps with its own review/refine loop.
Opening and Opening type graphs assemble proposals directly into their respective review ports.
Their composition files wire native nodes; proposal preparation/assembly and review decisions live
in separate owning files. There is no duplicate proposal-only graph builder for evaluations.

| Responsibility | Owner |
| --- | --- |
| Opening text, selected type, targets, priorities and assessment notes | Opening planner |
| Reusable scope text and criterion coverage decisions | Opening type planner |
| Reuse/create/revise matching instructions and decision admission | Shared criterion selection policy |
| Rubric descriptions, levels and source fidelity | Criterion agent inside `CriterionDraftingSteps` |
| Exact source content, observed identities and permitted operations | Application/domain code |
| Draft creation/revision, links, authorization, concurrency and audit | Existing explicit Apply transaction |

`OpeningTypePlan` and `OpeningPlan` are separate model output contracts. Their
`CriterionSelection` contains matching metadata and an optional `DraftingInstruction`; it has
no rubric content. There is no schema modifier hiding part of the public proposal contract.

`CriterionTaskPreparation` loads existing rubric content from authorized observations and supplies
the current saved description, Background notes and human instruction directly as source text.
The planner's short drafting instruction identifies the subject/change, rather than replacing
source material with its own summary. The specialist receives the current proposed rubric when
refining, or the exact observed source revision when initially revising. Existing rubrics retain
their own scale; new criteria use the captured organization scale. Criterion Background notes
and the parent's private chat history are not forwarded to another agent.

A null drafting instruction on Reuse links unchanged content. On Create/Revise, it can retain an
exact matching previous proposal without inference. The stable key, criterion name, action, source identity,
version and change intent must all match; otherwise a new drafting instruction is required.
Opening permits only Reuse/Create; shared-rubric changes remain in its criterion editor.
Opening type retains its established compatible Extend and reconciliation policies.

## Native execution and recovery

The shared steps accept `CriterionDraftTask` and send `CriterionDraftResult`:

```text
Prepare typed task → native AIAgentBinding → typed response conversion/domain validation → send result
```

The steps add their native executors/edges to each owning `WorkflowBuilder`; they do not run
another graph inside an executor. The same `CriterionDraftingSteps` implementation constructs
the input preparer, native agent binding and result reader in all three workflows. The Criterion
agent is constructed once per graph; MAF owns execution, turn buffering, tool/HITL protocol,
session serialization and graph scheduling. Each step sends typed messages to immediate edges.

The sequential batch queues the next task through native edges and retains its task list and
completed results in workflow state. Each new batch task has a separate session key. Preparation
sends MAF's native `ResetChatSignal` when the session key changes, preventing sibling criterion
history from entering another task. A parent refinement supplies the latest rubric explicitly
and starts a fresh bounded specialist session; it does not resurrect a hidden child conversation.
Standalone Criterion refinement keeps its stable session key and native conversation history.

Production supplies Gloaming's EF history provider to both planner and specialist with distinct
provider keys. MAF checkpoints the agent sessions, batch state and pending requests in one flat
graph. Gloaming owns opaque storage and native start/resume; Umbrine retains tenant/owner checks, [checkpoint-contract](../architecture/implementation/03-inference-evals-implementation.md#checkpoint-compatibility-and-execution-revisions)
admission, selected heads and transaction ownership. Completed state is durable only after the
caller's transaction commits. Uncommitted provider work can repeat after rollback; checkpointing
does not make provider calls exactly once. A failed scoped execution is discarded.

MAF 1.26.0 also supports `BindAsExecutor` for native nested workflows, but it is deliberately not
used here. Its workflow host retains an in-memory child checkpoint manager and serializes that
manager into parent checkpoints. The initial nested composition made the disposable integration
database grow to 991 MB after several refinement turns and took over three minutes to reach the
seventh-turn assertion. A second probe used just one child containing the flat Criterion batch;
both 26-turn test cases completed in about 23 seconds total. The Opening type checkpoint reached
1,733,938 JSON characters for the same small fixture, exceeding its 524,288-character regression
ceiling. One level is functional and much cheaper than three; it still retains child history
inside parent state. Flat executor composition avoids nesting checkpoint histories while
retaining shared code. This is a pinned implementation observation, not a general rejection of
MAF sub-workflows. The compaction regression bounds checkpoint size for its fixed small fixture.

The assembled proposal enters the native typed human-review request directly. No code changes
the agent's messages, raw transport response or streaming events to attach rubric content. Human
approval and business Apply remain separate from generation; generation creates no business
records and Apply calls no models.

## Values and persistence

Authoring proposals and rubric collections copy incoming lists on construction and `with`
assignment, and expose read-only views. They are mapped directly as EF complex JSON values:
conversation rows own `Proposal`, `Catalogue` and `TypeCatalogue`. Static business revisions now
use [relational columns and child tables](03-relational-business-state.md); their transport views
project aggregate state. There are no application JSON-serialization proxies.

EF 10 rejects an `IReadOnlyList<T>` complex-collection property even when `HasField` points to
an actual `List<T>`. The mapping therefore ignores only each public collection view and maps its
private list field with `ComplexCollection<List<T>, T>`. `HasJsonPropertyName` preserves the
public JSON field name. These ignores express collection encapsulation; they do not hide
application logic or substitute a second payload model. EF uses its native tracking and
materialization; no value converter or manual JSON serializer is involved. Ordinary callers cannot
mutate tracked content through returned collections. Both save guards still inspect nested edits.

The earlier `DirectAuthoringValues` metadata migration remains in history. The later relational
business migration changes business storage; conversation document mappings retain the native
encapsulated-collection pattern described here.

Current workflow definitions are `criterion-authoring-v8`, `opening-type-authoring-v4` and
`opening-authoring-v5`. The parent versions changed because assembly now sends directly to the
review port. Older incompatible private conversations require starting a new conversation.
Existing business definitions and published content remain available. The latest Opening type
conversation query excludes incompatible workflow versions before materializing their payloads,
matching Opening authoring; unsupported payloads are not read or migrated.

## Evaluation and verification

The Opening and Opening type evaluation targets execute the actual production graphs until
their typed human-review requests. The generic evaluation harness accepts an execution delegate,
so it also supports direct agent targets without wrapping typed workflows as chat agents. The
review proposal and native usage events are projected into Microsoft's `ChatResponse` contract;
Microsoft evaluators, semantic judges and native HTML/JSON reports remain in use. The shared
Gloaming execution ledger and physical provider-call cap still cover all planner/specialist calls.

Fixture cases supply distinct planner and specialist outputs; they do not replace the graph.
Generation targets cap specialist tasks at four per case; production batches admit at most 100,
matching the domain scope limit. Calibration still evaluates retained outputs without generation.
Offline success proves composition and deterministic contracts, not semantic model quality.

The focused graph tests check independent task history, exact typed rubric output, retained
unchanged proposals, observed revision scales and recovery after a second-task failure without
repeating a completed first task. PostgreSQL tests exercise the production review/refine/Apply
transactions and both save guards against the directly mapped values.

Verification on 1 November:

- 124 inference/policy unit checks and 167 isolated PostgreSQL integration checks passed.
- The 26-turn compaction cases passed for both standalone Criterion and Opening type graphs;
  their fixed-fixture checkpoints remained below the 524,288-character regression ceiling.
- Three architecture checks and four isolated Playwright Hiring journeys passed, including
  mobile authoring, native restoration, permissions and explicit Apply.
- All 31 offline fixture cases passed: 13 Criterion, nine Opening type and nine Opening.
- Three focused live Terra cases passed deterministic checks and the Sol judge: Opening type
  `source-detail`/`pending-extension`, and Opening `infer-missing-ai-engineering`. They used 16
  provider calls total, below their combined 51-call ceiling within the earlier authorization.
  Reports remain native Microsoft HTML/JSON under `.artifacts/evals/`: Opening type
  `f5fd9efda54f49d188e8d54c58c0e1f2`, Opening `e1f2ce50dbaf4c8dbe701596eda8b3f1`.
- EF reports no pending model changes. The metadata migrations have no database operations.

The three-level and single-level nested-checkpoint probes are retained as investigation
evidence; they are not counted as passing runs. The failed assertion also inspected the last
specialist call rather than the planner history; the final test selects the actual planner request.
The single-level probe used that corrected selection and failed only the checkpoint-size bound.
These cases do not prove model quality for every checklist or replace founder acceptance.

The direct-mapping and composition simplification reran all 124 unit, 167 PostgreSQL and three
architecture checks, plus the 31 offline evaluation cases. The parent suites now reach native
human review using the production builder. Current native offline reports are `766689d1b9384a86a8eb4971fdaa8f2f`
(Criterion), `b36bb7a019f64d2b90d9008e5673a6e2` (Opening type) and
`c406514d0d3844dc8150324018ca68b5` (Opening). No additional paid inference calls were made; the
live reports above precede this structural simplification, whose agent prompts are unchanged.
Four isolated Playwright Hiring journeys passed again. After the final version-admission fix, all
12 Opening type conversation checks passed, including refusal before unsupported JSON is read.
Full solution build, format/lint, generated API drift and EF pending-model checks passed.
