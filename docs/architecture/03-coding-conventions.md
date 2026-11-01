# Coding conventions

Agreed 31 October 2026. These conventions complement the repository's formatter, analyzers and
[frontend ownership rules](03-ui-and-calendar.md#frontend-ownership-and-routing). The
[review record](research/03-coding-standards-review.md) preserves the findings that prompted them.

## Names describe operations

Use verbs for operations and include the subject when the receiver does not make it clear.
Distinguish loading, creation, conversion, mutation and persistence. Short names are appropriate
when the receiver already supplies the context: `criterion.Publish()` is clear.

| Intent | Convention | Example |
| --- | --- | --- |
| Load a required tracked entity | Name the subject and required result; throw its not-found exception | `GetRequiredCriterionAsync` |
| Load an optional result | Make absence part of the contract | `FindAsync` returning a nullable result |
| Load an existing draft | State that it is retrieval, not creation | `GetCurrentDraftAsync` |
| Pure DTO conversion | Use `To...`; perform no I/O | `ToDetail` |
| Query a resolved DTO | Use `Get...Async`; describe its reads | `GetOpeningTypeDetailAsync` |
| Permission precondition | Name the authority and subject explicitly | `EnsureCanMaintainCriteriaAsync` |
| Lock an owned conversation | Include update intent; document transaction and NOWAIT semantics | `GetOwnedConversationForUpdateAsync` |
| Build framework objects | Name the constructed object | `BuildWorkflow`, `CreateCheckpointManager` |

Task/ValueTask-returning application methods use `Async`, including private/internal helpers.
Framework-defined names retain their required spelling. Use `cancellationToken` consistently.
Use parameter names such as `expectedConversationVersion`, `proposalJson` and `currentDraft` when
a shorter word would hide meaning. Local `item`, `result` and `key` remain appropriate when clear.

Separate operations when a boolean selects different authority, persistence or replacement
behavior. `EnsureCanViewCriteriaAsync` and `EnsureCanMaintainCriteriaAsync` replace a permission
mode flag. A boolean that is data, such as descending sort order, remains appropriate. Shared
algorithms may use a named purpose enum when distinct entry points need different contextual
behavior; new enum values are explicit and start at 1.

Name private steps by their responsibility. Extract business steps or state the transaction role
instead of adding arbitrary `Core`/`Impl` suffixes to distinguish an implementation method.

## Contracts and ownership

Prefer an existing interface when it describes the caller's actual operations. Use a small
internal operation contract when authoring needs tracked aggregate state and a caller-owned
transaction. Keep those tracked types inside the owning module. Public contracts return DTOs;
adding internal persistence helpers to a public interface is not a substitute for choosing its
scope. Concrete internal collaborators remain appropriate when no separate contract is needed.

Prefer ordinary interface implementations, including internal authoring contracts. Keep the
contract separation in the interfaces and their documented obligations; use explicit
implementations only when a concrete member conflict requires them. Aggregate methods remain
free of database access. Module persistence collaborators own reusable definition-lock SQL;
application services coordinate their use.

Map compatible JSON-shaped records directly with native EF JSON configuration. Avoid duplicate
content types solely to adapt collection interfaces. When mapped records are also service contracts,
copy incoming and outgoing collections so callers cannot mutate tracked aggregate state.

Hosts and module endpoint mappers compose selected feature mappers. Feature mappers create
shared route/security groups and delegate endpoint declarations to logical read, write,
conversation or relationship groups. Group related endpoints together; a separate file per
endpoint is not required. Keep authorization and CSRF filters on their shared route groups.

Agent tools belong beside the agent under `Authoring/Tools`. They adapt authorized application
queries/commands into native tool contracts. Keep source-observation/version admission separate
when it is also needed by business Apply. Use native MAF tools, history, checkpointing and
workflow execution as described in the [inference guide](implementation/03-inference-evals-implementation.md).
Add tools to a workflow when it needs retrieval/actions, rather than to make every agent look alike.

## Documentation and tests

Document public application contracts and internal contracts with hidden obligations: required
authority, transaction ownership, tracked-state lifetime, flush/commit behavior, locking, effects
and failures. XML belongs on the interface when one exists; use `inheritdoc` when useful. Add
inline comments for the reason behind a constraint. Obvious private helpers and DTO properties
do not need boilerplate descriptions.

Use cheap deterministic unit cases for branching pure policies, bounds and invariant combinations.
Exercise authorization, tenant/owner isolation, transaction rollback, locking and actual persistence
through integration tests. Browser journeys cover meaningful user flows. Native eval fixtures
and paid judges have separate purposes; passing fixtures alone is not quality evidence.

For known structured JSON state, use EF complex properties/collections mapped with `ToJson`.
Keep tracked values typed and copy mutable collections at application read/write boundaries.
Opaque framework checkpoints/history and heterogeneous versioned envelopes retain their owning
serializer; do not model their internals as business complex properties.

## Frontend behavior

Feature folders own business UI, hooks and transport; thin routes adapt URL state. Follow the
existing [frontend ownership and shared UI conventions](03-ui-and-calendar.md#frontend-ownership-and-routing).
Prefer shared shadcn Base UI components, Tailwind and semantic theme tokens before creating a
custom primitive. Shared package presentation stays independent of portal business/account state.

Use the shared TanStack Table collection composition for interactive record lists, sorting,
filtering, visibility and paging. Use TanStack Form for business-form values, touched state and
field/form validation, composed with the shared Base UI controls. TanStack Query retains transport
state; form integration must preserve autosave acknowledgement, newer edits and unsaved-change
guards. Draft saving permits incomplete content; submit/publish applies the stricter business
validation. Search filters, individual toggles and assistant composers can retain simple local
state when they do not need a business form's lifecycle.

Reuse shared `TextField`/`FieldSelect` compositions for labeled text/select controls. Keep label
styling separate from editable text so controls do not inherit bold or muted label styles. Native
HTML inside an owned shadcn primitive remains appropriate; library use is about its behavior and
composition, not replacing every semantic HTML element.

Transport methods name their operation (`getRevision`, `saveDraft`, `applyProposal`). Hooks use
specific state names such as `conversationQuery`, `assistanceStatusQuery` and
`newConversationRequested`. Derive loading/error/authority from their owning queries and compose
shared feedback/guards. Separate acknowledging an autosave from replacing editable fields, so
newer unsaved edits survive an earlier save response. Use established query/mutation and error
metadata patterns rather than creating another feedback mechanism.

## Enforcement

CSharpier/Prettier own layout; IDE2003 owns C# block spacing. Scoped IDE1006 naming rules enforce
the async suffix on methods with the `async` modifier in the cleaned Hiring/Personnel paths.
Task-returning forwarding methods, meaningful names and contract documentation still require
review. Typed frontend checks, generated-client drift checks, lint and architecture/integration
checks protect their existing seams. Keep scoped agent instructions short and link here for
examples. Avoid file/method/comment-count tests and global XML warnings that encourage boilerplate.
