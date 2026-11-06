# Native agent persistence and visible history

Implemented 29 October 2026 against the pinned MAF 1.26.0 APIs in the
[API research](../research/03-agent-framework-research.md). After the
[delivery review](../../handoffs/2026-10-29-gloaming-delivery-review.md), the approved working tree
adopted Gloaming `1.0.0-local.1793290091091.g33d5e5a9`; the 1 November JSON compatibility follow-up
updated selected roots together to `1.0.0-local.1793486474919.gc4525b63`. The 4 November
relational-value adoption updates them to `1.0.0-local.1793799717115.g3b793e78`.
Local checkpoint/history/transcript stores
and lifecycle helpers have been removed. [Package distribution](03-foundation-implementation.md#package-distribution-and-ci)
owns the retained archives and locked restores. This record describes the current consumer composition.

## Three independent responsibilities

| Component | Stored data | Native boundary |
| --- | --- | --- |
| `Gloaming.Agents.Workflows.EntityFrameworkCore.EfCheckpointStore<HiringDbContext>` | Append-only opaque checkpoint payload, native session/checkpoint IDs, parent and sequence | `ICheckpointStore<JsonElement>` and native `CheckpointManager` |
| `Gloaming.Agents.EntityFrameworkCore.EfChatHistoryProvider<HiringDbContext>` | Immutable working-context snapshots, partition/conversation/agent/session identity and parent snapshot | Native `ChatHistoryProvider` hooks and `ProviderSessionState<T>` |
| `Gloaming.Conversations.EntityFrameworkCore.EfConversationTranscript<HiringDbContext>` | Ordered visible entries with stable ID, application-defined type, schema version, timestamp and generic JSON payload | Application adapter, independent of model history |

The module [DbContext](../../../src/Modules/Hiring/Umbrine.Hiring/Persistence/HiringDbContext.cs)
composes all three independent mappings and their save guards in both synchronous and asynchronous
save paths. Gloaming's EF packages contain provider-neutral relational mappings; PostgreSQL is
our verified provider. Opaque native payloads remain text, preserving metadata/property order.
`Umbrine.Inference` retains Foundry integration and organization allowance policy, without a
second implementation of agent persistence.

History is one immutable context snapshot per successful agent invocation, rather than a mutable
latest-message bag. Native session state contains the selected snapshot ID and agent-session key.
Restoring an older checkpoint loads that exact snapshot. Another invocation produces a new child,
so later or abandoned branch messages cannot silently enter an earlier context. Native message
serialization preserves typed tool calls/results; the base provider filters previously loaded
history out of new request messages. An optional native `IChatReducer` runs after adding the turn,
without changing visible transcript entries. All three Hiring authoring flows supply the shared native sliding-window reducer: retain up to
24 complete turns / 128K estimated tokens while preserving the newest two turns. Snapshot copies trade storage for simple consistent restoration; incremental message
storage, retention and pruning remain future design.

## Consumer ownership and transactions

The module configures mappings in its schema and supplies trusted opaque partition/conversation
keys. Hiring composes its tenant query filters and the shared partition/immutability save guard;
its migration and provisioning entrypoint own the tables and runtime grants. Customer runtime
can SELECT/INSERT checkpoint, history and transcript rows, but cannot UPDATE/DELETE them.
Application operations still authorize organization, author and criterion access. A storage key
or a native checkpoint ID does not grant access.

All three writers require the caller's existing EF transaction. They flush through its DbContext
without independently committing it. The consumer must serialize writes to a conversation;
Hiring retains its NOWAIT row lock and optimistic versions. Successful history snapshots,
checkpoints, the selected head, visible entries and business adoption commit under that boundary.
The native session advanced in memory must be abandoned after rollback; reconstruct it from the
last committed checkpoint before retrying. There is no exactly-once provider/tool guarantee.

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
keep existing runs resumable. The [compatibility policy and retained-checkpoint tests](03-inference-evals-implementation.md#checkpoint-compatibility-and-execution-revisions)
own when contracts change and how new transcript entries retain execution revisions.
The current Criterion workflow uses the Gloaming history state key. Earlier pre-adoption
checkpoints with incompatible identities/state still require a fresh conversation; no state
rewriting or legacy reader is supplied. The module-owned
`GloamingAgentPersistence` migration renames `At` to `OccurredAt` and widens `SessionKey`; it
neither drops retained tables nor rewrites history. Developer data has not been reset or migrated
by this adoption work.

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

Provider/allowance failures roll back provisional context and checkpoints, then record the visible
failed instruction in a separate authorized transaction. Failed initial conversations have no
pending proposal. Failed refinements keep the previous proposal/head and require an explicit
retry; the response cache refreshes to its new conversation version. Cancellation or process loss
can still leave spent provider tokens without a retained failed turn. Durable Task hosting,
background retry/reconciliation and older-conversation browsing remain outside this increment.
The active conversation is bounded to 100 stored user turns; the UI exposes its historical proposals.

## Verification

Integration checks cover historical-session restoration without later-message leakage, a new
branch, cross-tenant refusal, native typed tool-message round trips, reduction without transcript
loss, joint transaction rollback, immutable SQL grants, real criterion restore/refine/adopt and
retained initial/refinement failures without advancing context. Acceptance makes no provider call.
The browser journey checks pending feedback and earlier proposal inspection after a reload.
Adoption verification on 29 October passed all 159 ordinary tests (109 integration, 30
inference/evaluation, 17 host-policy and three architecture), including explicit checks for
paged transcript completeness, both Gloaming save guards, raw negative-judge preservation and
failure/cancellation ledgers. The 11 offline criterion fixtures and the isolated Aspire offline
profile passed with zero provider calls. A full locked restore from an initially empty NuGet
cache passed against the retained feed. Earlier consumer results remain in the
[criterion implementation](../../hiring/03-criterion-authoring-implementation.md#verification).

The complete isolated Playwright suite (15 journeys) passed after the founder authorized Podman recovery.
The earlier run had lost access to PostgreSQL/Keycloak when the shared rootless pause process
and API service failed; it was cancelled rather than counted as a pass. Podman's migration
command itself crashed, so recovery backed up metadata, refreshed the stale runtime marker and
archived stale DNS runtime records before restoring the API and local resources. No storage reset
or pruning was used. All 49 named volumes were retained, and the local backend, PostgreSQL,
Keycloak, Azurite, Mailpit and pgAdmin returned healthy. Aspire recreated pgAdmin's anonymous UI
volume during its restart, so saved pgAdmin UI settings may have reset. The developer database
migration was not run by this recovery. No new Gloaming library defect was found.

The founder's manual review and live Foundry output review remain pending. These tests use
deterministic clients and do not consume paid inference.
