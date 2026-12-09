# Shared Hiring authoring composition

Criterion, Opening type and Opening authoring compose the same `CriterionDraftingSteps`. Native
flat graph composition retains typed results, separate agent sessions and explicit human adoption.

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
the current saved description and Background notes as structured JSON source notes (separate
properties, not a labelled string). The human instruction travels verbatim in the specialist's
`Feedback`; the planner's short drafting instruction travels separately as `PlannerGuidance`, which
the specialist instructions treat as scoping guidance that cannot override the task, the scope or
the human instruction. The planner's instruction identifies the subject/change, rather than replacing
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
manager into parent checkpoints. Retaining child checkpoint histories inside parent state amplifies checkpoint size across
refinements. Flat executor composition avoids that amplification while retaining shared code.
This is a pinned MAF implementation constraint rather than a general rejection of sub-workflows;
the compaction regression bounds checkpoint size for its fixed small fixture.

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

Business storage is relational; versioned conversation documents retain the native encapsulated-collection
pattern described here.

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
Generation targets cap specialist tasks at four per case. Production requests admit at most 20
specialist drafts (`CriterionDraftBatchSteps.MaximumDrafts`); the planner's plan fails validation
as invalid output, before any specialist call, when it asks for more. Selections that reuse
existing criteria or retain a previous draft need no specialist call and do not count. The
domain scope still holds at most 100 criteria.

Per-request provider-call ceilings are therefore:

| Assistant | Planner/tool model calls | Specialist drafts | Provider calls |
| --- | --- | --- | --- |
| Opening | 12 (`OpeningDraftAgent.MaximumModelCalls`) | 20 | 32 (`MaximumProviderCalls`) |
| Opening type | 12 (`OpeningTypeDraftAgent.MaximumModelCalls`) | 20 | 32 (`MaximumProviderCalls`) |
| Interview preparation | 10 (`InterviewPreparationDraftAgent.MaximumModelCalls`) | none | 10 |

Each call reserves allowance separately, so a request's reservation is bounded by this ceiling
rather than by the 100-criterion scope. Calibration still evaluates retained outputs without
generation.
Offline success proves composition and deterministic contracts, not semantic model quality.

The focused graph tests check independent task history, exact typed rubric output, retained
unchanged proposals, observed revision scales and recovery after a second-task failure without
repeating a completed first task. PostgreSQL tests exercise the production review/refine/Apply
transactions and both save guards against the directly mapped values.
