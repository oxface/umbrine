# Coding conventions

Agreed 31 October 2026. These conventions complement the repository's formatter, analyzers and
[frontend ownership rules](03-ui-and-calendar.md#frontend-ownership-and-routing). The
[review record](03-structure-and-stack.md) preserves the findings that prompted them.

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

Persist fixed-shape business state in ordinary relational columns and child/association tables.
Use tenant-scoped keys and foreign keys for owned records, and explicit positions where order matters.
Keep request/response projections at the feature's application boundary. Aggregates expose their
own state and invariants, rather than computed DTO-shaped `Content`/`Draft` views. Copy collections
at read/write boundaries so callers cannot mutate tracked state through DTOs. For privately owned
authoring snapshot lists, prefer replacing the private backing list through small child factories
over hand-written key reconciliation. Preserve explicit ordering and tenant/publication guards;
map read-only domain navigation views through native EF backing fields. Independently referenced
entities keep their own lifecycle. Do not add persistence-only copies solely to serialize JSON.

Hosts and module endpoint mappers compose selected feature mappers. Feature mappers create
shared route/security groups and delegate endpoint declarations to logical read, write,
conversation or relationship groups. Group related endpoints together; a separate file per
endpoint is not required. Keep authorization and CSRF filters on their shared route groups.

Agent tools belong beside the agent under `Authoring/Tools`. A tool used by several agents lives in a
shared `Tools` folder next to those agents, in the nearest common `Authoring` folder, rather than
inside one of the agents' feature folders. Hiring's criterion catalogue tools, used by the Opening and
Opening type agents, live in the module's shared `Authoring/Tools`. Tools adapt authorized application
queries/commands into native tool contracts. Keep source-observation/version admission separate
when it is also needed by business Apply. Use native MAF tools, history, checkpointing and
workflow execution as described in the [inference guide](implementation/03-inference-evals-implementation.md).
Add tools to a workflow when it needs retrieval/actions, rather than to make every agent look alike.

Workflow checkpoint contracts are independent of implementation and prompt revisions. Compatible
edits keep graph/executor/agent identities, state keys and serialized contracts stable; record
execution provenance separately. Before 1.0 a changed recovery contract starts fresh runs and
retains no reader for earlier data. Follow the [checkpoint compatibility policy](implementation/03-inference-evals-implementation.md#checkpoint-compatibility-and-execution-revisions)
for version increments and breaking changes.

## Exports

The [export rules](../platform/02-data-and-content.md#exports) own what an export contains, who may
download it and what is recorded. In code, an export is a `POST` in the module's antiforgery route
group, because it writes an event. The module checks the permission, reads at most
`CsvExport.MaxRows + 1` rows, refuses a larger dataset, and builds the file with `CsvExport.Write`
in `Umbrine.Contracts`. It stages the event with `EfAudit` and `tenantKey:`, and commits before it
returns the file. Give the event a new ID as its subject: record histories match the subject key,
so a record's own ID would put the export into that record's history. In the portal, request the
file as a blob and save it with `@umbrine/ui/lib/save-file`. `PeopleExport` is the first example.

## Migration lifecycle

The pre-v1 baseline has one `Init` migration per owning DbContext, including Access's separately
owned availability and operations contexts. It creates the current model directly; historical
prototype conversions and their upgrade tests are not part of the release baseline.

Use a new empty database for this baseline. Do not apply it over the former migration sequence,
rewrite a developer database's migration history, or reset persistent volumes automatically.
Existing developer databases remain intact until their owner explicitly chooses replacement.
Verify fresh setup, runtime grants, model consistency and the owning business behavior.

After this baseline, retain applied migration IDs and operations and add forward migrations for
model changes. Verify populated upgrades when introducing those migrations. Native migration
generation does not apply changes to a database.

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

Reserve JSONB for documents that need a flexible/versioned shape in the same table, such as
workflow proposals/source observations across definition versions and heterogeneous audit payloads.
Where a document version has a known shape, use native typed EF JSON mappings rather than application
serialization proxies. Opaque framework checkpoints/history retain their owning serializer.
The [Hiring relational increment](../hiring/03-relational-business-state.md) records the current
mapping boundary and adoption of Gloaming's native inline complex-value support. Use native
`ComplexProperty` for existing scalar value objects, with explicit column names/facets where needed;
keep identity, ownership and relationships on entities. Complex collections on EF 10 relational
providers need JSON or ordinary related entity rows; avoid duplicate persistence DTOs and artificial
value types just to use a mapping API.

## Frontend behavior

Feature folders own business UI, hooks and transport; thin routes adapt URL state. Follow the
existing [frontend ownership and shared UI conventions](03-ui-and-calendar.md#frontend-ownership-and-routing).
Prefer shared shadcn Base UI components, Tailwind and semantic theme tokens before creating a
custom primitive. The shared customer shell owns common session/organization navigation;
feature-specific account state and business operations stay in their owning applications.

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

## Tenant isolation rules

PostgreSQL row-level security protects the Personnel, Growth, Hiring, Handbook, Projects and Time
Reporting contexts ([ADR 0013](adr/0013-row-level-security-for-module-contexts.md)). Keep these rules
in all six:

- Do not add `UseTransaction` or `UseTransactionAsync`. `AbsenceReportingWriter` is the one
  exception: it joins the Personnel transaction of the same organization.
- Resolve module contexts from dependency injection. Do not build module `DbContextOptions`,
  `UseNpgsql(connection)` options or contexts by hand outside design-time factories, in `src/` or
  in tests; register the module on the test service provider instead.
- Do not use `IgnoreQueryFilters`.
- Filter new raw SQL on module tables by organization (`"OrganizationId" = {db.RequiredOrganization}`).
  The policies are a second layer and do not replace the condition, which also lets a query use the
  index.
- Pass `tenantKey:` for every module audit entry, never a literal `null`; the history policy hides a
  row with a null tenant key. The guard rejects a missing or literal-null argument but
  cannot see a nullable variable, so review those.
- Tests that inspect stored rows with raw SQL use the setup login, not the customer login. Keep
  the customer login for checks of privileges and policies.
- Select every new table: `.HasRls()` after `HasTenantOwnership(…)`, or `HasRlsPolicy(nameof(…))` for a
  table that another package configures. The catalog test fails for a table without a policy.
- Hold a transaction for every save. Without one it fails with "Begin the owning native PostgreSQL
  transaction…". Reads need none. A save that gets its own transaction begins it after a model call
  has returned. The Growth and Hiring assistants keep theirs across the call, as
  [ADR 0011](adr/0011-bound-request-driven-inference-before-transactions.md) decides.
- Begin a transaction also in a test that expects an `InvalidOperationException` from a save. Without
  one, row-level security throws the same type, so the test could pass without the guard it checks.
- Drop the policy `gloaming_tenant` first in a migration that drops or retypes its column. The
  migrator deploys it again after the migrations.
- Set `umbrine.organization_id` before a test proves a missing `INSERT` grant with raw SQL. A refused
  insert has SQLSTATE `42501` for a policy and for a missing grant, so assert the message too.

`RowLevelSecurityReadinessTests` enforces the source rules and the audit tenant key.
`RowLevelSecurityTests` proves the policies with the customer login.

## Enforcement

CSharpier/Prettier own layout; IDE2003 owns C# block spacing. Scoped IDE1006 naming rules enforce
the async suffix on methods with the `async` modifier in the cleaned Hiring/Personnel paths.
Task-returning forwarding methods, meaningful names and contract documentation still require
review. Typed frontend checks, generated-client drift checks, lint and architecture/integration
checks protect their existing seams. Keep scoped agent instructions short and link here for
examples. Avoid file/method/comment-count tests and global XML warnings that encourage boilerplate.
