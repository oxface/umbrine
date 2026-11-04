# Criterion library and assisted authoring

Implementation record, 29 October 2026. This delivers the first record-owned Hiring authoring
flow from [the design](03-first-authoring-design.md). Questions, Openings and candidates remain
subsequent slices. The
[Opening type implementation](03-opening-types-implementation.md) records the subsequent increment.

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
Browsing older conversations and retention policies remain later work.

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
it cannot INSERT, UPDATE or DELETE allowance policy. No migration seeds a funded grant.

Use the separate [Umbral workforce portal](../operator/03-first-administration-slice.md) for
explicit installation/organization grants, adjustments and revocation with reasons and audit.
The customer portal cannot approve its own funding. Broader organization administration remains a production prerequisite; allowance requests are optional future scope; ordinary local grants no longer require SQL.

No organization has an allowance by default. Limits use internal organization IDs rather than
public aliases. Both installation and organization monthly call/token ceilings must permit the
request. `InferenceAllowance` commits their reservations together under one short PostgreSQL
advisory lock before each physical provider call. This accounting has its own `inference` schema
and migrations; it is shared infrastructure, independent of Hiring drafts or capability activation.
UTC month rollover selects a new period.

`AllowanceChatClient` covers native streaming and non-streaming calls. Reservations use serialized
input bytes plus bounded instruction/schema overhead and maximum output tokens. They are
conservative capacity reservations, not actual token billing, and are not refunded after uncertain
failure. Initial/refinement input is checked against the shared 128K estimated-token budget,
including the draft, Background notes and instructions, without a per-message character cutoff.
The later shared
[working-history policy](../architecture/implementation/03-inference-evals-implementation.md#working-context-retention)
retains up to 24 complete turns / 128K estimated tokens, with a separate lifetime cap of 100 user
turns and complete visible transcript reads. It supersedes the original serialized-history and
forty-message presentation limits; a separate 2 MiB encoded-message transport cap remains.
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

## Verification

Verification on 29 October 2026 passed 140 ordinary .NET checks, including 21 new Hiring and
allowance integration cases; three explicitly selected hosted tests remained unselected by the
ordinary suite. All fourteen browser journeys passed, followed by a focused final Hiring rerun
covering native checkpoint resumption, input preservation across tabs, stale proposals after an
intervening edit to background notes, private adoption provenance, immutable revision reads, audit snapshots,
server search/sort/pagination and mobile cards. Desktop/mobile screenshots were inspected.

The focused live `refine-description` case passed deterministic execution/domain/preservation
checks and all three judges within the four-call profile: domain quality passed, relevance 4/5,
coherence 5/5. It used the agent's Terra default and Sol judges. Native artifacts are under
`.artifacts/evals/20261029T041813190Z-5a2aa08e/`; this single case is not a new full quality
regression. Ordinary integration/browser tests use controlled providers and no paid inference.

Locked restore, Debug/Release builds, frontend/editor/E2E type checks, all portal production
builds, native OpenAPI/client drift, formatting/lint and both module model/migration drift checks
passed. The final provider metadata assertion verifies the native Foundry adapter exposes its
resolved deployment alias; the database-backed resumption case retains that alias through
refinement and adoption. Test stacks and disposable containers were cleaned up. The developer
database/Keycloak realm was not changed by these isolated journeys.

The scope-aware follow-up adds description-only and rubric-only cases with unfinished unrelated
fields to the native evaluation suite. It uses agent prompt `criterion-v5`, the same output schema,
quality rubric `criterion-quality-v2` and scorer `criterion-native-v4`. Offline evaluation now
covers nine cases. Profile budgets were updated to 9 generation calls, 36 full judged calls and
72 explicit two-model comparison calls; ordinary CI remains unpaid.

Live scope checks under the updated prompt/judge passed for `description-only-incomplete`,
`rubric-only-incomplete` and `refine-description`: execution, domain validity, preservation and
domain quality all passed; each received relevance 4/5 and coherence 5/5. Their native reports
are `.artifacts/evals/20261029T043331290Z-0e864bb7/`,
`.artifacts/evals/20261029T043353522Z-03b9f151/` and
`.artifacts/evals/20261029T043417280Z-202bfae9/`.

The updated domain judge initially matched 7/8 calibration hypotheses. It correctly exposed an
ambiguity in the positive `harmless-paraphrase` fixture: moving “with guidance” to the beginning
could lower the threshold for explaining methods/status codes. That fixture now keeps guidance
attached to endpoint design, with the correction recorded in its label rationale. The one-case
recheck passed (`.artifacts/evals/20261029T043309286Z-7fea4f39/`); its edited validation row is no
longer an untouched held-out check. The other seven rows were unchanged. No judge rule or
negative expectation was weakened to obtain agreement. These runs used 25 provider calls in
total, including the initial smoke check, initial calibration, correction and three scoped checks.

## Review follow-up

Hiring's root view only auto-selects a sole organization or directs the user to the shell's
selector. Organization management opens the Organization portal. `CriterionRevisionView`
names its owning record explicitly. `OrganizationPortalShell` shares brand/switcher composition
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

The evaluation dataset now has thirteen scenarios, including two explicitly PDF-informed synthetic
cases: duplicate Code Quality None/Basic reconciliation and combined development/SDLC scope
without importing source averaging or seniority targets, plus a detailed source-description
preservation case. See [dataset coverage](../../tests/Umbrine.InferenceEvals/Hiring/Criteria/README.md).
The two PDF-informed additions have not had a live provider/judge run. Budgets are now 13 generation calls,
52 judged calls and 104 explicit two-model comparison calls. Earlier recorded live results apply
to the earlier case selection, not these additions or whole-PDF ingestion/matching.

Follow-up verification passed 143 ordinary .NET tests, including persisted-policy concurrency,
revocation without a restart, refusal after global suspension and denial of policy writes by the
customer database login. All eleven offline fixtures passed with zero provider calls. The isolated
native-hosted Playwright suite passed, including sole-organization selection, multiple-organization
header selection and navigation to Organization management. All portal production builds,
frontend/E2E type checks, formatting, lint, OpenAPI drift and inference migration drift passed.
The staged review snapshot was preserved; these review changes remain in the working tree.

## Shared feedback, navigation and organization scale defaults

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

Local Foundry was enabled for the existing local AppHost using the previously saved native
parameters, and the local host was restarted with persistent volumes retained. The Supremacy
received an explicit development allowance of 20 monthly calls and 500,000 conservatively reserved
tokens, under a 100-call/2,000,000-token installation ceiling. This was a local maintenance grant,
not a default grant for new organizations or an implementation of Operator administration.
No paid inference was needed for these UI changes.

Verification of this UI/defaults increment passed 148 ordinary .NET tests and all 15 isolated
browser journeys, followed by a focused Hiring rerun after the final compact-button adjustment.
The latter captured mobile navigation/defaults screenshots and checked overflow at 640, 768 and
1024 pixels. Portal builds, frontend/browser type checks, formatting, lint, native OpenAPI drift
and Hiring migration drift passed. The local Server is healthy after its restart. The staged
review snapshot remains unchanged; this follow-up is unstaged.

## Agent persistence and history verification

The following 29 October increment replaced Hiring's checkpoint-only adapter with shared EF
checkpoint/history/transcript storage and native typed lifecycle helpers. Verification passed
154 ordinary .NET tests (three explicit hosted tests unselected), all 15 isolated Playwright
journeys, frontend type checks, formatting and lint. Eleven offline eval fixtures matched their
expected outcomes with zero provider calls. The Hiring browser case additionally checks pending
feedback, earlier proposal expansion and preservation after reload. Desktop/mobile screenshots
were inspected. This is deterministic integration evidence, not a new live-model quality result.

The migration is prepared and tested against disposable databases; it was not applied to the
running developer database. It drops the old private checkpoint/message storage without backfill,
consistent with disposable pre-v1 data. Recreate old authoring conversations after applying it;
existing criterion definitions are retained. The [shared implementation guide](../architecture/implementation/03-agent-persistence-implementation.md)
owns storage contracts, failure handling, library candidates and remaining limits.

## Manual acceptance status

The 29 October mobile-review follow-up adds a shared editor/assistant workspace: small screens
switch between Definition and Assistant near the top of the editor, while desktop retains both
columns. Both views remain mounted to preserve local instructions across switching and resizing.
Published revisions use the shared TanStack table/mobile cards with sortable revision, name and
publication date columns and row links. The date is projected from the existing
transactional `criterion.published` audit entry, not inferred from later edits. This requires no
schema migration, backfill or change to retained definitions. A missing publication event is
displayed as an unavailable date rather than an invented timestamp.

Verification passed all 109 integration checks and 15 isolated Playwright journeys, including
publication-date equality with audit, mobile/desktop resizing and retention of unsent instructions
across workspace/record switches. Desktop table and mobile assistant/revision-card screenshots
were inspected. Backend and Hiring builds, frontend/browser type checks, OpenAPI/client drift,
formatting and lint passed. No paid model calls or developer-data changes were required.

The founder's manual pass reached assisted criterion authoring and a published revision, with
positive initial feedback and requests for improved mobile assistant access and revision metadata.
Manual acceptance of this follow-up remains pending. Automated suites and agent-inspected
screenshots are technical verification, not a replacement for founder review of the interactions
and real Foundry output. The delivered
[workforce administration slice](../operator/03-first-administration-slice.md) replaces routine
local SQL allowance grants with staff-controlled administration.
