# Native agent persistence and visible history

Gloaming supplies the EF-backed checkpoint, working-history and visible-transcript stores and
native workflow start/resume helpers. Umbrine owns authorization, selected heads, business writes
and transaction composition. The [foundation guide](03-foundation-implementation.md#package-distribution-and-ci)
owns the current immutable package pins; the [API reference](03-agent-framework-api.md) owns native mechanics.

## Three independent responsibilities

| Component | Stored data | Native boundary |
| --- | --- | --- |
| `Gloaming.Agents.Workflows.EntityFrameworkCore.EfCheckpointStore<HiringDbContext>` | Append-only opaque checkpoint payload, native session/checkpoint IDs, parent and sequence | `ICheckpointStore<JsonElement>` and native `CheckpointManager` |
| `Gloaming.Agents.EntityFrameworkCore.EfChatHistoryProvider<HiringDbContext>` | Immutable working-context snapshots, partition/conversation/agent/session identity and parent snapshot | Native `ChatHistoryProvider` hooks and `ProviderSessionState<T>` |
| `Gloaming.Conversations.EntityFrameworkCore.EfConversationTranscript<HiringDbContext>` | Ordered visible entries with stable ID, application-defined type, schema version, timestamp and generic JSON payload | Application adapter, independent of model history |

The module [DbContext](../../../src/Modules/Hiring/Umbrine.Hiring/Persistence/HiringDbContext.cs)
composes all three independent mappings; the Growth [DbContext](../../../src/Modules/Growth/Umbrine.Growth/Persistence/GrowthDbContext.cs)
composes the same three for its assistants. The contexts do not install the save guards. The module's
service registrations do, for synchronous and asynchronous saves
([registering a context](03-gloaming-adoption.md#package-updates)). Gloaming's EF packages contain provider-neutral relational mappings; PostgreSQL is
our verified provider. Opaque native payloads remain text, preserving metadata/property order.
`Umbrine.Inference` owns Foundry integration, organization allowance policy and the shared
agent-authoring pieces: `AgentHistoryPolicy`, `ReviewedAgentWorkflow` and `TextFormattingAgent`.
It has no second implementation of agent persistence.

History is one immutable context snapshot per successful agent invocation, rather than a mutable
latest-message bag. Native session state contains the selected snapshot ID and agent-session key.
Restoring an older checkpoint loads that exact snapshot. Another invocation produces a new child,
so later or abandoned branch messages cannot silently enter an earlier context. Native message
serialization preserves typed tool calls/results; the base provider filters previously loaded
history out of new request messages. An optional native `IChatReducer` runs after adding the turn,
without changing visible transcript entries. The Hiring and Growth assistants supply the shared native sliding-window reducer: retain up to
24 complete turns / 128K estimated tokens while preserving the newest two turns. Snapshot copies trade storage for simple consistent restoration; incremental message
storage and pruning remain future design.

### Retention and erasure

v1 accepts indefinite retention of private AI conversations, working history and native
checkpoints. Sliding-window reduction only limits what the model receives; it deletes no stored
snapshot or transcript entry. The customer runtime updates conversation rows (status and version)
but has no DELETE on them. It has no UPDATE/DELETE on checkpoints, history or transcript entries,
and no author, organization or Operator purge exists. An operator purge is future work, to be designed
together with Hiring candidate erasure, because both must decide what happens to conversations
that quote candidate material. Do not add per-feature deletion or retention jobs before that
design.

## Consumer ownership and transactions

The module configures mappings in its schema and supplies trusted opaque partition/conversation
keys. Hiring composes its tenant query filters and the shared partition/immutability save guard;
its migration and provisioning entrypoint own the tables and runtime grants. Customer runtime
can SELECT/INSERT checkpoint, history and transcript rows, but cannot UPDATE/DELETE them.
Application operations still authorize organization, author and criterion access. A storage key
or a native checkpoint ID does not grant access.

Each store writes through a context of its own, which it gets from the registered context factory, and
saves only its own rows. It never saves changes that the caller's DbContext tracks, so Umbrine saves
those itself. Umbrine also opens the transaction on its DbContext before the stores write; their rows
then commit or roll back with it. The transcript requires that transaction. The history and
checkpoint stores do not ask for one themselves, but
[every save in Growth and Hiring needs it](../03-coding-conventions.md#tenant-isolation-rules). The consumer must serialize writes to a conversation;
Hiring retains its NOWAIT row lock and optimistic versions. Initial generation commits an
authorized preparing conversation and its initial instruction in a short transaction before
calling the provider. This releases the parent record's foreign-key lock so ordinary business
edits can continue. The next transaction locks the private conversation and commits successful
history snapshots, checkpoints, the selected head and proposal entries together. Business adoption
uses its own authorized transaction and rejects changed source versions.
The native session advanced in memory must be abandoned after rollback; reconstruct it from the
last committed checkpoint before retrying. There is no exactly-once provider/tool guarantee.

Hiring's typed `AuthoringTranscript<TPayload>` owns visible-entry type/schema admission, JSON
serialization, role mapping and paged reads. Feature adapters retain their payload shapes, schema
versions (including candidate briefs' distinct version), source fields and execution provenance.
This composition uses the existing Gloaming writer, so an append still needs the caller's open
transaction. Gloaming's store saves only its own entry, so `AuthoringTranscript.AppendAsync` saves all
tracked changes of the caller's context first; do not append while tracked edits are unfinished. The composition does not change native
graph/checkpoint identities or serialization contracts.


## Native start and resume helpers

`Gloaming.Agents.Workflows.NativeWorkflowExecution`, used by the
[criterion runner](../../../src/Modules/Hiring/Umbrine.Hiring/Criteria/Authoring/CriterionWorkflowRunner.cs),
centralizes checkpoint-manager construction, native start/resume, stream draining and answering
a selected pending typed request. Start preserves its generic input type for native routing.
Resume matches the requested ID, payload and native port request/response types among native pending requests; it does not choose a business
head or synthesize a new human-input protocol. An observer receives native events; the consumer
maps failures and can record diagnostics. MAF owns routing, scheduling, serialization and request
correlation. This is an in-process helper, not background hosting or a workflow scheduler.

Hiring rebuilds its graph with the EF provider before restoration. Recovery is admitted by a stable
checkpoint contract, independently of implementation/prompt provenance; compatible code changes
keep existing runs resumable. The [compatibility policy](03-inference-evals-implementation.md#checkpoint-compatibility-and-execution-revisions)
owns when contracts change and how new transcript entries retain execution revisions.
The Criterion workflow uses the Gloaming history state key. Checkpoints with incompatible
identities/state need a fresh conversation; no state rewriting or legacy reader is supplied.
Module-owned migrations and provisioning keep append-only runtime grants; data stored by earlier
versions carries no compatibility promise before 1.0.

## Shared specialist graph steps

All three Hiring authoring flows now compose the same typed Criterion drafting steps.
Opening and Opening type planners produce coverage decisions; a native sequential graph runs
specialist tasks and assembles exact typed results before outer human review. There is no nested
agent tool, result cache or response-rewriting middleware. MAF owns one flat graph and its checkpoints; Gloaming's EF history provider stores planner and
specialist snapshots with distinct keys under the caller's transaction. Nested workflow hosts are
avoided because the pinned implementation retains child checkpoint histories inside parent state.

The [Hiring composition guide](../../hiring/03-authoring-composition.md) owns task/session isolation,
refinement, persistence mapping and evaluation details. Parent refinement supplies the latest
rubric explicitly to a fresh bounded specialist session. Standalone Criterion refinement retains
its native session. Uncommitted provider work may repeat after rollback; no exactly-once guarantee
is claimed. Opaque native payloads remain Gloaming-owned; known application values use direct typed
EF complex JSON mappings with private list fields and public read-only views.

## Visible conversation and progress

The generic envelope contains no Hiring rubric or permission model.
[Hiring's adapter](../../../src/Modules/Hiring/Umbrine.Hiring/Criteria/Authoring/CriterionTranscript.cs) validates
the type/version and projects its instruction, proposal and activity payloads into the API.
It generates stable entry IDs, explicitly writes schema version 1 and follows the store's
exclusive sequence cursor until all pages are read. This preserves conversations exceeding the
store's default 100-entry page. Each proposal stores its exact merged content, including fields preserved by scope; subsequent
refinement leaves earlier proposals inspectable. Applying/discarding adds an activity entry.
Only adopted business content enters the separate semantic audit; private chat stays private.

The shared assistant uses stable entry IDs, timestamped activities and Base UI collapsibles for
earlier proposals. Pending requests show an indeterminate preparing indicator. Completed turns
show input preparation, drafting requested and awaiting review. These are user-facing milestones,
not a live executor trace or percentage estimate. Executor IDs/event kinds are available at debug
log level without message bodies. Errors remain localized on the frontend.

Provider or allowance failures, and report completion detected before proposal persistence, roll
back provisional context and checkpoints. A separate authorized transaction records the failed
turn. The initial instruction is retained once; failed refinements append their instruction.
Failure retention rechecks current source authorization; a revoked share never authorizes another
private write. Failed initial conversations have no pending proposal. A failed initial Hiring
interview-report or interview-preparation conversation replaces the same owner's earlier failed
initial conversation for that interview session (or case activity): the failure transaction closes
the earlier one as `discarded` with one conditional status update, so after sequential denied attempts at
most one initial conversation per owner and session stays `failed` and its instruction is the latest
one. Two concurrent attempts each still see the other as `preparing`, so both can stay `failed` until
the next denial closes the older ones. A per-user limit of one can prevent the overlap within a
server process if it covers these Generate endpoints; it does not serialize requests across
processes. The conditional update leaves the row version and transcript alone, so concurrent
denials targeting the same earlier row do not fail each other with a concurrency conflict. Other
owners, other sessions, successful conversations and failed refinements (status `review`) are
untouched.

Growth planning and performance-review draft generation apply the same conditional status update.
A PostgreSQL transaction-scoped lock serializes failure retention for the same organization,
author and target, without locking the business source or holding the lock during inference.
The failure transaction rechecks live source authorization after acquiring that lock. If access was
revoked, it neither supersedes earlier attempts nor appends a failed turn; the preparation already
committed before inference is unchanged.
Planning targets include draft kind and roadmap, skill or job profile; review targets include
review, assistance kind and participant when applicable. If failures overlap, the last one to
be recorded supersedes the others. The latest-conversation read excludes superseded initial
failures (discarded without a proposal), prefers the last usable draft, and otherwise can return
the remaining failure. Explicitly discarded proposals are unaffected.

All Growth planning, performance-review and objective turns, generation and refinement alike, record a
failure in one order: begin the failure transaction, lock the conversation (after the target lock, where
there is one), recheck source access, write.

The customer runtime has no DELETE on conversation rows and the visible transcript is append-only,
so superseded conversations and their instructions remain stored but closed. This policy bounds
what stays `failed`, not storage: each new attempt still adds a conversation row and transcript
bytes. Physical removal needs a Gloaming transcript deletion operation and a reviewed delete grant
and is future work with the operator purge. Failed refinements keep the previous proposal/head
and require an explicit retry; the response cache refreshes to its new conversation version.
Cancellation or process loss can still leave spent provider tokens and a preparing conversation
without a retained failed turn.
Durable Task hosting,
background retry/reconciliation and older-conversation browsing remain outside this increment.
The active conversation is bounded to 100 stored user turns; the UI exposes its historical proposals.
