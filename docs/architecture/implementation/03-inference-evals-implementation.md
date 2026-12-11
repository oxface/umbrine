# MAF inference, workflow recovery and evaluations

Current inference, recovery and evaluation mechanisms. [ADR 0009](../adr/0009-use-microsoft-agent-framework.md)
selects Microsoft Agent Framework (MAF); [pinned API reference](03-agent-framework-api.md)
owns API/source evidence and recovery pitfalls. The [criterion authoring implementation](../../hiring/03-criterion-authoring-implementation.md) connects customer inference endpoints, explicit persisted organization allowance policies, private PostgreSQL conversations/checkpoints, an editor and business adoption.

## Ownership and client configuration

Pinned packages: `Microsoft.Agents.AI`, `.OpenAI` and `.Workflows` **1.28.0**;
`Microsoft.Extensions.AI.Evaluation`, `.Quality` and `.Reporting` **10.11.1**;
OpenAI transport **2.14.0**. NuGet locks retain the resolved dependency graph. The linked API
research retains its explicitly identified historical 1.26.0 source baseline.

| Owner | Responsibility |
| --- | --- |
| `Umbrine.Inference/InferenceChatClientFactory.cs` | Endpoint/credential composition, configurable SDK timeout, zero SDK retries and native stateless `IChatClient` adapter |
| `Hiring/Criteria/Authoring/CriterionDraftAgent.cs` | Agent identity, static instructions, native typed response conversion, generation defaults and session history |
| `Hiring/Criteria/Authoring/CriterionAuthoringWorkflow.cs` | Native graph, agent binding, typed review port and accept/refine/discard decisions |
| MAF runtime | Agent/session execution, history, native tool handling, graph routing, pending requests and checkpoint serialization/restoration |
| `InferenceEvals/EvaluationRunner.cs` | Select the requested agent evaluation runner |
| `InferenceEvals/AgentEvaluationRunner.cs` | Consumer suite composition, model/settings selection, cost preflight and native report projection |
| `InferenceEvals/Hiring/Criteria/` | Criterion suite data/agent factory, deterministic domain checks and semantic grading rubric |
| `Gloaming.Evaluations` | Case/tag selection, bounded matrix, shared physical-call cap, strict metric gate, baseline comparisons and typed ledger |
| Shared Umbrine eval helpers | Configuration, judge client options, expected-negative calibration policy and Microsoft native report writers |

`IChatClient` is the vendor-neutral boundary consumed by the agent and graph. The selected OpenAI/Foundry
factory returns the official native adapter; it does not overwrite sampling/reasoning settings,
inspect completion events, or translate every provider exception. The SDK timeout defaults to
**900 seconds**, is configurable and has no five-minute ceiling. A caller can cancel earlier;
this is a provider request timeout, not the lifetime of a human-reviewed workflow.

Static task instructions use `ChatOptions.Instructions`. `AIContextProvider` is reserved for
additional context when a concrete source needs it; no static-instruction provider is installed.
`InMemoryChatHistoryProvider` remains the standalone/evaluation default. Customer criterion
authoring now supplies the [shared EF history provider](03-agent-persistence-implementation.md),
whose immutable snapshot reference lives in native session state. MAF's built-in agent binding
serializes that session into the configured workflow checkpoint.

The criterion agent owns its model default (currently Terra), 32,768 output tokens and low
reasoning. Callers can supply native `ChatOptions`, including sampling/reasoning choices. Agent
construction fixes only its identity, instructions and output contract. Its schema is derived
from `CriterionDraft` through `ForJsonSchema<CriterionDraft>`; the inspected Responses adapter's
native `strict` option is set by this structured-output agent, not the shared provider client.
A direct caller can use `RunAsync<CriterionDraft>` and read `.Result`. The native graph binding
emits chat messages. The shared drafting graph's `ReadResult` wraps these in native
`AgentResponse<CriterionDraft>` and reads `.Result`, then applies business rules and yields its
typed result. The owning workflow stores it and emits its human review request. It does not concatenate JSON or call a model again. `CriterionDraftRules` owns domain
bounds; the selected rating scale is input configuration, with a business-owned proficiency
default. The agent no longer hardcodes the scale.
Both authoring prompts preserve substantive source expectations, qualifiers and examples at their
original rubric levels unless the user requests summarization. Paraphrasing is allowed; silently
dropping distinct assessment content is not. The 32K Criterion output allowance accommodates detailed rubrics; it reserves capacity rather than
requiring long output.
The semantic judges and source-detail regression/calibration cases enforce the same distinction.
Opening type proposals also distinguish an additive Extend intent from broader reconciliation.
The intent accompanies the existing Reuse/Revise operation: Extend with full content updates an
observed pending draft on explicit Apply or creates a new draft revision from a published source.
Only conflicting pending-draft reconciliation keeps an unchanged editing handoff. Current evals reproduce the
shortened Expert description, its complete source, an already complete match and individual
criterion repair. Call budgets remain explicit; the configurable admission ceiling is now 200
calls to accommodate the 104-call two-model comparison and 117-call Opening type regression.

## Request concurrency

Customer HTTP generation, refinement, batch drafting and text formatting share the
`inference-concurrency` endpoint policy. It marks the operations; admission itself is the
`InferenceAdmission` limiter, installed as the ASP.NET Core global limiter. It chains three native
concurrency limiters with `PartitionedRateLimiter.CreateChained` (the middleware then chains that
with the endpoint policy). Each limiter applies only to endpoints carrying the policy, and they are
evaluated narrowest first, so the first exhausted limit is the one reported:

| Order | Scope (`scope` value) | Partition key | Option | Default |
| --- | --- | --- | --- | --- |
| 1 | `user` | Authenticated account id | `Inference:Concurrency:PerUser` | **1** |
| 2 | `organization` | Stable ID of the admitted organization | `Inference:Concurrency:PerOrganization` | **4** |
| 3 | `server` | One partition per process | `Inference:Concurrency:PerServer` | **32** |

`InferenceConcurrencyLimits` binds the section; every value must be positive and startup fails
(`ValidateOnStart`) otherwise. With customer connection pooling enabled, `PerServer` must also not
exceed half the configured maximum pool size. The limits are the approved defaults, not capacity
guarantees; hosts can override them. The isolated E2E host keeps the defaults: it runs journeys
serially with one Playwright worker, although every fixture shares one account. The previous
single `Inference:MaxConcurrentRequests` (8) no longer exists.

**Pool sizing.** The Customer connection string does not set `Maximum Pool Size`, so Npgsql's
default of **100** applies and the half rule allows up to 50 permits; the default 32 fits and
leaves 68 connections for allowance accounting and ordinary module operations. A host that sets a
smaller pool must lower `PerServer` or raise the pool to at least twice `PerServer` (64 for the
defaults). Total PostgreSQL connections are replicas × pool size.

Concurrency admission runs after authentication, authorization, actor establishment and the
membership-aware tenant lookup, but before endpoint execution opens a module transaction. The
short organization lookup is outside the concurrency guard. Nonmembers receive the ordinary
tenant refusal without accessing the organization bucket. Excess requests receive HTTP **429**
with code `inference.concurrent-request-limit` and a problem extension `scope` (`user`, `organization` or
`server`) naming the limit that was hit; the title, type and absent detail are unchanged and the
front end still shows its busy message. There is no queue and rejected requests reserve no credits.
The permit covers one HTTP operation, including its native agent/tool turns, and is released on
completion, failure or cancellation. Saved proposals awaiting a later human decision consume no
permit. Reads, normal business writes and proposal Apply/Discard remain outside this policy.

Every limited endpoint sits under `/api/organizations/{organizationSlug}`. The tenant resolver
supplies the same organization ID for current and historical addresses, so an address change
doesn't reset capacity while requests are in flight. Historical addresses still redirect to the
current address when a permit is available. The host singleton owns and disposes both the chain
and its three partitioned limiters at shutdown.

**Scaling.** Every limit is per Server process, so capacity grows with the number of Server
instances; installation/organization allowance remains the shared database spending authority.

**Scalability follow-up (not implemented).** The ceiling is not the true bottleneck: each
in-flight conversation holds a customer database connection and open transaction while the provider
runs (up to the 900-second SDK timeout, longer with tool loops), because history, checkpoints and
the selected head commit together. Limiting only the provider client would allow waiting requests
to exhaust the pool first. Raising capacity beyond what the pool supports requires releasing the
connection during provider execution, which needs a separate consistency/recovery design (see
[ADR 0011](../adr/0011-bound-request-driven-inference-before-transactions.md)). Tune replica count,
pool size and limits from workload measurements. Native
[ASP.NET Core concurrency limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0#concurrency-limiter),
[chained limiters](https://learn.microsoft.com/en-us/dotnet/api/system.threading.ratelimiting.partitionedratelimiter.createchained)
and [Npgsql pool parameters](https://www.npgsql.org/doc/connection-string-parameters.html) own the
underlying facilities.

## Working-context retention

Hiring authoring flows pass `AuthoringHistoryPolicy`, a Hiring pass-through to the shared
`AgentHistoryPolicy` in `Umbrine.Inference`, as the native reducer to Gloaming's EF history provider. Default standalone
in-memory history uses the same policy. MAF's `SlidingWindowCompactionStrategy` keeps complete
user turns and their tool exchanges together: retain up to 24 turns, reduce sooner above
131,072 estimated history tokens (128K), and preserve at least the newest two turns. Reduction makes
no model calls. Explicitly supplied history providers remain the caller's responsibility.
The separate conversation lifetime cap is 100 stored user turns; it does not reset when working
history is compacted. Earlier turns remain in the complete visible transcript, which v1 retains
indefinitely ([retention](03-agent-persistence-implementation.md#retention-and-erasure)).
The allowance transport separately rejects serialized message payloads over 2 MiB.
Allowance reservations still conservatively count encoded bytes plus output/instruction overhead.

Retained model context is bound to the source snapshot it was built from. Every Hiring
reviewed-draft conversation whose input carries a source fingerprint selects it through
`AuthoringRefinementContext`: candidate briefs, interview preparation, Opening authoring, Opening
blueprints, interview content items, interview content batches and interview reports. A
refinement resumes the selected checkpoint/working history and supplies the previous proposal only
while the conversation's recorded fingerprint equals the current one. Otherwise it starts a fresh
native session from the currently admitted and authorized input, without the previous proposal or
earlier turns; Opening authoring also starts that session with no earlier catalogue observations,
including after an Apply that changed the Opening's own sources.
Removed, deselected or no-longer-authorized source text therefore cannot return to the provider
through history or a carried-forward proposal. Size reduction is not an authorization filter. The
visible transcript keeps every turn and is never replayed to the model. Criterion and Opening type
conversations have no selected sources: their input is the record's own draft, and Opening type
catalogue observations are criteria the author must still be allowed to view on every turn.

The shared composer has no HTML character cutoff: pasted messages stay intact. Both authoring
agents admit their complete serialized current input (draft, Background notes, instructions and,
for Opening types, the previous proposal) using MAF's native `CompactionMessageIndex` estimate
against the same 128K budget. Oversized submissions return the localized
input-limit error before inference; the composer retains them for editing. Its height grows from
four to ten lines, then scrolls internally on desktop and mobile.

The pinned native estimator uses UTF-8 text bytes / 4 when no tokenizer is supplied. Admission
checks the current input; history reduction handles retained turns. Neither is an exact
model-tokenizer bound, and they do not bound an in-flight tool loop or include static instructions
and tool schemas in the current-input estimate. History reduction deliberately loses older chat
context; current saved content/Background notes and, for
Opening types, the latest proposal are supplied again on refinement. The independent visible
transcript remains complete, as do audit and committed checkpoint ownership. No bespoke
compaction algorithm or Gloaming change is introduced. The native compaction API is experimental
in MAF 1.28.0; its diagnostic suppression is limited to the policy factory.

Production-workflow tests reconstruct
both authoring graphs from PostgreSQL between turns and verify that older working context is
removed while all submitted visible instructions remain available.

## Checkpoint compatibility and execution revisions

The nine persisted Hiring authoring workflows separate recovery contracts from implementation
and prompt provenance. `CheckpointVersion` identifies the compatible graph and persisted state;
its existing value also remains the graph name/state namespace. Compatible code refactoring,
prompt improvements, logging and sampling changes must leave that value, executor/agent IDs,
agent names, port identities, state keys and compatible serialized types unchanged.

Each workflow's `ExecutionRevision` records its checkpoint contract, an independent numeric
implementation revision and the participating agents' existing `PromptVersion` identifiers.
Opening and Opening type also include the shared Criterion specialist's prompt version. New
instruction/proposal transcript entries retain this metadata in their payload, including failed
inference attempts; ordinary progress and terminal activities do not claim a generation occurred.
It is diagnostic provenance rather than an extra user-facing activity. Older entries are left
untouched. Prompt and implementation revisions are never used to refuse checkpoint recovery.
The existing database `WorkflowVersion` field now explicitly stores the checkpoint contract.
No table rewrite, backfill or replacement checkpoint format is required.

Increment the implementation revision for compatible workflow-code changes and the affected
agent's prompt version for instruction changes. Change the checkpoint contract only when graph
structure, identities, pending-request types or stored state can no longer be recovered safely.
A stricter business rule still applies during current domain validation and Apply; checkpoint
compatibility does not authorize adoption of an invalid or stale proposal.

Before 1.0 there is no compatibility with data stored by earlier versions (maintainer decision 8,
the policy Gloaming also adopts). A changed contract stops admitting pending runs of the
superseded one: the conversation query excludes them, and the user starts a fresh run from saved
authoring content or discards. Umbrine keeps no superseded graph builders, legacy readers or
committed checkpoints from earlier builds. Never admit an old contract by relaxing a string
comparison, rewriting a native checkpoint or aliasing a state namespace. Discard remains
independent of native recovery and preserves its saved history.

Umbrine's checks of the current contract are the offline graph tests, which start, checkpoint and
resume each graph with the current builders (Accept reuses the proposal without inference; Refine
keeps prior assistant history), and the PostgreSQL conversation tests, which cover application
ownership, transactions and domain adoption. Gloaming rejects a checkpoint write nested deeper
than 64 JSON containers before saving it; the restored-conversation compaction test drives 25
refinements through real PostgreSQL checkpoint writes, so it fails if they exceed that bound.
It is the only Umbrine check of this obligation.

## Shared drafting composition

The [Hiring composition guide](../../hiring/03-authoring-composition.md) owns the current reusable
Criterion drafting steps and the Opening/Opening type planner graphs. Parent plans cannot contain
rubric text. Shared native executors perform sequential drafting and assembly before review;
no response adapter or nested drafting tool is retained. Evaluation execution delegates run the
production graphs up to their typed human-review requests and preserve native Microsoft
evaluator/report contracts. There are no separate proposal-only graph builders.

## Graph execution and iterative review

```mermaid
flowchart LR
  Input[Prepare input] --> Agent[Native criterion agent]
  Agent --> Validate[Prepare typed proposal for review]
  Validate --> Review[Typed human review port]
  Review --> Decision{Decision}
  Decision -->|Refine latest draft| Input
  Decision -->|Accept or discard| Result[Domain outcome]
```

The input is notes, an optional current draft, feedback and explicit change scope. Description/rubric-only proposals may retain unfinished fields outside scope; whole-criterion proposals require complete content. Preparation validates/bounds the
input, queues its workflow state and sends chat messages followed by a `TurnToken`.
The agent executor buffers the messages; receiving the token invokes that specific bound agent
with its existing session. Its response and a turn token travel to the validation executor.
That executor uses the chat protocol to process the completed response, without calling a model.
The shared drafting graph's `ReadResult` is **after** the agent. `ChatProtocolExecutor` buffers response messages until
their `TurnToken`, then invokes `TakeTurnAsync` once for that completed turn. A plain executor
could implement the same buffering, but would repeat native protocol handling. `ConfigureProtocol`
retains those native input handlers and declares the outgoing typed result;
graph edges still determine its destination. `AutoSendTurnToken=false` prevents forwarding an
agent activation token into the typed review path. This adapter performs native typed response
conversion, business validation and typed result construction; it is neither a pre-agent
validator nor an additional agent call.
Business validation enforces the selected [rating scale](../../hiring/02-definitions.md#hiring-and-growth-meanings)
and bounds the criterion content. Invalid output fails; there is no automatic repair loop.

Routing comes from configured edges, conditions, message types and optional target IDs.
A token is not a global instruction to whichever agent happens to run next. If multiple agent
executors receive both messages and tokens through matching edges, each can run. A non-agent
executor runs its matching handler. Use direct/conditional edges for routes, fan-out for branch
delivery and fan-in for an explicit join; MAF schedules execution in supersteps. Application code
does not manually traverse every path.

`SendMessageAsync` queues downstream work through those edges. `QueueStateUpdateAsync` queues
checkpointable workflow state; `ReadStateAsync` reads that state, not an input port. State
visibility follows native superstep/commit semantics. `YieldOutputAsync` emits an output to the
host; it is not an implicit downstream message. A `RequestPort` instead suspends its route and
emits a correlated request for external input. The host answers through `request.CreateResponse`.
[Chat protocol](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/ChatProtocolExecutor.cs),
[edge delivery](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Execution/DirectEdgeRunner.cs).

The review decision accepts the stored proposal, discards it, or sends the latest manually
edited draft/proposal plus feedback around the refinement edge. History is retained between
turns. Accept returns a domain outcome; saving/publication still requires the caller's permission,
concurrency and explicit adoption checks. Human review is distinct from native tool approval.
The criterion agent currently needs no tools.

### Native turn buffering

At the pinned revision the buffer is a `List<ChatMessage>` in native
`StatefulExecutor` workflow state. It is not the agent's conversation history and does not
assemble HTTP/SSE token fragments. Single messages and message collections append to that
state. A received `TurnToken` invokes the derived handler with the accumulated list. After a
successful handler return, the base optionally forwards the token and resets the list.
Failure does not pass through that successful-reset path. Recovery still depends on the last
committed native checkpoint; this mechanism does not guarantee exactly-once provider calls.

The native agent host also implements this protocol. With our incoming-message forwarding
disabled, it sends its filtered response messages, then a completion token when it has no
outstanding external requests. A tool approval can therefore suspend the agent's turn without
presenting its pending request as a completed criterion proposal. `ReadResult` accumulates
only this turn's response and converts it when that token arrives. With no tools, this normally
means one response batch followed by a token; its value is protocol compatibility rather than
complex buffering work. `EmitAgentResponseEvents` controls host-observable events, not the
downstream message contract. Sources: [chat protocol](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/ChatProtocolExecutor.cs),
[state handling](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/StatefulExecutor.cs),
[agent host](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/AIAgentHostExecutor.cs).

The current graphs use the native agent binding and a small protocol adapter. A typed executor
that directly calls `agent.RunAsync<T>` is a possible future composition, but must retain and
restore the native session and explicitly expose tool-approval/external-input interruptions to
the graph. A plain executor does not inherit the native agent host's request-port integration.
Use the current binding when those protocol capabilities are needed; neither composition requires
a custom scheduler or checkpoint format.

## Recovery verification and production hosting

Retain one integration test for **our criterion graph**: generate, restore/refine, then
restore/accept. Each stage reconstructs the graph, agent, checkpoint manager and native file
store. It checks that our stored proposal, pending request and native conversation survive;
refinement makes one new fixture call and acceptance makes none. It is an integration
test of Umbrine wiring, not a model-quality eval or a new framework checkpoint specification.

The test drains `WatchStreamAsync(blockOnPendingRequest: false)` through the completed superstep
before selecting the waiting checkpoint. Restoration calls `ResumeStreamingAsync` on that
checkpoint; it does not resend the original input. Keep the test agent-independent in its use of
native stores/runtime; add coverage only when a new Umbrine graph introduces different behavior.

File checkpoints are an exclusive-process development/test store. Hiring composes Gloaming's EF checkpoint and history stores for request-driven authoring; the [persistence guide](03-agent-persistence-implementation.md) records transaction and recovery ownership. There is no distributed workflow host yet. Assess Microsoft's separate Durable Task
integration when introducing long-lived distributed execution. The future host owns authorized
conversation/head selection, version compatibility, concurrency and business-effect idempotency.
The [API reference](03-agent-framework-api.md) records those boundaries and native alternatives.

## Provider and secret setup

Direct OpenAI is the local/live-evaluation default. `Inference:Provider` selects `OpenAI` or `Foundry`; this changes only
client composition. MAF agents, native graphs, durable history/checkpoints, allowance admission,
Microsoft evaluators and native reports retain their existing ownership.

Both providers use the official Responses SDK and `AsIChatClientWithStoredOutputDisabled`.
Storage stays disabled, timeouts default to 900 seconds and SDK retries remain zero. Generation
options still belong to agents/callers. Provider errors stay native internally; application/eval
boundaries expose sanitized classifications, never raw provider responses or credentials.

For OpenAI, the endpoint is `https://api.openai.com/v1/`. Logical Terra/Sol selections default
to `gpt-6.1-terra` / `gpt-6.1-sol`; optional `Inference:OpenAI:TerraModel` and `SolModel` settings
can pin concrete model IDs. The [official model catalogue](https://developers.openai.com/api/docs/models)
and [API authentication reference](https://developers.openai.com/api/reference/overview) were checked
on 4 November 2026. No Azure resource name or deployment alias is required.

Start the local or manual eval AppHost, then use dashboard
**Enter values** and **Save to user secret** for **`openai-api-key`**. Only Server (local) or the
evaluator (live evals) receives it, as `Inference__OpenAI__ApiKey`. Local injection can be disabled
with `Inference:Enabled=false`. E2E stays deterministic and receives no provider credentials;
portals, Operator and the email Worker receive none.

Ordinary evaluation profiles run the .NET evaluator console from Nx. Offline profiles need
no credentials. Live profiles read the existing eval user-secret store or the CI environment,
including the `Parameters__*` names used by the manual eval AppHost. The manual dashboard and
the explicit hosted evaluation target remain available for verifying Aspire configuration.

Each AppHost keeps its own store: `umbrine-local-apphost` and `umbrine-evals-apphost`. Save the
key in both dashboards for both workloads. Matching parameter names alone do not share secrets.
Other projects under the same OS user can deliberately load a store by its `UserSecretsId`.
Credentials are neither copied by scripts nor stored in the repository.

Foundry remains an explicit alternative with `Inference:Provider=Foundry`:

| Parameter | Value |
| --- | --- |
| `foundry-api-key` | Masked Foundry resource key |
| `foundry-resource` | Resource name; omitted when both endpoint overrides exist |
| `foundry-terra-deployment` | Deployment alias when Terra is selected |
| `foundry-sol-deployment` | Deployment alias when Sol is selected |

Optional `Inference:Foundry:ResourceEndpoint` / `OpenAIEndpoint` override the derived
`https://{resource}.services.ai.azure.com/` / `https://{resource}.openai.azure.com/openai/v1/`.
Only HTTPS without URL credentials, queries or fragments is admitted. Deployment aliases remain
independent from logical model IDs. Existing saved Foundry parameters remain unused under OpenAI.
New conversations capture the selected provider's model/deployment binding. There is no provider-switch
migration for pending conversations; start a new conversation if a captured deployment is unavailable.
Apply/discard make no model call.
Transcription is still future scope.

## Evaluation runners and commands

`Evaluation:Agent=hiring-criterion` selects the criterion suite. The shared runner accepts an
`AgentEvaluationSuite` with native `EvalItem` scenarios, agent factory/defaults, check/judge
factories and expected metric outcomes. Umbrine adapts that definition into `Gloaming.Evaluations.EvaluationSuite` cases, targets and
native checks. Gloaming owns bounded matrix execution, cooperative per-attempt timeout/cancellation,
shared physical-call admission and the typed ledger. Umbrine owns provider/agent creation,
scenario checks, judge configuration, calibration policy and native reporting projection. An independent greeting suite in tests verifies that the harness has no Hiring
input or output dependency. Empty `Evaluation:Models`
uses the criterion agent's default model; absent generation overrides use its actual defaults.
Model comparisons require an explicit comma-separated `Models` selection. `BaselineModel`
selects the reference target for Gloaming's paired numeric deltas; the `compare` profile uses
Terra as its baseline. Deltas are observations, not an automatic winner or acceptance threshold.
The dataset version is the SHA-256 of its source JSON, separate from prompt/schema/scorer versions.
Native judges have
independent `JudgeModel`, `JudgeReasoningEffort` and `JudgeMaxOutputTokens` settings. Microsoft
quality evaluators set sampling values unsupported by the selected reasoning judge models, so
only the judge client uses native `ConfigureOptions` to clear those values. Other clients retain
their caller's options.

Root pnpm commands cover the following scenarios. Budgets include generation and judge calls
for the current criterion datasets, one repetition and the configured agent model. Only the
explicit comparison profile selects both generation models.

| Command | Scenario | Maximum provider calls |
| --- | --- | --- |
| `pnpm test:eval` | Thirteen deterministic fixture cases; no Aspire or credentials needed | 0 |
| `pnpm evals:offline:aspire` | Same fixtures through the isolated eval AppHost lifecycle | 0 |
| `pnpm evals:generate` | Thirteen live generations with deterministic checks, no judges | 13 |
| `pnpm evals:smoke` | One live case with relevance, coherence and domain judges | 4 |
| `pnpm evals:regression` | All thirteen cases with all three judges | 52 |
| `pnpm evals:compare` | Judged thirteen-case matrix on Terra and Sol | 104 |
| `pnpm evals:calibrate:development` | Six fixed development proposals, domain judge only | 6 |
| `pnpm evals:calibrate:validation` | Seven fixed validation proposals, domain judge only | 7 |
| `pnpm evals:calibrate` | All thirteen fixed calibration proposals | 13 |

`pnpm test:eval` and the profile commands invoke the native evaluator console through Nx. Native
reports are retained under `.artifacts/test-runs/<run-id>/evaluation/`. `pnpm test:eval:hosted`
selects the explicit xUnit check for the eval AppHost lifecycle. Both paths retain the same
profile gates, call budgets, metrics, and native report writers.

Profile commands accept `--Evaluation:Key=Value` or the existing `--environment Evaluation__Key=Value` options:

```bash
pnpm evals:smoke --environment Evaluation__Case=refine-description
pnpm evals:generate --environment Evaluation__Case=english-scale --environment Evaluation__MaxCalls=1
pnpm evals:regression --environment Evaluation__Repetitions=2 --environment Evaluation__MaxCalls=104
pnpm evals:smoke --environment Evaluation__Models=gpt-6.1-sol
pnpm evals:config
```

Select just the affected cases or a tagged set. Comma-separated case IDs are alternatives;
tags must all match. Current tags include `authoring`, `refinement`, `preservation`,
`source-notes`, `robustness`, `alternative-scale` and `partial-scope`. Selection and unknown-ID
validation use Gloaming's runner. Registered suites are `hiring-criterion`, `hiring-opening-type` and `hiring-opening`.

```bash
# Offline commands accept ordinary configuration arguments directly.
pnpm test:eval --Evaluation:Case=refine-description,english-scale
pnpm test:eval --Evaluation:Tags=refinement,partial-scope
# Hosted commands forward selection through the test environment.
pnpm evals:generate --environment Evaluation__Tags=source-notes --environment Evaluation__MaxCalls=2
pnpm evals:compare --environment Evaluation__Case=refine-description --environment Evaluation__MaxCalls=8
```

Agent-specific presets live in `eng/project.json` as Nx configurations instead of root script
aliases. For example, `pnpm exec nx run repository:evals-offline:candidate-briefs` selects the
offline candidate brief fixtures. The `evals-offline`, `evals-smoke`, `evals-regression` and
`evals-calibrate` targets compile matching Release prerequisites and invoke native profile
entry points, preserving agent/case settings and call budgets. Offline fixtures use the evaluator console with Live/Judge/Calibration disabled. Use
`-- --environment Evaluation__Key=Value` after an Nx target to forward extra options. Paid profiles retain the authorization rules below.

The Opening type and Opening suites expose their own `repository:evals-*:opening-types` and
`repository:evals-*:openings` offline/smoke/regression/calibration commands. Each regression contains nine
cases; the smoke cap is 17 calls and the full cap is 153, including parent catalogue loops,
up to four specialist Criterion tasks per evaluation case and one Sol judge per case. These
case-specific specialist caps bound live evaluation cost; production criterion delegation remains
subject to its organization allowance and the 20-draft per-request cap (at most 32 provider calls
per Opening or Opening type request; the 100-item scope limit is separate). Every transport call, including
specialist calls, uses Gloaming's shared physical-call counter. The
[Hiring implementation](../../hiring/03-authoring-composition.md#native-execution-and-recovery)
owns native execution/recovery constraints; the [shared composition](../../hiring/03-authoring-composition.md#evaluation-and-verification)
owns the evaluation contracts. Offline fixtures exercise the production graph with distinct
planner and specialist responses; calibration evaluates retained outputs.

Interview content exposes `repository:evals-*:interview-content` and `repository:evals-*:interview-content-batches`
for the same four profiles. Single-item regression runs seven cases with a fourteen-call cap;
batch regression runs eight with a sixteen-call cap. Generation uses
the configured production Terra model and a separate Sol judge. The [library implementation](../../hiring/03-interview-content-library-implementation.md#bulk-drafting-and-native-composition)
records semantic duplicate/exclusion controls. The [timing/scope implementation](../../hiring/03-interview-content-timing-and-scope.md#scope-sensitive-timing)
owns metadata guards and focused `interview-content-timing` and `interview-content-batches-timing`
configurations. Individual run results stay in the evaluation artifacts described above.

`repository:evals-{offline,smoke,regression,calibrate}:blueprints` selects `hiring-opening-blueprint`.
The four-case regression cap is eight provider calls; four fixed judge controls use four calls.
The [blueprint implementation](../../hiring/03-opening-interview-blueprint-implementation.md#native-authoring-and-review)
owns protected-section/budget checks and the synthetic-data boundary.

`repository:evals-{offline,smoke,regression,calibrate}:candidate-briefs` selects `hiring-candidate-brief`.
Four synthetic regression cases use the production Terra generator and a Sol task judge, with an
eight-call cap; four fixed calibration controls use four judge calls. The [candidate increment](../../hiring/03-candidates-and-briefs-implementation.md#native-assistance-and-source-changes)
owns source-faithfulness and uncertainty checks. Automated runs contain no real candidate data.

`evals:config` resolves the saved key/resource/deployment parameters through the eval AppHost's
normal configuration, including both model deployments. It neither starts the evaluator nor
makes provider calls. It is an explicit local/credentialed-CI check, not part of the ordinary
unconfigured test suite. All hosted commands accept normal .NET options such as
`--configuration Release --no-build`.

The profile fixes live/judge/calibration mode. Overrides support agent/case/tag/model/baseline selection,
repetitions, call budget, generation/judge options and request timeout; secrets are never CLI
arguments. An expanded matrix must fit the explicitly selected budget or preflight fails before
provider calls. `Repetitions` accepts 1–3. Generation `MaxOutputTokens` and `ReasoningEffort`
override actual agent defaults only when supplied. `TimeoutSeconds` defaults to 900. Judge
defaults are Sol, low reasoning and 4,096 output tokens. Both generation and judge calls count
against a shared physical-call budget. SDK retries and response caching are off.

For manual parameter entry in the Aspire dashboard, use `pnpm evals:start` and `pnpm evals:stop`.
Run a named hosted evaluation separately to execute the evaluator:

```bash
pnpm evals:start -- --Evaluation:Live=true
# Enter and save the parameters in the dashboard.
pnpm evals:stop
```

Hosted tests own independent instances and never attach to or stop the manual CLI AppHost.
Its existing `UserSecretsId` is retained so saved parameters remain available; no credential
copying script or additional secret store is introduced. Native test disposal removes temporary
resources; result artifacts are retained.

CI invokes the same pnpm commands after pinned npm CLI and .NET setup. Provide live credentials
as environment-backed Aspire parameters (`Parameters__openai-api-key` for OpenAI, or the
Foundry parameters above when explicitly selected) from CI secrets; a hosted runner does not inherit the developer machine's
user-secret store. No key goes to ordinary E2E. Current CI exercises profile tests, direct offline fixtures, and the native-hosted Playwright suite. Paid runs remain explicit;
no nightly job is configured.

Normal judged runs compose native relevance/coherence evaluators with `CriterionQualityEvaluator`.
The latter uses a native MAF typed judge response and emits a standard BooleanMetric, short
reason and model/token/duration metadata. Its versioned rubric checks task fulfillment,
observable progression, preserved assessment thresholds and requested edit scope. The overall
gate requires all deterministic and judge metrics to pass. With `Judge=false`, only objective
contract/preservation checks run; a pass is not evidence of semantic usefulness.

Calibration scores fixed proposals with one domain-judge call each and no live generation.
The commands above select the development, validation or full split; labels and rationales
are not sent to the judge. Development examples cover an acceptable HTTP rubric, unrelated
coffee content, duplicate adjacent descriptions and silently raised thresholds. Validation
examples cover English's alternative scale, an out-of-scope edit, seniority leakage and harmless
paraphrasing.

Positive controls require all metrics to pass. Negative controls require the named semantic
metric to fail, with all deterministic metrics still passing and all results present and
error-free. Missing verdicts, malformed judge output and diagnostic errors cannot confirm a
negative label. The native negative row remains visibly failed in the report.

These are initial proposed labels for human review, not an established human-calibrated release
standard. Tune the grading rubric/model/threshold policy on development disagreements, then
measure validation separately. Do not keep fitting the validation set. A changed judge version
or case set requires another explicit calibration run. A targeted recheck after correcting a
case is not an untouched held-out result.

The adopted runner writes a typed `run.json` ledger, including errors, cancelled/unstarted
attempts and explicit output availability. Cleanup is awaited before returning; reports are
written with an independent token and an unsuccessful attempt yields a nonzero process exit.
Each attempt uses the configured `TimeoutSeconds` (900 by default), not Gloaming's shorter default.
Both live generation and judge clients use the same Gloaming physical-call cap; offline fixtures
make no provider calls. Application token/funding quotas remain separate.

Microsoft's native `ScenarioRunResult`, `HtmlReportWriter` and `JsonReportWriter` remain the
required report path, alongside Gloaming's additional ledger. They project actual available responses and native metrics into
`.artifacts/evals/{execution}/report.html` and `report.json`. There is no synthetic chat for an
attempt that produced no response; its error remains in the ledger. Reports retain usage,
interpretations, diagnostics, dataset/prompt/schema versions, target settings and timeout tags.
Gloaming's strict `EvaluationGate` checks complete usable metrics. Normal judged runs keep
Relevance, Coherence and CriterionQuality directly in the ledger and native reports; numeric
scores are available to baseline comparisons. `CalibrationExpectations` retains Umbrine's
expected-negative policy only for suites containing negative controls: a passing
`JudgeExpectation` metric confirms the expected verdict while untouched raw judge metrics
remain in ledger artifacts and native reports.
A contract failure or judge diagnostic error cannot be rescued by that expectation metric.
The local generic budget/gate/matrix implementation has been removed.

## Personnel checklist drafting evaluations

`repository:evals-{offline,smoke,regression,calibrate}:checklists` selects
`personnel-checklist-drafting`. The five regression cases execute the production MAF agent for
onboarding, offboarding, restored-session refinement, existing-work duplication and untrusted titles.
The agent retains its configured Sol model and native session serializer. Deterministic checks
share production title/count/duplication validation; native Relevance and Coherence judges accompany
a task-specific quality judge for useful suggestions, refinement and invented HR policy or decisions.
Four fixed positive/negative controls calibrate the task judge separately.

The smoke profile admits at most five provider calls. Full regression admits at most 25
(two generation calls and three judge calls per case); calibration admits four judge calls.
These are conservative preflight caps, with zero retries and the existing physical-call ledger,
strict gates and native reports. Offline fixtures require no provider calls and establish wiring
and contract behavior; they do not establish fresh model quality. Live execution retains the
explicit-allowance requirement below.

## Evidence and limits

### Aspire testing framework implementation

`Aspire.Hosting.Testing` **13.6.4** owns lifecycle management for automated evals and E2E. The official
[testing overview](https://aspire.dev/testing/overview/) describes native ownership, resource
cleanup, a disabled dashboard and randomized proxy ports. Pinned APIs were inspected with
`dotnet-inspect`; SourceLink identifies Aspire commit
`c89352703f78ae46de90fbf751ed8b52b77b89bf`.

The E2E AppHost hosts an explicitly started `playwright` executable resource. The test waits for
portal/worker readiness with a bounded startup deadline. Portals have HTTP readiness checks.
Endpoint references flow to Playwright, portal navigation/proxies, invitation origins and identity
callbacks. TypeScript tests read required injected origins without falling back to developer
addresses. Existing Playwright traces, screenshots and reporters remain in use.

Ordinary PostgreSQL/module/`WebApplicationFactory` tests retain their in-process access and
controlled authentication. They are not converted into separate-process tests. Native hosting
coverage complements them; disposal does not reset data between individual Playwright cases.
Manual local/eval dashboards continue to use the pinned npm Aspire CLI.

### Evaluation cost and development cadence

Offline fixtures, unit/integration checks and deterministic assessment of saved responses make
no provider calls. Live generation still consumes provider tokens with `Judge=false`; enabling
judges adds calls. Rejudging an existing response also consumes judge tokens even when no new
generation is needed. Offline success verifies contracts and wiring, not fresh model behavior.

Run offline checks routinely, select affected cases
for live checks when changing an agent/prompt/schema/settings, then run one bounded relevant
regression suite before completing that feature slice. Use the agent's configured model; model
comparisons remain explicit. Compute cost from the selected dataset/targets and suite generation/judge bounds. All paid runs retain an explicit allowance.

Nightly regression is an optional later CI choice, not a configured automation. If adopted,
bound its suite and budget and skip unchanged agent/prompt/dataset/configuration versions.
Judge changes require calibration as well as evaluation of generated content. Feature selection
must follow the inputs changed, rather than rerunning unrelated agent suites after every edit.

## Candidate interview preparation target

The [preparation implementation](../../hiring/03-interview-preparation-implementation.md#native-assisted-preparation)
composes the native reviewed-draft graph with read-only material search/read tools. Its versioned
synthetic regression cases, fixed judge-calibration outputs, semantic rubric and bounded
`repository:evals-*:preparation` commands are owned there. Generation uses the production Terra target;
Sol is the independent semantic judge. Native Microsoft metrics, reports and the existing
Gloaming ledger/call cap remain unchanged.

## Allowance refusal diagnostics

Reservation failures expose distinct error codes for installation and organization request/token
ceilings, missing/disabled policy, and oversized transport input. Native workflow runners retain
the originating policy code through execution failure; the frontend owns its human-readable text.
A funded organization can still be refused by the installation-wide ceiling. Retained token units
are conservative reservations, not provider-reported usage; failed reservations do not consume
usage. Policy changes preserve usage and record before/after values and actor attribution in audit.

Local policy is persisted operator data. Inspect current installation and organization limits in
the workforce portal rather than treating an earlier development allowance as a code default.
