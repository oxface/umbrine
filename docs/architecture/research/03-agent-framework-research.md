# Microsoft Agent Framework: agents, durable state and evaluation

Research checked 28 October 2026 against Microsoft's .NET source and documentation. This
records verified framework capabilities and implementation guidance; it does not assert that
Umbrine has shipped conversation storage, business workflow hosting or a Hiring editor.
[AI behavior](../../platform/02-ai-assistance.md) owns human authority and product behavior;
[the Hiring authoring design](../../hiring/03-first-authoring-design.md) owns the first application.

## Evidence baseline and decision

Use Microsoft Agent Framework (MAF) for agent construction, session state, chat history,
context, tool execution, workflow graph traversal, typed external requests and checkpoints.
Use Microsoft's evaluation contracts/reporting for deterministic checks and model judges.
Umbrine supplies domain prompts, validation, authorization, resource budgets, storage integration
and business effects. A bespoke agent loop, graph scheduler, checkpoint format or approval
correlation protocol would duplicate framework facilities.

The source baseline is **`dotnet-1.26.0`**, released 23 October 2026, commit
**`9c8a3514a15a702f81bfda456d80c7ccaa4d2712`**. The relevant core packages
`Microsoft.Agents.AI`, `.Abstractions`, `.OpenAI` and `.Workflows` declare released version
**1.26.0**. Stable packages still contain individually experimental APIs; package stability does
not remove those annotations. Source dependencies include `Microsoft.Extensions.AI` **10.10.0**,
its `.Abstractions` and `.OpenAI` **10.10.1**, `Microsoft.Extensions.AI.Evaluation`/`.Quality`
**10.10.0**, and OpenAI **2.14.0**. The current evaluation/reporting package line independently
verified for Umbrine is **10.11.0**; the source baseline dependency is not the newest
evaluation-library release. The 10.11.0 package manifests identify
[`dotnet/extensions` commit `25f07afa51034e37b334210642d7dc5f191c142d`](https://github.com/dotnet/extensions/tree/25f07afa51034e37b334210642d7dc5f191c142d)
as their source. Keep resolved packages locked; do not use unbounded preview
versions based on an older tutorial. Evidence: [release](https://github.com/microsoft/agent-framework/releases/tag/dotnet-1.26.0),
[version properties](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/nuget/nuget-package.props),
[core package](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/Microsoft.Agents.AI.csproj),
[workflow package](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Microsoft.Agents.AI.Workflows.csproj),
[dependency pins](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/Directory.Packages.props).

Durable Task hosting has moved into a separate Microsoft repository. The additional inspection
baseline is **`de35f65e5245086701a5dc3b8ba328a5b4a1849f`** in
[`agent-framework-durable-extension`](https://github.com/microsoft/agent-framework-durable-extension/tree/de35f65e5245086701a5dc3b8ba328a5b4a1849f).
That source consumes core 1.23.0 and has its own package/release lifecycle. It is evidence for
the available hosting option, not proof of a tested 1.26.0 integration in Umbrine.
[Extraction decision](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/docs/decisions/0032-durable-azure-functions-extraction.md).

## Provider boundary and native agent construction

`AIAgent` is the agent execution abstraction. `ChatClientAgent` consumes
`Microsoft.Extensions.AI.IChatClient`; provider SDKs/adapters sit below that boundary. Common
`ChatOptions` carry instructions, tools, model selection, structured response format, output
limits, sampling and reasoning settings; `ChatClientAgentRunOptions` permits per-run overrides.
This lets the same domain graph use another capable provider, while provider-specific hosted
tools, supported schemas, reasoning options and service-managed history remain capability
constraints that must be verified. It does not make serialized sessions portable across vendors.
[Agent options](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs),
[run options](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentRunOptions.cs),
[pipeline](https://learn.microsoft.com/en-us/agent-framework/agents/agent-pipeline).

For Foundry's existing OpenAI-compatible resource endpoint, use the official OpenAI SDK adapter
and native MAF agent rather than requiring a Foundry project or hosted agent deployment.
MAF's `AsIChatClientWithStoredOutputDisabled(deployment)` sets `store: false` and includes encrypted
reasoning content for stateless multi-turn continuation. This helper is experimental (`MAAI001`)
inside the stable `.OpenAI` package. Keep any diagnostic suppression at the call boundary.
A resource deployment alias is the actual provider model identifier; the product's model
catalogue identifier remains separate. [Adapter implementation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.OpenAI/Extensions/OpenAIResponseClientExtensions.cs).

API shape, with `responsesClient` and `deployment` supplied by infrastructure:

```csharp
IChatClient chatClient = responsesClient
    .AsIChatClientWithStoredOutputDisabled(deployment);

AIAgent author = chatClient.AsAIAgent(new ChatClientAgentOptions
{
    Id = "hiring-criterion-author-v1",
    Name = "CriterionAuthor",
    ChatHistoryProvider = new InMemoryChatHistoryProvider(),
    ChatOptions = new()
    {
        Instructions = instructions,
        MaxOutputTokens = 4096,
        ResponseFormat = ChatResponseFormat.ForJsonSchema<CriterionDraft>(),
        AdditionalProperties = new() { ["strict"] = true },
        Reasoning = new() { Effort = ReasoningEffort.Low },
    },
});
```

For the inspected MEAI OpenAI adapter, supplying a JSON schema alone does not set the wire
`strict` flag. Set native `ChatOptions.AdditionalProperties["strict"]=true` at the OpenAI
provider boundary. The adapter reads that boolean when constructing `ResponseTextFormat`;
its raw-options factory runs first and takes precedence over missing-value mapping. Keep a
transport assertion for `text.format.strict`, not merely for the presence of a schema. This
uses the native abstraction's provider options; no request-body serializer is required.
[Installed adapter source, 10.10.1](https://github.com/dotnet/extensions/blob/59e1741f6fb45cf7ae08e2df088aef71537a7bc4/src/Libraries/Microsoft.Extensions.AI.OpenAI/OpenAIResponsesChatClient.cs),
[strict option key](https://github.com/dotnet/extensions/blob/59e1741f6fb45cf7ae08e2df088aef71537a7bc4/src/Libraries/Microsoft.Extensions.AI.OpenAI/OpenAIClientExtensions.cs).

The framework accepts `RunAsync<T>` and generated/schema-specified response formats. Domain
validation still rejects invalid levels, missing fields or changes outside the requested scope;
a valid JSON schema is insufficient business validation. Native `AIFunctionFactory.Create`
creates local tools, `ApprovalRequiredAIFunction` requests tool approval, and provider-supported
hosted/MCP tools have their own adapters. The framework owns function invocation and response
binding. Keep default approval-response binding enabled and persist its owning session;
replaying arbitrary request-shaped content does not create a legitimate approval binding.
[Structured output sample](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/samples/02-agents/AgentProviders/foundry/Agent_Step05_StructuredOutput/Program.cs),
[approval options and security semantics](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgentOptions.cs).

## Three distinct kinds of state

| Facility | Owns | Persistence boundary |
| --- | --- | --- |
| `AgentSession` | An agent's conversation state and provider/session metadata | `agent.SerializeSessionAsync` / `DeserializeSessionAsync`, optionally `AgentSessionStore` |
| `ChatHistoryProvider` and `AIContextProvider` | Conversation retrieval and additional permitted context | Provider-specific storage or session `StateBag` |
| Workflow checkpoint | Graph execution state: messages, edges, executor state and external requests | `CheckpointManager` plus its checkpoint store |

These are related, not interchangeable. Saving a transcript alone loses pending approvals and
execution position; saving only a checkpoint ID without its backing store loses the checkpoint.
The built-in agent workflow executor serializes its session into workflow checkpoint state,
so application code need not invent a parallel session serializer for that path.
[Session lifecycle](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/conversations/session),
[agent host implementation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/AIAgentHostExecutor.cs).

`InMemoryChatHistoryProvider` stores its messages inside the session `StateBag`. Despite its
name, serializing that session preserves the history for restoration. A shared provider must
keep per-conversation state in the session, not mutable instance fields. There is one history
provider and an ordered collection of context providers; the latter can add messages,
instructions and tools. Source permissions and source-revision selection remain Umbrine's
responsibility before a provider loads business context. Built-in history reduction hooks can
bound context without manufacturing a second conversation format.
[History provider](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/InMemoryChatHistoryProvider.cs),
[context provider](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/AIContextProvider.cs).

The default history persistence boundary is successful outer invocation. Setting
`RequirePerServiceCallChatHistoryPersistence=true` persists intermediate model/tool-loop history
through the configured provider; it can leave unfinished tool calls in history after interruption.
It does not itself save a durable workflow checkpoint halfway through an executor or guarantee
exactly-once tools. Use it deliberately, not as a synonym for durable execution.
[In-loop persistence sample](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/samples/02-agents/Agents/Agent_Step19_InFunctionLoopCheckpointing/Program.cs).

`AgentSessionStore` is a native, individually experimental hosting abstraction with save, get,
get-or-create and delete operations. Successful reads must return independent session instances.
`IsolationKeyScopedAgentSessionStore` adds a trusted hosting isolation partition. Neither raw
continuation IDs nor provider conversation IDs confer tenant/user authorization; product storage
must map an opaque public identity to the owning organization, author and aggregate.
[Session store contract](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/AgentSessionStore.cs),
[isolation decorator](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Hosting/IsolationKeyScopedAgentSessionStore.cs).

## User-visible history and optional external context storage

Follow-up checked 29 October against the same pinned source and Umbrine's current Hiring
implementation. Three persistence responsibilities need separate contracts; they can share
PostgreSQL and a transaction without becoming the same record:

| Responsibility | Contents | Lifecycle |
| --- | --- | --- |
| Native workflow checkpoint | Graph position, pending requests, executor state and serialized agent sessions | Restore the authorized execution head |
| Model working history | Messages selected for the next agent invocation, including tool protocol content | May be reduced or summarized |
| User-visible conversation | Submitted instructions, visible responses and references to exact proposed artifacts | Independent of model-context reduction; retention policy remains to be defined |

The current in-memory provider already survives workflow restoration through session state.
Its native `IChatReducer` hooks can replace the working message list before retrieval or after
storage; that list is consequently unsuitable as the only source for a permanent visible
transcript. A separate EF history provider is not required merely to make the current graph
durable. [Provider implementation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/InMemoryChatHistoryProvider.cs),
[reducer options](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/InMemoryChatHistoryProviderOptions.cs),
[native session checkpointing](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/AIAgentHostExecutor.cs).

An EF-backed `ChatHistoryProvider` becomes useful when context needs independent loading,
archival or bounded retrieval without copying the full history into each checkpoint. Prefer
overriding native `ProvideChatHistoryAsync` and `StoreChatHistoryAsync`: the base implementation
merges and stamps loaded history, excludes it from new request writes and skips storage after
a failed invocation. Keep per-session references in native `ProviderSessionState<T>`, not shared
provider fields. Microsoft's Cosmos provider demonstrates external storage, but does not
establish PostgreSQL transaction or historical-branch guarantees for our application.
[Native provider contract](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Abstractions/ChatHistoryProvider.cs),
[external-storage example](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.CosmosNoSql/CosmosChatHistoryProvider.cs).

For a relational provider, partition by trusted ownership and agent session, with explicit
visibility between agents; a workflow-wide conversation ID must not implicitly share all context.
Define ordered message identity, retry deduplication and a checkpointed history version/branch
reference. Restoring an earlier checkpoint must not load
messages from a later or abandoned attempt. Commit external history and the selected checkpoint
consistently, or publish an explicit committed-history pointer. Native history callbacks alone
do not provide that application transaction. Preserve tool-call/result relationships during
reduction and loading. The [shared EF implementation](../implementation/03-agent-persistence-implementation.md) now implements immutable snapshot references and transaction composition; retry deduplication of physical model calls remains outside its guarantees.

The initial Hiring implementation used `MessagesJson` for instructions and proposal-ready
markers, exposing only the current proposal. The 29 October
[persistence increment](../implementation/03-agent-persistence-implementation.md) replaces that with stable visible
entries, exact earlier proposals and activity outcomes, independently of native context snapshots.
Private author/tenant access remains separate from business audit. Raw model/tool context is not
the UI transcript. Older-conversation browsing, retention and pruning remain open under
[AI behavior](../../platform/02-ai-assistance.md#open-questions). The
[Gloaming handoff](../../handoffs/2026-10-29-gloaming-agent-persistence.md#delivery-scope)
separates generic storage candidates from product-owned permission and adoption rules.

## Workflow graphs and native human input

Use `WorkflowBuilder`, native edges/fan-out/fan-in/conditions and typed
`RequestPort<TRequest,TResponse>`. A port turns a graph message into `RequestInfoEvent` and
routes its correlated answer back into the graph. It supports an editor's accept/refine choice,
external system response or business approval without a homegrown wait-node scheduler.
Tool approval is a separate native interaction carried by the same request mechanism when an
agent participates in the graph. [HITL reference](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop),
[typed port](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/RequestPort.cs).

```csharp
var review = RequestPort.Create<CriterionDraft, CriterionReview>("criterion-review-v1");

// Domain executors validate proposals and translate accepted/refine responses.
// The graph's edges, not an application while/switch scheduler, choose the next node.
var authorBinding = new AIAgentBinding(author, new AIAgentHostOptions
{
    ForwardIncomingMessages = false,
    EmitAgentUpdateEvents = false,
});

Workflow workflow = new WorkflowBuilder(prepareInput)
    .AddEdge(prepareInput, authorBinding)
    .AddEdge(authorBinding, validateProposal)
    .AddEdge(validateProposal, review)
    .AddEdge(review, applyDecision)
    .AddEdge(applyDecision, authorBinding)
    .WithOutputFrom(applyDecision)
    .Build();
```

This is an API-shape example: domain executors and message types must implement their declared
protocols. A built-in agent executor buffers chat messages until a `TurnToken` arrives. Input
preparation/refinement sends the user message followed by that token. A downstream
`ChatProtocolExecutor` processes the completed agent turn in `TakeTurnAsync`; a plain handler
that treats each incoming message batch as a finished answer can validate partial or echoed
content. Disable automatic turn-token forwarding on a validator whose output is a domain
proposal rather than chat. The native binding creates per-run agent host executors and already
checkpoints history, session, buffered messages and tool requests.

`ChatProtocolExecutor.ConfigureProtocol` explicitly registers chat messages and turn tokens;
it does **not** automatically inspect derived-class `[SendsMessage]` attributes, unlike generic
`Executor<T>`. A validator sending `CriterionReviewRequest` must explicitly extend its protocol:

```csharp
protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
    base.ConfigureProtocol(protocolBuilder).SendsMessage<CriterionReviewRequest>();
```

Without that declaration, domain output can fail before reaching the review port. Keep this
protocol check in the real graph execution tests rather than relying only on graph construction.
[Binding](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/AIAgentBinding.cs),
[chat protocol](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/ChatProtocolExecutor.cs),
[agent host](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/AIAgentHostExecutor.cs).

A custom domain executor calling `AIAgent` directly is supported, but must explicitly serialize
its native session and restore it through checkpoint hooks. Prefer the built-in binding when
its chat protocol fits, especially when tools/approvals are expected. Ordinary instance fields
are not automatically checkpointed. Use workflow state or `OnCheckpointingAsync` /
`OnCheckpointRestoredAsync` for every required custom executor field.
[State hooks sample](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/samples/03-workflows/Checkpoint/CheckpointWithHumanInTheLoop/WorkflowFactory.cs).

## Correct pause, restart and resume

Core .NET checkpoints record completed supersteps, including pending messages, edge state,
executor state and pending external requests. A `RequestInfoEvent` can arrive before the
superstep's checkpoint is committed. Do not stop consuming at the first request event and assume
it is durable. `WatchStreamAsync(blockOnPendingRequest:false)` drains the current work and ends
at the pending-request halt; the default overload keeps waiting for external input. This lets a
host return a waiting result without holding its request thread/stream indefinitely.
[Streaming run contract](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/StreamingRun.cs),
[checkpoint execution](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/InProc/InProcessRunner.cs).

The required lifecycle is:

1. Build a versioned graph with stable executor and port IDs. Set stable logical `Id` **and**
   `Name` on each local agent; both participate in its descriptive executor identity.
2. Start with `RunStreamingAsync(graph,input,manager,sessionId)` and a durable manager.
3. Drain events with `blockOnPendingRequest:false`, handling errors and collecting requests.
   Capture the committed `CheckpointInfo` from `SuperStepCompletedEvent` or a newly completed
   run's checkpoint list. Save the selected checkpoint reference and waiting presentation under
   the authorized business conversation, then dispose the run.
4. After restart, reload the selected reference and the same checkpoint store, and reconstruct
   the compatible graph/configuration. Call **`ResumeStreamingAsync`**, not a fresh `RunAsync`
   with the original input. Pending requests are re-emitted after the stream subscribes.
5. Match the user's answer to the re-emitted request's identity and type, recheck authorization
   and current business state, then call `SendResponseAsync(request.CreateResponse(answer))`.
   Drain to the next durable wait or output. Framework routing handles the edge traversal.

[Rehydration sample](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/samples/03-workflows/Checkpoint/CheckpointAndRehydrate/Program.cs),
[request response creation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/ExternalRequest.cs),
[restore and request re-emission](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/InProc/InProcessRunner.cs),
[agent identity tests](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/tests/Microsoft.Agents.AI.Workflows.UnitTests/WorkflowAgentCheckpointIdentityTests.cs).

Minimal storage/run API shape:

```csharp
using var store = new FileSystemJsonCheckpointStore(new DirectoryInfo(checkpointDirectory));
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    AllowOutOfOrderMetadataProperties = true,
};
var manager = CheckpointManager.CreateJson(store, json);

await using var resumed = await InProcessExecution.ResumeStreamingAsync(
    rebuildCompatibleWorkflow(), selectedCheckpoint, manager, cancellationToken);

await foreach (var evt in resumed.WatchStreamAsync(
    blockOnPendingRequest: false, cancellationToken))
{
    if (evt is RequestInfoEvent pending && pending.Request.RequestId == expectedRequestId)
    {
        await resumed.SendResponseAsync(pending.Request.CreateResponse(authorizedAnswer));
    }
    // Capture checkpoint/output/error events as well; do not return on the request alone.
}
```

The example uses reflection-based type metadata for brevity; source-generated metadata is an
alternative. Supply serializer metadata for custom message/state types. PostgreSQL `jsonb` can
reorder metadata properties: `AllowOutOfOrderMetadataProperties=true` is propagated by MAF's
JSON marshaller for its own serialization. The 29 October database-backed criterion test found
that a nested history-provider reader still rejected reordered `$type` metadata. Umbrine therefore
uses order-preserving PostgreSQL `json` for native checkpoint payloads; the outer option alone
is insufficient evidence of end-to-end jsonb compatibility. Persist only trusted framework checkpoints;
application validation/access control must precede restoration.
[JSON marshaller](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/JsonMarshaller.cs).

## Storage, branches and durable hosting boundaries

`CheckpointManager.Default` and `CreateInMemory()` lose state on process exit. Native
`FileSystemJsonCheckpointStore` survives a process restart but locks its directory to one
process and is not thread-safe. It is suitable for a bounded local proof with exclusive access,
not shared production replicas. A PostgreSQL integration should implement
`ICheckpointStore<JsonElement>` and let MAF own serialization/checkpoint semantics. Its index
must return oldest-first commit order; `GetLatestCheckpointAsync` relies on that ordering.
This narrow persistence adapter is application integration, not a replacement workflow engine.
[Manager](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/CheckpointManager.cs),
[file store](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/FileSystemJsonCheckpointStore.cs),
[storage contract](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/ICheckpointStore.cs).

Restoring an older checkpoint creates further checkpoints whose parent is that selected point;
prior history is retained. The latest committed checkpoint across a session is not necessarily
the head of the branch a user selected. Keep a business-owned selected head/version and control
concurrent updates. Immediately after restoring an old checkpoint, `run.LastCheckpoint` may
still reflect the session's last indexed checkpoint until new work commits: use the selected
reference rather than deriving branch identity from that convenience property. Framework graph
compatibility does not substitute for Umbrine's own prompt/schema/domain definition versioning.
[Parent-link tests](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/tests/Microsoft.Agents.AI.Workflows.UnitTests/CheckpointParentTests.cs),
[restore implementation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/InProc/InProcessRunner.cs),
[LastCheckpoint implementation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/CheckpointableRunBase.cs).

Checkpointing does not create an atomic transaction with external tools, model spend or domain
writes. A crash after an external effect but before checkpoint commit can repeat that executor.
Keep publication out of draft generation; use idempotency keys, concurrency checks and the
owning module's transactional/outbox facilities for effects. Consuming stream cancellation
alone does not cancel the workflow; `StreamingRun` distinguishes stream cancellation,
`CancelRunAsync` and disposal. Inspect `WorkflowErrorEvent` / `ExecutorFailedEvent`; do not
interpret a normally ended event stream as unconditional business success.
[Run cancellation API](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/StreamingRun.cs),
[checkpoint/HITL sample error handling](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/samples/03-workflows/Checkpoint/CheckpointWithHumanInTheLoop/Program.cs).

For automatically scheduled distributed execution, native `Microsoft.Agents.AI.DurableTask`
adds Durable Task Scheduler hosting. Its `ConfigureDurableWorkflows`, `IWorkflowClient` and
`IStreamingWorkflowRun` execute native MAF graphs; `DurableWorkflowWaitingForInputEvent` plus
`SendResponseAsync(event,response)` supports sequential/parallel request ports across restarts.
This is a different execution host, not a renamed `CheckpointManager`. It adds infrastructure
and package compatibility work. Investigate it before implementing application-owned durable
retries, timers, external-event dispatch or a distributed graph scheduler. Azure Functions is
an optional hosting variant; container/console hosting is also provided.
[Durable integration](https://github.com/microsoft/agent-framework-durable-extension/blob/de35f65e5245086701a5dc3b8ba328a5b4a1849f/dotnet/src/Microsoft.Agents.AI.DurableTask/README.md),
[parallel HITL sample](https://github.com/microsoft/agent-framework-durable-extension/blob/de35f65e5245086701a5dc3b8ba328a5b4a1849f/dotnet/samples/DurableWorkflows/ConsoleApps/08_WorkflowHITL/Program.cs).

## Evaluation provenance and required design

Current MAF **does** have native .NET evaluation APIs inside `Microsoft.Agents.AI`:
`EvalItem`, `IAgentEvaluator`, `LocalEvaluator`, `EvalCheck`, `EvalChecks`,
`AgentEvaluationResults` and `EvaluateAsync` extensions. `.Workflows` adds workflow evaluation;
`.Foundry` adds service evaluation integration. Do not assume that only Python has MAF evals,
or invent another universal result/check format.
[MAF evaluation source](https://github.com/microsoft/agent-framework/tree/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/Evaluation),
[workflow evaluation](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Evaluation/WorkflowEvaluationExtensions.cs).

The workflow extension evaluates a native `Run`, not a `StreamingRun`. Use
`InProcessExecution.RunAsync` and `Run.ResumeAsync` with native request responses when evaluating
a completed HITL run. Enable `EmitAgentResponseEvents` on agent bindings to retain the overall
AI response. For a graph mixing agents and domain executors, use `includePerAgent: false` when
scoring that response: the current per-agent extractor also includes noninternal executor
completions with typed or empty domain payloads. Test business outcomes separately.
[Run evaluation and extraction](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Evaluation/WorkflowEvaluationExtensions.cs).

`Microsoft.Extensions.AI.Evaluation` is a distinct Microsoft library, not a MAF-branded package.
MAF already integrates its `EvaluationResult`/metrics and exposes an `EvaluateAsync` overload
for `IEvaluator` plus a judge `ChatConfiguration`. The internal `MeaiEvaluatorAdapter` is an
implementation detail; call the public extensions. Microsoft's `.Quality` provides model-based
quality evaluators, and `.Reporting` plus the report tool owns persisted scenario/report shapes.
Use native MAF execution/evaluation and those standard reports together. Domain-specific
structural/preservation checks and a calibrated criterion-authoring judge rubric still belong
to Umbrine. Neither a structural pass nor an uncalibrated model score proves useful output.
[Public evaluation overloads](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/Evaluation/AgentEvaluationExtensions.cs),
[native deterministic metrics](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/Evaluation/LocalEvaluator.cs),
[Microsoft evaluation documentation](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/),
[Evaluation 10.11.0](https://www.nuget.org/packages/Microsoft.Extensions.AI.Evaluation/10.11.0),
[Reporting 10.11.0](https://www.nuget.org/packages/Microsoft.Extensions.AI.Evaluation.Reporting/10.11.0).

For standard disk reports, compose `IEvaluator` instances in
`DiskBasedReportingConfiguration.Create`, create an `await using ScenarioRun`, and evaluate the
production response exactly once per scenario. Disposing the scenario persists its result;
merely calling `EvaluateAsync` and exiting without disposal loses that reporting boundary.
`LocalEvaluator` implements `IAgentEvaluator`, not `IEvaluator`: either use a thin bridge or
implement domain deterministic checks against `IEvaluator` directly when composing with
Microsoft's judges/reporting. `HtmlReportWriter` and `JsonReportWriter` generate the standard
HTML/JSON reports from stored `ScenarioRunResult` entries without installing a CLI or maintaining
an application report DTO. The optional pinned console tool uses the same ecosystem.
[Reporting guide](https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries),
[reporting package and source provenance](https://www.nuget.org/packages/Microsoft.Extensions.AI.Evaluation.Reporting/10.11.0).

Start the quality suite with native `RelevanceEvaluator` and `CoherenceEvaluator`, alongside
domain deterministic structural/preservation checks. The built-in relevance judge applies its
own sampling and output defaults; the judge client composition must normalize unsupported
sampling fields for its selected model and provide enough output tokens without changing the evaluator's task. Judge
configuration is a separate `ChatConfiguration(IChatClient)`, not an options bag on that class.
Keep benchmark response caching disabled so measurements represent actual calls; native cache
entries are not evidence of a new generation, and only the configured judge client is wrapped.
[Quality package](https://www.nuget.org/packages/Microsoft.Extensions.AI.Evaluation.Quality/10.11.0),
[evaluation package and source provenance](https://www.nuget.org/packages/Microsoft.Extensions.AI.Evaluation/10.11.0).

Fail evaluation on missing expected metrics, error diagnostics, invalid/missing interpretations
and failed interpretations. `CompositeEvaluator` can capture evaluator failures as error
diagnostics instead of throwing, and MAF's convenience pass calculation does not replace those
checks. Cached or synthetic outputs, unsuccessful judges and missing measurements must remain
visible in reports. These stricter acceptance checks are Umbrine policy over native metrics,
not another metric/result framework.
[evaluation library source](https://github.com/dotnet/extensions/tree/25f07afa51034e37b334210642d7dc5f191c142d),
[MAF aggregate results](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI/Evaluation/AgentEvaluationResults.cs).

Foundry service-side evaluation is separate from these local Microsoft judges calling a model
through `IChatClient`. Its `FoundryEvals` API consumes a Foundry project client/project endpoint
and service authorization; an existing resource API key and OpenAI-compatible model endpoint do
not imply access to that service. Local judge/reporting composition therefore fits the existing
Umbrine credentials without inventing another remote-evaluation service.
[Foundry eval integration](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Foundry/Evaluation/FoundryEvals.cs).

Required Umbrine verification separates three kinds of evidence:

- Deterministic tests exercise real MAF graph execution with a scripted `IChatClient`, actual
  JSON checkpoint storage, fresh graph/manager reconstruction, pending-request re-emission,
  acceptance without another model call, refinement with restored history, independent ports,
  and failure handling relevant to the application. Keep one integration test for the actual
  Umbrine graph rather than duplicating upstream framework tests.
- Live task evaluation uses the production agent and native evaluation data/results,
  measures domain structure/preservation plus model-judge grounding, useful level distinctions,
  requested scope and resistance to instructions embedded in source notes.
- Reporting retains model/deployment/settings, source/prompt/schema/dataset versions, expected
  outcomes, metrics/interpretations, token usage and failure evidence. Count generation **and**
  judge calls in an explicit finite allowance. Fixtures remain visibly offline; judge errors
  cannot turn into passes. Human calibration examples establish the release interpretation.

These are implementation requirements inferred from the reviewed APIs and Umbrine's existing
human-authority/privacy/budget contracts. They are not a claim that the framework automatically
provides a tenant policy, judge calibration dataset, business audit or application publication.

The initial live matrix exercised the agent and domain validator. The initial foundation also
proved three-process recovery, native workflow evaluation and native tool-session restoration.
After the design review, the maintained suite retains one actual criterion-graph recovery test
and application contract/eval checks; framework-only proofs and the recovery executable were
removed. Those earlier live outputs predate the fixed five-level rubric and revised prompt. See the [implementation evidence](../implementation/03-inference-evals-implementation.md#evidence-and-limits)
for the exact coverage and remaining production hosting work.


## Bounded specialist handoff, 1 November 2026

The pinned `AIAgentBuilder.Use(runFunc, runStreamingFunc)` middleware receives the inner native
agent and its `AgentSession`/run options. It can prepare a typed completed response without
replacing native execution, tool invocation, session serialization or graph routing. Public
`AgentResponse.Messages` is writable; copying the message list and final `ChatMessage` before
replacement leaves native working history unchanged and retains response metadata/usage.
`AsChatResponse()` returns an existing raw `ChatResponse` when available rather than rebuilding
it from the outer message list. Preparing an agent response therefore updates both owned envelopes
with the copied message list and aggregated usage, preserving the transport's model/deployment
metadata. A regression checks the exact draft through both native typed output and report conversion.
`ToAgentResponseUpdates()` exposes the prepared result through native streaming updates.
These signatures were verified with `dotnet-inspect` against `Microsoft.Agents.AI` and
`.Abstractions` 1.26.0.

A native agent-as-tool invocation does not automatically install its child session in a parent
graph checkpoint. The bounded Criterion task deliberately creates an independent native session
per invocation and returns only a task reference to its parent model. Response middleware attaches
the complete validated result to the typed review proposal before checkpointing; the next parent
input carries that proposal. This is sufficient for a single-response task with no child pause,
while a conversational child or nested HITL needs explicit native session/checkpoint composition.
A failed transaction can repeat provider work; this mechanism does not promise exactly-once calls.


## Reusable graph composition and nested checkpoint retention, 1 November 2026

The pinned package supports `Workflow.BindAsExecutor` with typed input/output and native child
request/checkpoint handling. However, `WorkflowHostExecutor` creates an internal
`InMemoryCheckpointManager`, retains child checkpoints, and queues that manager into its own
checkpoint state. Nested iterative authoring therefore also retains nested checkpoint history.
The first Umbrine composition used three nesting levels; its disposable database reached 991 MB
and the seventh-turn assertion took over three minutes. This measured total database size,
not exclusively checkpoint-table bytes. A separate one-level probe then bound a single flat
Criterion batch as the child. Both 26-turn executions completed in about 23 seconds total;
the Opening type checkpoint reached 1,733,938 JSON characters for the fixed small fixture and
failed its 524,288-character regression ceiling. One-level native composition works; the retained history
still grows independently of chat reduction. This is evidence about this pinned host and workload,
not a claim that native sub-workflows are generally unsuitable. No developer database was reset.

Umbrine now shares executor composition through `CriterionDraftingSteps` and
`CriterionDraftBatchSteps`, adding them to each owning native `WorkflowBuilder`. MAF still owns
all routing, agent session serialization, requests and checkpoints. There is one graph execution
and checkpoint manager; no custom nested execution or scheduling loop is supplied. The
[composition guide](../../hiring/03-authoring-composition.md) owns the delivered consumer design.

Sources at the pinned commit: [native sub-workflow host](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/WorkflowHostExecutor.cs),
[in-memory checkpoint manager](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Checkpointing/InMemoryCheckpointManager.cs),
[native session reset/checkpoint handling](https://github.com/microsoft/agent-framework/blob/9c8a3514a15a702f81bfda456d80c7ccaa4d2712/dotnet/src/Microsoft.Agents.AI.Workflows/Specialized/AIAgentHostExecutor.cs).
