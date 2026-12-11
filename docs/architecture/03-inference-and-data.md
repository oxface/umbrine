# Inference, revisions, removal and audit

The [inference guide](implementation/03-inference-evals-implementation.md) owns native agent,
workflow, provider and evaluation composition. [Operator](../operator/03-first-administration-slice.md)
owns persisted allowance administration.

## Funded inference

Commercial entitlement or capability activation does not automatically fund inference. Explicit organization allowance and installation controls should prevent queued/concurrent work from spending beyond approved limits. The Operator application should expose operational state and controlled inspection.

The [organization allowance policy](../platform/02-organizations-and-access.md#independent-capability-controls)
includes monthly token and spending limits administered through Operator. The first customer
flow now reserves conservative call/token allowance against persisted installation and organization
limits before each physical provider call. Actual-usage settlement and monetary billing remain
future work; the [first workforce administration slice](../operator/03-first-administration-slice.md)
now replaces privileged SQL grants with audited staff administration. The eval harness's separate finite call budget is a developer
safeguard. Future subscription or customer-key
funding must preserve the separate authorization, provider selection and usage attribution.

Customer settings expose a narrow, explicitly admitted organization read/opt-out interface.
The customer host never registers the workforce funding-administration interface. The separate
`inference.organization_settings` table stores the enabled flag and optimistic version. Customer
runtime grants permit reading/inserting the preference and updating its flag/version, and appending
customer-origin audit entries to `inference.organization_setting_history` without reading it.
Workforce runtime grants do not permit changing the preference or reading or appending its
history. Accepted changes and their actor, organization and reason commit with their audit entry.

Staff funding history is a separate ledger. `AllowancePolicyDbContext` maps
`inference.allowance_history` with its own migrations; only the workforce login can read or append
it, and the customer login has no grant on it. The database therefore keeps customer-origin rows
out of the staff allowance timeline even for statements run directly as the customer login, so the
timeline can trust the stored event family, scope and staff attribution. The workforce timeline
does not show customer opt-out changes; showing them later would read the customer table
explicitly and label those rows as customer-origin.

Preference edits, staff funding edits and provider-call reservations share the accounting
transaction lock. A disabled preference rejects the next reservation before usage or provider
execution; an already admitted call is not cancelled. Read views clamp remaining monthly
credits/calls at zero. Provider configuration, customer preference and persisted installation and
organization allowances jointly determine availability. Final reservation remains authoritative
when usage changes after a read.

Spending controls are separate from active-request admission. Native ASP.NET Core concurrency
limiting rejects excess provider-generating requests after membership-aware tenant admission and
before module transactions, using chained per-account, per-organization and per-process limits
and no request queue. HTTP 429 names the exhausted limit; the portal still shows generic busy
copy. Rejected requests reserve no credits. Manual reads/writes and proposal Apply/Discard do
not consume an inference permit. Pending human review holds no permit after its request ends.
The [inference guide](implementation/03-inference-evals-implementation.md#request-concurrency)
owns configuration and pool headroom.

Capture the selected source revisions and effective guidance for each inference operation. [AI behavior](../platform/02-ai-assistance.md) defines model/prompt control, organization policy, presentation preferences and optional context selection; implementation must preserve those distinctions.

Source selection and human authority are defined in [AI behavior](../platform/02-ai-assistance.md). The [attachment/source contract](../platform/02-data-and-content.md#inference-sources) requires original/derived attribution, inspectable extracted text and source permissions. Parser selection, supported document variants, asynchronous execution and correction workflows remain design choices.

## Pseudonymization

Pseudonymization is a proposed harness responsibility: minimize context, replace known people, customer and project names consistently within an operation, retain the mapping inside Umbrine and restore permitted references after inference. Probabilistic free-text detection, attachments, tool responses and operation history need evaluation. An external detector would itself receive the original data. Avoid promising complete anonymization or treating pseudonymization as authorization.

Alias scope, result restoration and retained mappings need evaluation; this reduces direct identifier exposure without guaranteeing anonymity or removing every confidential fact. It is not a selected implementation or authorization mechanism.

## Revision storage and removal

Use stable aggregate identities with immutable child content revisions as the starting pattern for definitions. Consumers pin exact revisions; changes are adopted explicitly and restart affected work. Event sourcing could also support historical reads through projections or snapshots, but is not selected merely to retain definition versions. Other aggregate choices remain open.

For permitted hard deletion, owned revision/activity records may use database cascade behavior. Other business dependencies and retained references must block deletion, using restrictive foreign keys where available and explicit module policy for dependencies not enforced by a foreign key. SQL NO ACTION still enforces referential integrity; PostgreSQL RESTRICT differs in when it permits checking. EF tracked-entity behavior also matters: optional relationships can be nulled by some non-cascade mappings. Verify loaded and unloaded references rather than relying only on the generated SQL action's name.

Expected dependency blockers may lead to archival; arbitrary persistence failures must not be treated as proof that an item should be archived. Shared IDeletable or universal removal abstractions are not selected. Organization-wide business-audit retention and deletion-event history are separate open decisions from root-owned activity cleanup.

Business removal eligibility and exact-revision adoption are defined in [history behavior](../platform/02-data-and-content.md#historical-definitions-and-removal). Detailed restart rules remain module-specific. Earlier content remains directly addressable. No shared revision/removal framework is selected.

## Business audit

The [shared business-audit requirements](../platform/02-shared-conventions.md#business-audit)
apply to business objects and processes. Gloaming.Auditing supplies explicit accepted-change
envelopes and native EF staging. Modules choose the business action, subject and permitted
details, and commit the accepted change and audit together. Actor attribution is independent
of tenant admission and resource authority. Recheck the selected package's transaction,
immutability and mapping obligations during [package adoption](implementation/03-gloaming-adoption.md).

The following responsibilities remain with Umbrine:

- Map the cross-cutting history requirement to concrete module events, including creation, edits, approvals, assignment changes, revision switches, archival, deletion and access administration. Define draft/autosave granularity deliberately. Staging is explicit; existing guards cannot detect an omitted audit. Verify important business effects and their audit entries together.
- Design permission-aware record timelines and organization-wide queries, including paging, search and export when needed. Audit detail visibility may be narrower than visibility of the target record. The library does not provide a complete cross-module read experience.
- Establish action and payload conventions, historical payload rendering and selective revision references. Avoid retaining sensitive content without a defined business need.
- Resolve retention and deletion behavior separately from root-owned revisions/activity. The working recommendation is for independent business audit to survive target deletion; current target identifiers do not require business-record foreign keys. Ordinary tracked audit deletion is rejected, so do not assume root cascades provide an audit-retention policy.
- Decide whether rejected or failed attempts need durable records. Audit in a rolled-back business transaction cannot preserve them; a separate durability path is needed if required. Tracked-write guards also do not establish database-level tamper protection.

No additional audit-writing framework is selected. The reusable transactional contract belongs to Gloaming; business meaning, disclosure and retention policy belong to Umbrine unless implementation demonstrates a useful shared mechanism.

## Persistence references

[PostgreSQL foreign-key actions](https://www.postgresql.org/docs/current/ddl-constraints.html#DDL-CONSTRAINTS-FK) and [EF cascade behavior](https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete) distinguish database constraints from tracked-entity changes.
