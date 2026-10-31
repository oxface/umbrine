# Authoring code and coding standards review

Reviewed 31 October 2026 against the staged Opening type increment and the existing Criterion,
Personnel and HTTP implementations. The founder approved the proposed conventions on 31 October.
The [coding conventions](../03-coding-conventions.md) now own the agreed rules; this review preserves
the original findings and trade-offs. Follow-up changes keep existing reviewed code hunks intact.

## Delivered follow-up

- Replaced `OpeningTypeCatalogue` with agent-local `OpeningTypeCriterionTools`, using
  `ICriteriaService`, and separate `ObservedCriterionReferences` for retained observation/admission.
- Added internal `ICriterionAuthoring` and `IOpeningTypeAuthoring` contracts for scoped tracked
  targets and proposal application. Their XML documents authority, lifetime and caller-owned
  transactions; public services retain DTO contracts. Criterion audit staging is shared internally.
- Replaced permission mode flags and ambiguous asynchronous helpers in Hiring and the matching
  Personnel paths. Application contracts now distinguish draft saving, revision/history reads,
  proposal generation/refinement and application. Frontend transports mirror those operations;
  editor hooks separate save acknowledgement from replacement of editable fields.
- Split Hiring and Personnel endpoint composition from related read/write declarations, retaining
  shared security filters and URLs. Native workflow definitions and durable state keys stay intact.
- Added direct proposal-rule and observation/tool-adapter cases, plus persisted compaction recovery
  checks for both assistants. Complete visible transcript reads explicitly use `ReadAllAsync`.

The native history policy below is enabled for both assistants; scoped agent guidance and the
coding-conventions document record the approved standards. No live model calls are needed to
verify this structural follow-up; offline evals exercise both suites without claiming model quality.

## Naming and documentation findings

Names should expose the operation, subject when unclear from the receiver, failure semantics
and important effects. Do not impose a minimum word count: `criterion.Publish()` is clear.
Async application methods retain the normal `Async` suffix, including private/internal methods;
framework overrides retain their required names. Use `cancellationToken` consistently.

| Existing pattern | Proposed meaning/name |
| --- | --- |
| `access.RequireAsync(false, token)` | `authorization.EnsureCanViewCriteriaAsync(cancellationToken)` |
| `access.RequireAsync(true, token)` | `authorization.EnsureCanMaintainCriteriaAsync(cancellationToken)` |
| `library.Find(slug, token)` that throws | `GetRequiredCriterionAsync(slug, cancellationToken)` |
| `library.Draft(criterion, token)` | `GetCurrentDraftAsync(criterion, cancellationToken)`; it loads, never creates |
| `Detail(...)` that queries persistence | `GetCriterionDetailAsync(...)`; reserve `ToDetail()` for pure projection |
| `Locked(...)` | `GetOwnedConversationForUpdateAsync(...)`; document its NOWAIT conflict behavior |
| `Input(...)`, `Graph(...)`, `Manager(...)` | `CreateDraftInput[Async]`, `BuildWorkflow`, `CreateCheckpointManager` |
| `Admit(...)` | `ValidateObservedReferences(...)` |
| `ApplyCoreAsync(...)` | Extract named business steps or use `ApplyProposalWithinTransactionAsync(...)` if the wrapper remains necessary |

Avoid boolean arguments that select different operations/permissions. Use explicit methods for
view versus maintain. Ordinary boolean data, such as descending sort order, remains appropriate.
Use descriptive state/parameter names such as `expectedConversationVersion`, `proposalJson` and
`currentDraft`; local `item`, `result` or `key` is acceptable when its meaning is immediate.

XML documentation should explain public application contracts and internal contracts with hidden
constraints: authorization, transaction ownership/flush behavior, locking, side effects and failure
semantics. Document the contract once on the interface, using `inheritdoc` where useful. Do not
add boilerplate comments to every DTO property or obvious private method. Inline comments should
explain the reason for a constraint, not translate the next statement into English.

The same terse names and permission mode flags occur in Personnel's `People` partial files,
not only the new Opening type code. Apply the agreed conventions to affected Hiring paths first,
then a focused Personnel cleanup; avoid an unrelated whole-repository rename.

## Tools and application contracts

`OpeningTypeCatalogue` currently combines native tool definitions, authorized catalogue reads,
observed revision/version capture, JSON persistence and proposal-reference admission. It is an
agent adapter and observation state, not a second business catalogue or persistence repository.

Proposed structure: keep tool definitions close to their agent under `Authoring/Tools`, name the
adapter `CriterionCatalogueTools` (or feature-specific `OpeningTypeCriterionTools`), and isolate
observed-reference state/validation when it is also used by Apply. Tool execution must reuse the
authorized criterion read contract and remain read-only. Agent construction composes those tools;
business querying and permission checks remain in the owning application operations.

Criterion drafting currently receives its exact rubric and Background notes directly and has no
catalogue retrieval task. Do not add tools there solely for symmetry. Reuse this adapter when a
criterion workflow actually needs catalogue search or reconciliation against other definitions.

Prefer existing interfaces when they satisfy a caller. `OpeningTypeCatalogue` can already use
`ICriteriaService` for all of its reads. `CriterionConversations` cannot simply substitute that
interface: `Find`, `Draft` and proposal adoption use internal tracked aggregate operations that
are deliberately absent from the public DTO contract. The Opening type conversation/application
also calls similar internal helpers. Do not expose EF rows through public contracts or duplicate
all concrete helpers in interfaces solely to support mocks. Define a narrow internal authoring
operation interface if it provides a useful test seam; preserve the caller-owned transaction and
use PostgreSQL integration tests for its actual atomicity and locking behavior.

## Endpoint composition

Access already has a clear composition-only `AccessEndpoints`. Hiring mixes direct Criterion
routes with feature mappers, while Opening types and Personnel mix direct record routes with
conversation/account/relationship mappers. This inconsistency is real, though the resulting HTTP
routes/security filters are not inherently incorrect.

Proposed convention: a module mapper only composes feature mappers; a feature mapper creates its
shared authorized/CSRF route groups and delegates to logical read, write and conversation groups.
Do not create one file per endpoint. Keep common security metadata at the shared group.

## Tests and visible transcript paging

Existing eight Opening type integration cases cover atomic Apply/continuation, changed targets,
published reconciliation, pending-draft protection, failure recovery, revoked authority, private
ownership and tenant isolation. Those cases do not cover all pure proposal admission branches.
The added direct rule tests exercise all actions, field/scope bounds, malformed actions/targets,
duplicated keys/references, scale preservation, total payload bounds and invalid revised content.
Invalid revised content is normalized to the same `InferenceFailure.InvalidOutput` contract as
other proposal-admission failures. Source-version observation and database state remain separate
admission/integration responsibilities; no claim of 100% branch coverage is made.

Gloaming's retained `EfConversationTranscript.ReadAsync` has `maxCount = 100`. Each successful
proposal typically creates about five visible entries: instruction, preparing, drafting, proposal
and review. Twenty instructions can therefore reach 100 entries before Apply/discard/failure
entries. The current reader follows every sequence cursor and returns all entries. This prevents
silent truncation; it does not implement incremental UI loading or reduce the final response's
memory/payload size. Keep the loop for correctness and call it `ReadAllAsync` if renamed. Expose
cursor paging through the application/UI contract only when incremental loading is needed.

## Native compaction implementation

The pinned MAF 1.26.0 package contains `SlidingWindowCompactionStrategy`, native triggers and
`AsChatReducer()`. The retained Gloaming EF history provider already accepts an optional native
`IChatReducer`; production authoring supplied none, although a generic reducer integration proof
existed. No library handoff or new orchestration is needed to enable it.

Both authoring flows now use the shared Hiring-owned history policy. A native sliding window
retains at most 24 complete user turns, reduces sooner above 131,072 estimated history tokens,
and preserves at least the newest two turns. Reduction makes no inference call. The EF providers
receive it through their existing reducer parameter; default in-memory providers use the same
policy after successful messages are added. Explicitly supplied history providers remain caller-owned.
The subsequent founder review increased these thresholds from six turns/32K tokens and raised the
separate conversation lifetime cap from 20 to 100 user turns so it does not precede compaction.

This bounds retained working context at history-provider boundaries. It is not a hard limit on
one large request or the growth of a single in-flight tool loop. The current draft and Background
notes are supplied again on refinement; Opening types also supply the latest proposal/references.
Older unincorporated conversational preferences can be lost through truncation. Visible transcript,
business audit and native workflow checkpoint ownership remain separate and intact. Future semantic
summarization or per-model in-flight budgets require a separate policy and allowance-aware evals.

Prefer the native turn-aware strategy to `MessageCountingChatReducer` for these tool-using flows:
the latter's pinned XML documentation says it excludes function call/result messages. MAF's native
compaction groups tool calls/results atomically and supports integration through `IChatReducer`.
[Microsoft compaction documentation](https://learn.microsoft.com/en-us/agent-framework/concepts/agents/conversations/compaction)
explains the difference between request compaction and history reduction; installed package API
inspection confirmed the names and constructors above rather than assuming current web APIs match.
Compaction is marked experimental by MAF; its diagnostic suppression is limited to the policy factory.

## Guidance ownership and enforcement

Backend-only guidance now lives in `src/AGENTS.md`; frontend guidance lives in `apps/AGENTS.md`
and `packages/AGENTS.md`. Keep shared readability, review/staging and verification rules in the root;
link to a durable coding-conventions document for examples and reasoning. Existing feature-routing
and Base UI/theme rules should be linked rather than duplicated. Shared TypeScript packages under
`packages/` must reach the frontend convention too, since `apps/AGENTS.md` does not cover them.

Tools already enforce whitespace/IDE2003, formatting, C# analysis, typed TypeScript, generated-client
drift and lint. Scoped IDE1006 rules now enforce async-modifier method suffixes in the cleaned Hiring/Personnel
paths. Task-forwarding names and useful XML documentation still require review. Architecture tests can protect composition-only host/module seams.
Names that communicate business effects, useful interface seams, logical endpoint groupings and
meaningful test-case selection remain review/agent guidance. Avoid brittle tests that count files,
methods or comments, and avoid global XML warnings that only encourage boilerplate.
