# Gloaming implementation request: native MAF persistence

Prepared 29 October 2026. **Delivery received and reviewed; libraries adopted in the working tree.**
Gloaming supplied implementations and retained packages at
`1.0.0-local.1793290091091.g33d5e5a9`, reviewed against approved source checkpoint
`fd32a65e11bc1f4190d6f54d2102a78916ac515d`. The
[delivery review](2026-10-29-gloaming-delivery-review.md) records independently reproduced checks,
one non-blocking traceability follow-up and the review's original adoption boundary. The
[implementation record](../architecture/implementation/03-agent-persistence-implementation.md#verification)
owns the passing adoption checks and completed isolated browser rerun. Local implementations have been
replaced; the request below retains the original acceptance criteria.

This replaces the active first-consumer handoff. Earlier tooling/template feedback is retained
as [historical evidence](archive/2026-10-29-gloaming-consumer-feedback.md), not a renewed worklist.

## Delivery scope

Supply the three independent persistence capabilities below, plus thin native lifecycle helpers.
Package boundaries and public names are Gloaming's design choice. Keep the integration optional:
applications that do not use AI must not acquire MAF, EF or model-provider dependencies through
Gloaming's core packages. Use native MAF interfaces and serialization rather than another agent
or workflow abstraction. Do not make delivery wait for a second Umbrine business workflow;
validate reuse through an independent package consumer.

| Capability | Required library behavior | Umbrine reference |
| --- | --- | --- |
| Checkpoint persistence/restoration | Implement native `ICheckpointStore<JsonElement>` with session/parent indexing, stable ordering, immutable payloads and caller transaction participation. Native MAF retains checkpoint serialization and restoration. | Former `Umbrine.Inference/Persistence/EfCheckpointStore.cs` |
| EF working-history persistence | Implement native `ChatHistoryProvider`, using provider session state to reference the exact committed history version. Preserve partition, conversation, agent and session isolation, native typed messages and native reducer integration. | Former `Umbrine.Inference/Persistence/EfChatHistoryProvider.cs` |
| Visible conversation persistence | Provide an ordered, append-only envelope with stable entry ID, occurrence time, application-defined type/schema version and generic payload. Expose serialization/projection extension points for consumer-owned adapters. Visible entries remain independent of model context and its reduction. | Former `ConversationTranscript.cs` and `ConversationEntry.cs` in `Umbrine.Inference/Persistence` |
| Native lifecycle helpers | Construct the native checkpoint manager, start a typed graph input, resume a selected checkpoint, expose native events and answer the selected typed pending request by ID. Retain native routing and request correlation. | Former `Umbrine.Inference/Workflows/NativeWorkflowExecution.cs` |

The reference was a tested consumer implementation, not a requirement to copy its API verbatim.
Those local implementations have since been replaced by the delivered libraries; the
[implementation guide](../architecture/implementation/03-agent-persistence-implementation.md) owns current composition.
The [implementation guide](../architecture/implementation/03-agent-persistence-implementation.md) records its guarantees and
limits; [pinned API research](../architecture/research/03-agent-framework-research.md) explains the native boundaries.
Reference changes are currently in Umbrine's approved working tree; its Git HEAD alone does not
identify them. Record the actual Umbrine source revision or supplied snapshot used during delivery.

## Persistence contracts

Use provider-neutral EF mechanisms where possible and verify PostgreSQL. Keep Npgsql-specific
configuration in an optional provider integration if it is needed; do not claim other databases
are supported without corresponding proof. The reference uses .NET 10, MAF **1.26.0** and EF Core
**10.0.13**. It has no requirement for a particular model vendor or Foundry credentials.

Consumers choose the schema and compose mappings/setup with their module-owned DbContext and
migrations. Provide the necessary mapping and immutability/ownership integration surface; do not
silently introduce an independent transaction or a mandatory global persistence context. Runtime
grants should permit ordinary appends/reads while denying alteration of retained records.

All three capabilities must compose in one caller-owned transaction with the selected workflow
head and business changes. Document flushing, locking/concurrency requirements and rollback
behavior. An advanced in-memory session is abandoned after rollback and rebuilt from committed
state. Storage keys are trusted opaque caller keys, not permission grants or Umbrine GUID rules.

Preserve opaque checkpoint JSON ordering. Our real PostgreSQL restoration test found that jsonb
reordering breaks nested native history metadata readers despite the outer out-of-order option.
Text or another order-preserving representation is appropriate; do not rewrite native payloads.

History restoration must load the version referenced by that checkpoint, not the latest rows for
the conversation. Restoring an earlier head cannot import later/abandoned messages. The reference
uses immutable full snapshots; an incremental design is acceptable if it preserves these semantics.
Keep native message ordering and tool-call/result content. Reduction must not change or remove
visible conversation entries. Define failed-invocation and repeated-write behavior without claiming
exactly-once provider calls or external tool effects.

The visible envelope's type/schema version belongs to the consumer. Support explicit versions
rather than fixing the public write API to version 1. Do not expose raw model/tool context as the
user transcript by default. Provide a generic storage/adapter boundary; Hiring proposal DTOs,
localized activity labels, React components and explicit human adoption remain in Umbrine.

Lifecycle helpers must preserve generic input types: passing an input as `object` prevented native
routing in our first integration attempt. Resume must correlate the requested ID/type among pending
requests, without assuming every workflow has one request or routing a response to another port.
Expose native errors, cancellation and events with documented behavior. Do not add a scheduler,
graph builder DSL, custom human-input protocol, automatic retries or business head selection.

## Required verification and examples

Use deterministic clients; paid inference or Azure deployment is unnecessary. Retain automated
proof for the implementation's own contracts, including:

1. A real PostgreSQL round trip: start, reconstruct graph/agent/store, restore/refine and then
   restore/accept. Pending request identity and history survive; acceptance makes no model call.
2. Earlier-head restoration and a new branch exclude later context. Foreign partitions and
   agent/session mismatches cannot load another history version.
3. Native typed tool-call/result messages preserve content/order. A native reducer can reduce
   working context without losing visible entries or historical proposal payloads.
4. A forced rollback commits neither new context, checkpoint, selected head nor visible entries.
   Prove the documented concurrency strategy and append-only database grants/save guards.
5. Typed input reaches the intended executor. Where multiple native input requests are pending,
   answering one preserves correlation and leaves unrelated requests unanswered. Failure and
   cancellation do not report a successful business outcome or invent an automatic retry.
6. A clean external consumer installs the produced packages without Gloaming source references,
   configures schema/DbContext/transactions and executes the selected recovery journey.

Starting evidence: [persistence checks](../../tests/Umbrine.IntegrationTests/AgentHistoryPersistenceTests.cs),
[criterion recovery/failure checks](../../tests/Umbrine.IntegrationTests/CriterionConversationTests.cs)
and [consumer composition](../../src/Modules/Hiring/Umbrine.Hiring/Criteria/Authoring/CriterionWorkflowRunner.cs).
The last recorded Umbrine verification passed 154 ordinary .NET tests, 15 isolated browser journeys
and 11 offline fixtures; these are consumer results, not execution of the future Gloaming package.
Manual/live-model review remains separate from the founder's code approval.

## Return handoff and adoption

Deliver library code, tests, public documentation and a runnable independent consumer, together
with an immutable package version and accessible feed or retained exact package archives.
Document source revision, package/source mapping, compatibility, configuration and the commands
actually executed. A library patch without a consumable package does not finish delivery.

At request preparation, Umbrine consumed Gloaming revision `7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d` through its
temporary package bridge (subsequently replaced by the retained archive verifier in `eng/`). The last sibling inspection was
`494bbcc0f93b02af5fce85dec92659bddd7b053f`, which contained no native MAF integration. Select and
report the new delivery revision. Publish immutable packages or retain their exact archives so a
clean CI runner can perform locked restore; public nuget.org publication is not required.

Explain how Umbrine replaces the local storage/helpers, composes module-owned mappings/setup and
keeps business authorization, private authorship, workflow definitions, selected heads, quota,
provider configuration and UI adapters. Identify any deliberate contract differences and remaining
limits. Pre-v1 data is disposable; legacy readers, backfills and compatibility bridges are not
required. Umbrine retains its local implementation until package adoption passes its recovery,
isolation and transaction checks. This request does not authorize changes to Umbrine's database.

Full durable hosting/background scheduling, transcript retention/pruning, older-conversation UI,
funding policy, billing and frontend package extraction are outside this delivery. Raise a concrete
dependency if one is required; do not replace the requested implementation with another broad
research backlog.
