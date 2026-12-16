# Criterion library and assisted authoring

Current criterion library, manual/assisted authoring and publication.
[Definition behavior](02-definitions.md) owns the business rules.

## Library and revisions

`apps/hiring` is a separate portal, composed with the other customer applications in Aspire,
application discovery and the organization switcher. An account's sole organization is selected
by default. Native cookie/OIDC and the server's admitted organization route remain the same.
The local portal uses HTTPS 17446; both manual E2E and native hosted tests use dynamic portal ports.
Fresh Keycloak imports include all three exact callback/logout pairs. Existing realms need the
additive callback update in [orchestration](../../orchestration/README.md).

Hiring registers `hiring.criteria.view` and `hiring.criteria.maintain` in the existing permission
catalog. Maintain includes reading, authoring and publishing; technical administration and grant
authority imply neither. Existing organization-defined roles can bundle these permissions.
Private assistance additionally requires maintain authority and conversation ownership.

The module owns its `hiring` schema, migrations, runtime grants, tenant filters and synchronous/
asynchronous save guards. Stable criterion identities have public slugs and a version. Separate
revision records store structured content, saved background notes and publication state. The UI
labels these notes **Background notes**; the existing API/persistence field remains `Context`.
They retain optional authoring constraints across conversations, independently of private chat.
Draft changes allow incomplete name/description/rubric descriptions; structural scale keys and
field bounds are enforced. Publication requires a name, description and every level description/label.
The initial ordered scale is None/Basic/Good/Strong/Expert. Authors can change draft scale labels
and add/remove levels; stable keys are retained internally.

Publishing closes the current draft as an immutable revision. Starting the next revision copies
the last published content and background notes into a new draft. Earlier published revisions remain
addressable. Aggregate operations own transitions; EF's save guard also rejects modification
or deletion of a revision that was already published. Optimistic concurrency protects the
criterion and its draft writes. Accepted business changes and their versioned semantic audit
payloads commit in the same transaction. Runtime SQL grants keep history append-only.

The editor debounces autosave, protects unsaved changes, separates definition/history/revisions
and renders published content without draft-save status. Labels use the shared native Base UI
Field composition. Record history uses the shared `AuditHistory` adapter and server pagination.

## Pagination

The shared [`Umbrine.Contracts`](../../src/Umbrine.Contracts/Pagination.cs) defines zero-based
`PageRequest` and `PagedResult<T>` with items, page index/size and filtered total count. Page
sizes are 1–100; negative/oversized requests are rejected. Module queries retain responsibility
for authorization, filter vocabulary, ordering and projection. They count the admitted filtered
query, apply a whitelisted sort plus stable identity tie-breaker, then Skip/Take in PostgreSQL.

Criteria accept name search, draft/published-state filtering and name/published-revision sorting.
Search treats `%` and `_` as literal input. History orders by occurrence timestamp and audit ID.
Offset pages are not a snapshot during concurrent changes; high-volume append-only feeds can
adopt a separate cursor contract when needed rather than hiding cursor semantics behind page
numbers. Counts and rows are separate reads and may change between requests.

The shared `useServerCollection` hook resets to the first page on search/filter/sort/size changes
and debounces search. Hiring uses the existing TanStack table with manual sorting/pagination,
so the browser never sorts or paginates a returned page again. The existing collection controls
supply header sorting, columns/order settings, mobile cards, row links and pagination. Column
preferences are scoped to account/organization in localStorage. People still uses client paging
of its complete authorized array; Access/Personnel history retains its existing bounded read.
Migrating those endpoints is separate work.

## Assistant, adoption and privacy

[`@umbrine/assistant`](../../packages/assistant/README.md) owns reusable presentation and controls.
Hiring owns its typed API/hooks and proposal preview. The editor supports manual content without
provider credentials; assistant availability requires provider configuration and an independent
organization allowance. UI text and permission/event labels are translated on the frontend.
Server responses carry stable codes, actions and structured values.

Each generation captures the criterion version covering both draft and background notes. Whole-criterion,
description-only and rubric-only scopes are supported. Scope is explicit in the native graph input and review response. Proposal validation requires completeness only within that scope, allowing unrelated unfinished draft fields. Scope merging is enforced on the server,
including fields outside the requested scope; a model suggestion cannot overwrite them. New
instructions affect the generation rather than silently editing saved background notes. Authors
edit those notes explicitly. AI cleanup/adoption of background notes remains a later authoring operation.

A conversation belongs to one author, organization and criterion. Permission to read the criterion
or its business history exposes no private chat/checkpoint. The latest private conversation can
be resumed; a fresh conversation uses current saved content. Restoring/refining supplies the
latest authorized draft, background notes and rating scale rather than treating old chat as authoritative.
The UI shows the active conversation, its earlier proposals and the current pending proposal.
Browsing older conversations remains later work. Private conversations and checkpoints are retained
indefinitely in v1; a purge is designed with Hiring candidate erasure
([retention](../architecture/implementation/03-agent-persistence-implementation.md#retention-and-erasure)).

The [shared agent persistence implementation](../architecture/implementation/03-agent-persistence-implementation.md)
now retains stable visible entries and exact earlier proposal contents in the active conversation.
The assistant shows timestamped preparation/drafting/review milestones and apply/discard/failure
outcomes, with a pending indicator and expandable historical proposals. Technical executor traces
stay in debug diagnostics. Older-conversation browsing remains separate work.

The host runs the existing native MAF graph. It drains through the completed waiting superstep,
saves the selected checkpoint/request identity and reconstructs the graph/session on resume.
It answers the re-emitted typed review port; acceptance/discard makes no provider call. Workflow
compatibility is pinned by definition version. Older incompatible graphs are rejected.

The shared native EF checkpoint adapter stores opaque payloads as order-preserving text. Earlier
PostgreSQL restoration testing found that jsonb reordering breaks nested MAF history metadata;
the shared adapter preserves that lesson without provider-specific JSON column requirements.
An EF-backed native history provider now stores immutable context snapshots. The checkpointed
agent session selects the exact snapshot, including when restoring an earlier branch. Private
conversation ownership and optimistic versioning still select the authorized business head.

One database transaction and NOWAIT row lock serialize each existing conversation operation.
A competing refinement returns a conflict before making another provider call. Provider awaits
do not block a thread, but this bounded request-driven host retains its database transaction
and connection during the turn. It is not a distributed workflow scheduler. Native Durable Task
hosting remains the direction before adding background retries, timers or scheduled traversal.
A crash/cancellation before commit may spend provider tokens without retaining the new turn;
there is no automatic retry or exactly-once provider guarantee.

A proposal remains separate from the editable draft. Application checks both conversation
version and captured criterion version, then commits the draft write, business provenance and
conversation completion together. An intervening edit marks it stale; refine/regenerate from
the latest saved content before applying. Publication remains a separate human action. Provider
failures never publish or automatically apply content.

## Inference configuration and allowances

OpenAI and Foundry use the shared native client factory and the criterion agent's Terra/default
generation settings. Conversations retain the logical model and resolved provider model/deployment.
The captured binding stays with that conversation; no provider-switch compatibility bridge is included.
Apply/discard do not invoke a model.
Local Aspire uses OpenAI by default; `Inference:Enabled=false` disables credential injection. Keep native Aspire
parameters in the local AppHost's user-secret store as documented in the [inference guide](../architecture/implementation/03-inference-evals-implementation.md#provider-and-secret-setup).
No provider key is forwarded to portals, invitation Worker or E2E.

Allowance ceilings are persisted in `inference.limits`, independently of provider configuration.
`installation` identifies the global ceiling; an internal organization GUID identifies each
organization grant. The customer Server has SELECT access to policies and can reserve usage;
it cannot INSERT, UPDATE or DELETE allowance policy or write the staff allowance history.
No migration seeds a funded grant.

Use the separate [Umbral workforce portal](../operator/03-first-administration-slice.md) for
explicit installation/organization grants, adjustments and revocation with reasons and audit.
The customer portal cannot approve its own funding. Broader organization administration remains a production prerequisite; allowance requests are optional future scope; ordinary local grants no longer require SQL.

No organization has an allowance by default. Limits use internal organization IDs rather than
public aliases. Both installation and organization monthly call/token ceilings must permit the
request. `InferenceAllowance` commits their reservations together under one short PostgreSQL
advisory lock before each physical provider call. This accounting has its own `inference` schema
and migrations; it is shared infrastructure, independent of Hiring drafts or capability activation.
UTC month rollover selects a new period.

`AllowanceChatClient` covers native streaming and non-streaming calls. Feature code obtains it only
through `IInferenceChatClients.CreateMetered`; the raw `Create` is for hosts and evaluations, and an
architecture test rejects any module call to it. Reservations use serialized
input bytes plus bounded instruction/schema overhead and maximum output tokens. They are
conservative capacity reservations, not actual token billing, and are not refunded after uncertain
failure. Initial/refinement input is checked against the shared 128K estimated-token budget,
including the draft, Background notes and instructions, without a per-message character cutoff.
The shared
[working-history policy](../architecture/implementation/03-inference-evals-implementation.md#working-context-retention)
retains up to 24 complete turns / 128K estimated tokens, with a separate lifetime cap of 100 user
turns and complete visible transcript reads. A separate 2 MiB encoded-message transport cap remains.
Actual-usage settlement,
monetary pricing, organization-managed provider keys remain later work.
SDK retries stay disabled; an exhausted or missing allowance refuses the call. Policy is read
fresh at each reservation, so edits apply without a Server restart. They do not cancel previously
admitted work. Administrative policy writes use the same short advisory lock as reservations to
serialize a change with admissions. Failed reservations clear tracked accounting state as well
as rolling back their transaction.

The isolated E2E AppHost explicitly selects a deterministic provider transport. This
mode is rejected outside Development, receives no Foundry secrets and is never selected by the
local AppHost. Both E2E and integration tests exercise actual PostgreSQL allowance enforcement; the Hiring journey explicitly funds its disposable organization through the workforce API.

## Service and proposal boundaries

Hiring's root view only auto-selects a sole organization or directs the user to the shell's
selector. Organization management opens the Organization portal. `CriterionRevisionView`
names its owning record explicitly. `PortalShell` shares brand/switcher composition
across all customer portals while each application keeps its queries, routes and application links.
The collection components compose a TanStack table, toolbar, settings, mobile cards and paging;
they are reusable presentation, not a persistence repository.

`ICriteriaService` is a permission-aware application-operation contract. `CriteriaService` implements
it and uses EF directly. It is not a raw repository; reserve `Store`/`Repository` for a persistence
boundary if one is introduced. `CriterionWorkflowRunner` separately owns native MAF start,
restore and review-port handling. The conversation service owns authorization, locks, versions
and business writes. Host-side `AddHiringHttp` composes module and exception-handler registration
without introducing an ASP.NET dependency into the business module; Access/Personnel follow suit.

Proposal scope is an edit mask for the criterion identified by the authorized URL, not a rubric
identifier. A criterion revision currently has one rubric: its ordered proficiency levels.
`Rubric` therefore selects all those levels; individual-level selection is not implemented.

## Shared feedback and organization scale defaults

The Hiring portal now offers a left navigation drawer using the shared Base UI Sheet, including
criteria and organization criterion defaults. The same drawer works on mobile. The record header
keeps its back link and title, without an additional application-name eyebrow. Shared Select
menus fit their content within the available viewport; record tabs hide vertical overflow.
Assistant forms and rubric sections use grid gaps so zero-margin explanatory text does not erase
the intended space before commands or level editors. Creation commands and app discovery include
icons. Theme colors remain semantic shared tokens, as required by the root agent guidance.

The [app-shell guide](../../packages/app-shell/README.md) owns the global loading/working/saving/
unsaved/saved presentation and hook for non-query work. Direct grant writes now use that same
feedback without per-page success banners. Draft-local save status remains beside the editor.

`ICriterionDefaults` reads/writes a tenant-owned, versioned `hiring.criterion_defaults` record.
Maintaining Hiring definitions authorizes changes; read-only users can inspect defaults. Aggregate
validation requires 2–10 distinct stable keys and nonempty bounded labels. Create operations copy
the current default scale; existing drafts/revisions and their later refinements retain their own
scale. Concurrent changes fail with a conflict. Accepted changes append a versioned semantic audit
entry in the same transaction. No legacy content conversion or backfill is introduced.


Domain validation applies structural constraints during autosave and completeness at publication.
`CriterionContentPolicy` owns reusable domain checks; inference adapters add selected-scale/output
checks and map domain failures without introducing `InferenceException` into domain invariants.
Stable keys and order define the selected scale; localized or custom labels are presentation/data,
not universal domain grades.
