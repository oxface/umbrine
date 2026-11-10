# MAF inference, workflow recovery and evaluations

Implementation record, 28–29 October 2026. [ADR 0009](../adr/0009-use-microsoft-agent-framework.md)
selects Microsoft Agent Framework (MAF); [pinned research](../research/03-agent-framework-research.md)
owns API/source evidence and recovery pitfalls. The subsequent [criterion authoring implementation](../../hiring/03-criterion-authoring-implementation.md) now connects customer inference endpoints, explicit persisted organization allowance policies, private PostgreSQL conversations/checkpoints, an editor and business adoption.

## Ownership and client configuration

Pinned packages: `Microsoft.Agents.AI`, `.OpenAI` and `.Workflows` **1.26.0**;
`Microsoft.Extensions.AI.Evaluation`, `.Quality` and `.Reporting` **10.11.0**;
OpenAI transport **2.14.0**. NuGet locks retain the resolved dependency graph.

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
dropping distinct assessment content is not. The Criterion output allowance was raised from 4K
to 32K to accommodate detailed rubrics; this reserves capacity rather than requiring long output.
The semantic judges and source-detail regression/calibration cases enforce the same distinction.
Opening type proposals also distinguish an additive Extend intent from broader reconciliation.
The intent accompanies the existing Reuse/Revise operation: Extend with full content updates an
observed pending draft on explicit Apply or creates a new draft revision from a published source.
Only conflicting pending-draft reconciliation keeps an unchanged editing handoff. Current evals reproduce the
shortened Expert description, its complete source, an already complete match and individual
criterion repair. Call budgets remain explicit; the configurable admission ceiling is now 200
calls to accommodate the 104-call two-model comparison and 117-call Opening type regression.

## Working-context retention

Follow-up 31 October 2026: both Hiring authoring flows now pass the shared Hiring-owned
`AuthoringHistoryPolicy` native reducer to Gloaming's EF history provider. Default standalone
in-memory history uses the same policy. MAF's `SlidingWindowCompactionStrategy` keeps complete
user turns and their tool exchanges together: retain up to 24 turns, reduce sooner above
131,072 estimated history tokens (128K), and preserve at least the newest two turns. Reduction makes
no model calls. Explicitly supplied history providers remain the caller's responsibility.
The separate conversation lifetime cap is 100 stored user turns; it does not reset when working
history is compacted. Earlier turns remain in the complete visible transcript.
The allowance transport separately rejects serialized message payloads over 2 MiB, replacing its
old 120,000-byte cap that could refuse calls before the expanded token window was reached.
Allowance reservations still conservatively count encoded bytes plus output/instruction overhead.

The shared composer has no HTML character cutoff: pasted messages stay intact. Both authoring
agents admit their complete serialized current input (draft, Background notes, instructions and,
for Opening types, the previous proposal) using MAF's native `CompactionMessageIndex` estimate
against the same 128K budget. This replaces the original 4,000-character instruction limit and
24,000/240,000-character serialized-input limits. Oversized submissions return the localized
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
in MAF 1.26.0; its diagnostic suppression is limited to the policy factory.

The [coding review](../research/03-coding-standards-review.md#native-compaction-implementation)
records the inspected API and the adopted coding-convention follow-up. Production-workflow tests reconstruct
both authoring graphs from PostgreSQL between turns and verify that older working context is
removed while all submitted visible instructions remain available.

## Checkpoint compatibility and execution revisions

The eight persisted Hiring authoring workflows separate recovery contracts from implementation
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

A genuinely breaking deployment must either retain a tested builder for the old contract until
its pending runs finish, or offer an explicit fresh run from saved authoring content. The current
pre-v1 builds do not retain superseded graph builders. Never admit an old contract by merely
relaxing a string comparison, rewriting a native checkpoint or aliasing a state namespace.
The reported `interview-content-batch-v1` checkpoint has both the old agent identity
`HiringInterviewContentBatch_hiring_interview_content_batch_v1` and the old state scope;
the current v3 builder therefore cannot resume it unchanged. Discard remains independent of
native recovery and preserves its retained history.

`pnpm test:workflow-compatibility` restores committed native Criterion and bulk interview-content
review checkpoints with the current production builders. Accept must reuse the retained proposal
without inference; Refine must keep prior assistant history and perform only its requested turn.
The fixtures cover the specialist Criterion graph and shared single-agent review graph. Existing
PostgreSQL conversation tests cover application ownership, transactions and domain adoption.
These fixtures are never regenerated by a normal test run or CI. For an intentionally new
checkpoint contract, update the explicit capture test's filenames/contracts and capture into an
empty directory with the offline fixture clients:

```bash
UMBRINE_CHECKPOINT_FIXTURE_OUTPUT=/absolute/path/to/empty-directory \
  dotnet test --project tests/Umbrine.InferenceTests --explicit only \
  --filter-class Umbrine.InferenceTests.Hiring.CheckpointCompatibilityTests
```

Inspect the new baseline before committing it. Capture refuses to overwrite an existing fixture;
never refresh the old baseline simply to make a compatibility failure pass.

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

### Native turn buffering and executor alternatives

Source inspection on 29 October confirms that the buffer is a `List<ChatMessage>` in native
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

The following is design pseudocode, not a second implemented workflow. Both approaches use
MAF for graph routing, native checkpoints and the typed human-review port:

```text
A. Native agent binding                    B. Typed executor calls the agent

PrepareInput(input)                        DraftCriterion(input)
  save current input                         save current input
  send messages + TurnToken                   ensure native AgentSession
                                             result = await agent.RunAsync<CriterionDraft>(
Native agent host                              message, session)
  ensure native AgentSession                 validate generated candidate
  await agent.RunAsync(...)                   save proposal
  send response messages                     send CriterionReviewRequest
  send completion TurnToken
                                           Native checkpoint hooks on this executor:
PrepareReview (ChatProtocolExecutor)          serialize session with agent.SerializeSessionAsync
  on messages: append to turn buffer          restore with agent.DeserializeSessionAsync
  on token: native typed conversion
  validate generated candidate             Both continue to:
  save proposal                              RequestPort -> accept/refine/discard
  send CriterionReviewRequest
```

Approach B is valid MAF usage and makes the typed input/output flow more direct. Its executor
must preserve the native session across iterations and graph restoration; saving only the
proposal or recreating the session on every turn loses history. It also takes responsibility
for exposing future tool-approval/external-input interruptions to the graph. Native agent
function invocation still works, but an arbitrary `Executor` does not automatically gain the
built-in agent host's request-port integration. There is no need for a custom graph scheduler
or checkpoint format in either approach.

For the planned native tool/HITL capabilities, the current recommendation is A, with the protocol
adapter kept small and [domain rules](../../hiring/03-first-authoring-design.md#validation-ownership)
owned outside it. B remains a reasonable option for an intentionally simple typed generation
step if its smaller visible graph justifies owning the session/interaction adapter. No change
of executor approach was selected in this review.

## Recovery verification and production hosting

Retain one integration test for **our criterion graph**: generate, restore/refine, then
restore/accept. Each stage reconstructs the graph, agent, checkpoint manager and native file
store. It checks that our stored proposal, pending request and native conversation survive;
refinement makes one new fixture call and acceptance makes none. This replaces the separate
recovery executable and framework-only tool/parallel-port/evaluation tests. It is an integration
test of Umbrine wiring, not a model-quality eval or a new framework checkpoint specification.

The test drains `WatchStreamAsync(blockOnPendingRequest: false)` through the completed superstep
before selecting the waiting checkpoint. Restoration calls `ResumeStreamingAsync` on that
checkpoint; it does not resend the original input. Keep the test agent-independent in its use of
native stores/runtime; add coverage only when a new Umbrine graph introduces different behavior.

File checkpoints are an exclusive-process development/test store. Hiring composes Gloaming's EF checkpoint and history stores for request-driven authoring; the [persistence guide](03-agent-persistence-implementation.md) records transaction and recovery ownership. There is no distributed workflow host yet. Assess Microsoft's separate Durable Task
integration when introducing long-lived distributed execution. The future host owns authorized
conversation/head selection, version compatibility, concurrency and business-effect idempotency.
The [research](../research/03-agent-framework-research.md) records those boundaries and native alternatives.

## Provider and secret setup

Direct OpenAI is the local/live-evaluation default as of 4 November 2026, following the
end of the Azure trial. `Inference:Provider` selects `OpenAI` or `Foundry`; this changes only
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

The manual eval AppHost exposes provider parameters by default; its evaluator still requires an
explicit start. Offline profiles pass `Evaluation:Live=false` and need no key. Native hosted eval/config
checks explicitly load the eval store and CI environment parameters; native test hosting otherwise
isolates those inputs.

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
| `pnpm evals:offline` | Thirteen deterministic fixture cases; no Aspire or credentials needed | 0 |
| `pnpm evals:offline:aspire` | Same fixtures through the isolated eval AppHost lifecycle | 0 |
| `pnpm evals:generate` | Thirteen live generations with deterministic checks, no judges | 13 |
| `pnpm evals:smoke` | One live case with relevance, coherence and domain judges | 4 |
| `pnpm evals:regression` | All thirteen cases with all three judges | 52 |
| `pnpm evals:compare` | Judged thirteen-case matrix on Terra and Sol | 104 |
| `pnpm evals:calibrate:development` | Six fixed development proposals, domain judge only | 6 |
| `pnpm evals:calibrate:validation` | Seven fixed validation proposals, domain judge only | 7 |
| `pnpm evals:calibrate` | All thirteen fixed calibration proposals | 13 |

AppHost-backed commands select an explicit xUnit test in `tests/Umbrine.AppHostTests`.
`Aspire.Hosting.Testing` 13.6.4 builds and starts the eval AppHost in the test process, gives it
an isolated runtime with randomized endpoints and disposes its resources when the test exits.
The test explicitly starts `inference-evals`, awaits its terminal resource snapshot and asserts
exit code zero. A failed gate, startup failure or cancellation fails the test; cleanup uses native
async disposal. Microsoft evaluation reports remain under `.artifacts/evals/`.

The JavaScript lifecycle launcher and ownership-lock tests have been replaced by native hosting
and profile-policy tests. No custom start/stop polling or shared AppHost lock remains. Resource
console logs, including the native backlog, are captured as xUnit output; environment snapshots
and parameter values are not printed. Hosted tests use xUnit's `Explicit` flag and do not start
in ordinary solution test runs. Merely opening the manual dashboard still makes no paid calls.

Command names are retained; overrides now use native .NET test environment options:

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
pnpm evals:offline --Evaluation:Case=refine-description,english-scale
pnpm evals:offline --Evaluation:Tags=refinement,partial-scope
# Hosted commands forward selection through the test environment.
pnpm evals:generate --environment Evaluation__Tags=source-notes --environment Evaluation__MaxCalls=2
pnpm evals:compare --environment Evaluation__Case=refine-description --environment Evaluation__MaxCalls=8
```

The Opening type and Opening suites expose their own `evals:opening-types:*` and
`evals:openings:*` offline/smoke/regression/calibration commands. Each regression contains nine
cases; the smoke cap is 17 calls and the full cap is 153, including parent catalogue loops,
up to four specialist Criterion tasks per evaluation case and one Sol judge per case. These
case-specific specialist caps bound live evaluation cost; production criterion delegation remains
subject to its organization allowance and the 100-item scope limit. Every transport call, including
specialist calls, uses Gloaming's shared physical-call counter. The
[Hiring implementation](../../hiring/03-openings-implementation.md#independent-agent-verification-1-november)
records earlier native reports and verification limits; the [shared composition](../../hiring/03-authoring-composition.md#evaluation-and-verification)
records the current executor refactor. Offline fixtures exercise the production graph with distinct
planner and specialist responses; calibration evaluates retained outputs.

Interview content exposes `evals:interview-content:*` and `evals:interview-content-batches:*`
for the same four profiles. Single-item regression runs seven cases with a fourteen-call cap;
batch regression runs eight with a sixteen-call cap. Generation uses
the configured production Terra model and a separate Sol judge. The [library implementation](../../hiring/03-interview-content-library-implementation.md#verification)
records semantic duplicate/exclusion controls. The [timing/scope increment](../../hiring/03-interview-content-timing-and-scope.md#verification-and-evaluations) adds metadata guards, focused `:timing` commands, current native report locations and the latest bounded run.

`evals:blueprints:{offline,smoke,regression,calibrate}` selects `hiring-opening-blueprint`.
The four-case regression cap is eight provider calls; four fixed judge controls use four calls.
The [blueprint implementation](../../hiring/03-opening-interview-blueprint-implementation.md#evaluation-and-verification)
records native report evidence, protected-section/budget checks and the synthetic-data boundary.

`evals:candidate-briefs:{offline,smoke,regression,calibrate}` selects `hiring-candidate-brief`.
Four synthetic regression cases use the production Terra generator and a Sol task judge, with an
eight-call cap; four fixed calibration controls use four judge calls. The [candidate increment](../../hiring/03-candidates-and-briefs-implementation.md#verification-and-evaluation)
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

For manual dashboard work, `pnpm evals:start` and `pnpm evals:stop` remain available. Live
parameter entry can start without executing the resource:

```bash
pnpm evals:start -- --Evaluation:Live=true
# Enter/save parameters in the dashboard; starting the evaluator is a separate explicit action.
pnpm evals:stop
```

Hosted tests own independent instances and never attach to or stop the manual CLI AppHost.
Its existing `UserSecretsId` is retained so saved parameters remain available; no credential
copying script or additional secret store is introduced. Native test disposal removes temporary
resources; result artifacts are retained.

CI invokes the same pnpm commands after pinned npm CLI and .NET setup. Provide live credentials
as environment-backed Aspire parameters (`Parameters__openai-api-key` for OpenAI, or the
Foundry parameters above when explicitly selected) from CI secrets; a hosted runner does not inherit the VM's
user-secret store. No key goes to ordinary E2E. Current CI exercises profile tests, offline fixtures,
the offline hosted evaluator and the native-hosted Playwright suite. Paid runs remain explicit;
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
or case set requires another explicit calibration run. The 29 October scope-aware follow-up
corrected an ambiguous positive validation paraphrase after its judge disagreement; its targeted
recheck is not an untouched held-out result. The [criterion implementation record](../../hiring/03-criterion-authoring-implementation.md#verification)
records the disagreement, rationale, updated versions and focused live results.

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

## Evidence and limits

### Aspire testing framework implementation

The founder approved this migration on 29 October. `Aspire.Hosting.Testing` **13.6.4** replaces
manual JavaScript lifecycle management for automated evals and E2E. The official
[testing overview](https://aspire.dev/testing/overview/) describes native ownership, resource
cleanup, a disabled dashboard and randomized proxy ports. Pinned APIs were inspected with
`dotnet-inspect`; SourceLink identifies Aspire commit
`c89352703f78ae46de90fbf751ed8b52b77b89bf`.

`HostedEvaluationTests` uses the existing eval AppHost and `HostedBrowserTests` uses only the
separate disposable E2E AppHost. Each test owns its builder/application with async disposal and
passes the xUnit cancellation token through startup and completion waits. The common finite
resource helper uses native commands, snapshot predicates and console-log subscriptions.
A terminal state with a nonzero or missing exit code fails. Provider timeout/call budgets remain
in the existing evaluation engine; native test hosting does not replace evaluators or reports.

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

The 29 October development direction is to run offline checks routinely, select affected cases
for live checks when changing an agent/prompt/schema/settings, then run one bounded relevant
regression suite before completing that feature slice. Use the agent's configured model; model
comparisons remain explicit. A normal one-case judged criterion run uses up to four calls, and
the current thirteen-case judged suite uses up to 52. All paid runs retain an explicit allowance.

Nightly regression is an optional later CI choice, not a configured automation. If adopted,
bound its suite and budget and skip unchanged agent/prompt/dataset/configuration versions.
Judge changes require calibration as well as evaluation of generated content. Feature selection
must follow the inputs changed, rather than rerunning unrelated agent suites after every edit.

### Recorded verification

Live cases exercise the criterion agent and production parser. Deterministic metrics check
execution, valid domain shape and protected fields. Relevance/coherence judges assess general quality, while the criterion-specific judge checks
meaning, progression and scope. These remain model judgments; broader human calibration is
needed before they establish a release gate. The graph integration test checks recovery/wiring separately with fixtures.

Before the five-level review and client simplification, the initial live matrix passed **12/12**
scenarios with **36 calls**, including 24 judge calls. Historical reports are under
`.artifacts/evals/20261028T191946879Z-26653452/`. Calibration then used four judge calls: relevance
was 4/5 for the relevant control and 1/5 for the coffee rubric. Reports are under
`.artifacts/evals/20261028T192836960Z-b8cf9f13/`; its negative row is intentionally failed.
These runs used the prior prompt/schema/dataset and do not validate the revised five-level
agent. No new paid calls were made during the simplification.

The preceding simplification passed 95 solution tests. The subsequent typed conversion/shared
harness/semantic-judge changes add focused tests for independent suites, alternate scales and
missing judge verdicts; current verification is recorded below. The maintained AI suite focuses on the criterion contract,
option ownership, provider composition, eval gates/budgets/reporting and one graph recovery case.

The next live check matched **8/8 proposed calibration labels**, using eight Sol judge calls
and no generation calls. Reports are under `.artifacts/evals/20261028T215616850Z-a21e17c8/`.
That run's scenario names retained the generation-default Terra label; judge metadata records
Sol. The harness now labels calibration as `fixed-proposal`, excludes the generation model
matrix and requests only the selected judge deployment. The labels remain candidates for human
review even though the first development and validation subsets agreed with the judge.

A normal English-scale smoke then used **one Terra generation and three Sol judge calls**.
All deterministic checks and CriterionQuality passed; relevance scored 4/5 and coherence 5/5.
Reports are under `.artifacts/evals/20261028T220111655Z-bbb46f8f/`. This validates the selected
alternative scale and shared judged path, not the whole revised generation suite.

Before the native-host migration, **100 solution tests** passed (26 AI, 71 PostgreSQL/module/HTTP,
three architecture), along with all seven offline cases, build, formatting and lint.

The 29 October migration passed **117 ordinary tests**: those 100 checks plus 17 profile-policy
cases. Its three hosted entry points remain explicitly unselected in ordinary solution runs.
Native hosted offline evaluation passed all seven fixture cases in Debug and Release. The
parameter check resolved the existing Foundry key/resource and both deployment aliases without
starting inference. A deliberately nonexistent offline case exited 1 and correctly failed its
xUnit host, exercising failure propagation and disposal.

All **13 Playwright journeys** passed through the disposable native host in Debug and Release,
including SSO, invitations and cross-portal navigation with randomized endpoints. Native xUnit
TRX output retained evaluator case results and the Playwright summary. Release solution build,
locked restore, formatting, lint and browser type checks passed. No new provider calls were made;
after completion no AppHost sessions or disposable containers remained running.

The subsequent Gloaming capability audit exposed native case/tag selection and paired baseline
comparisons, separated dataset hashes from implementation versions, and retained normal judge
metrics directly instead of collapsing them into a calibration verdict. Focused verification
passed 36 inference tests, 19 profile-policy tests, all 11 offline cases and the documented
two-case `source-notes` selection. Build, formatting, lint and local documentation links passed.

One bounded live smoke passed with exactly four calls: one Terra generation and three Sol
judge calls. Relevance and Coherence both scored 5/5 and CriterionQuality passed. The native
Microsoft JSON/HTML reports and additional Gloaming ledger are under
`.artifacts/evals/f7cec543fb4a4e3595c1b534b3e201c5/`. Raw scores, reasons, diagnostics and usage
metadata are retained in both formats. This confirms reporting integration for the selected
case, not quality across the whole suite. No full paid regression or comparison was run.

## Candidate interview preparation target

The [preparation implementation](../../hiring/03-interview-preparation-implementation.md#native-assisted-preparation)
composes the native reviewed-draft graph with read-only material search/read tools. Its eight
synthetic regression cases, six fixed judge-calibration outputs, semantic rubric and bounded
`evals:preparation:*` commands are owned there. Generation uses the production Terra target;
Sol is the independent semantic judge. Native Microsoft metrics, reports and the existing
Gloaming ledger/call cap remain unchanged.

## Allowance refusal diagnostics

Reservation failures expose distinct error codes for installation and organization request/token
ceilings, missing/disabled policy, and oversized transport input. Native workflow runners retain
the originating policy code through execution failure; the frontend owns its human-readable text.
A funded organization can still be refused by the installation-wide ceiling. Retained token units
are conservative reservations, not provider-reported usage; failed reservations do not consume
usage. Policy changes preserve usage and record before/after values and actor attribution in audit.

The local development installation was explicitly raised to 20M monthly reserved token units
on 5 November 2026, retaining its 100-call monthly limit. This is persisted operator policy, not
a new default or a production entitlement.
