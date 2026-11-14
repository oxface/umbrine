# Technical dependencies for the employee–mentor loop

Design map for the [selected journey](02-first-internal-journey.md). The manual
[roadmap](03-personal-roadmap-implementation.md), [mentoring](03-mentoring-implementation.md)
and [objective-review](03-objective-review-implementation.md) increments supply self-tracking,
shared readership and the ordinary agreement/completion loop. The released journey also
includes [objective assistants](03-objective-assistance-implementation.md). Employee inbox/delivery
and later-review reuse remain separate from the delivered operations.

## Settled ownership and reuse

Growth owns objective agreement, completion claims, findings and formal reviews. Personnel
owns recognized current levels and company-relationship decisions. Access supplies admitted
organization/actor context, capabilities and minimal member lookup. Modules cross the owning
module's Contracts boundary rather than querying its private tables.

Reuse Hiring's stable published references, optimistic editing, retained assessment inputs,
explicit application and source-version checks. Growth keeps its own aggregates and
permissions; no shared Hiring/Growth assessment aggregate or general review engine is selected.
The current [review implementation](03-objective-review-implementation.md) records concrete
operation contracts, concurrency, source retention and tenant guards.

Growth assistance reuses the shared inference allowance, Microsoft Agent Framework execution,
private persisted conversations/checkpoints and assistant UI. Growth owns context
selection, prompts, typed proposals, validation and business effects. Read the
[inference implementation guide](../architecture/implementation/03-inference-evals-implementation.md)
and [API reference](../architecture/implementation/03-agent-framework-api.md) before changing
those paths. Hiring's [authoring composition](../hiring/03-authoring-composition.md) is
implementation evidence, not a replacement for Growth's own assessment semantics.

## Actors and access

| Actor | Responsibility and authority |
| --- | --- |
| Employee | Current trusted person/account link plus own-roadmap capability; prepare work, request agreement, submit/revise claims. Self-completion remains self-reported. |
| Mentor or reader | Explicit current relationship and roadmap read capability; follow saved objectives, applied notes and review records. No approval authority from readership. |
| Objective approver | Independent active linked account, per-objective designation and approval capability; default scope is only that objective and permitted supporting sources. |
| Growth coordinator | Coordinate relationships, objective approvers and pending status; content readership needs its own relationship/capability. |
| Baseline confirmer | Future independent, scoped confirmation of externally sourced starting ratings; no fabricated historical native PPR. |
| Framework maintainer | Prepare/publish definitions; publications do not rewrite references already adopted by objectives or reviews. |

The [development rules](02-development.md#mentoring-and-approver-assignments) own assignment
and handover policy. Every protected operation needs trusted organization context, active
admission and current permissions; a technical administrator or job title gains no implicit
Growth content access. The Access-owned recipient-capability lookup supports responsibility
readiness without exposing another user's grants. Identity/link revocation does not transfer
responsibility or erase completed attribution.

## Delivered return and resubmission example

An objective agrees theory point T and practical point P against exact published requirements.
The employee submits claim C1 with theory evidence E1. The approver records demonstrated T as
finding J1 and returns C1 for the missing practical work. A later C2 includes E1 and practical
E2. The approver explicitly retains J1 and adds J2 for P before accepting completion.

C1, C2, E1, E2, J1 and J2 retain their own inputs and attribution; current notes cannot rewrite
them. Handover preserves the agreement and pending submission. A substantive scope/rubric
change restarts agreement/review for that objective. Accepting the objective changes no
Personnel skill level. These manual operations are implemented; later PPR carry-forward
still needs its own matching, consolidation and approval contracts.

## Immediate next slice

The [global Help portal](../platform/02-product-help.md) supplies one public reader/catalogue,
with contextual links and Markdown guides across modules. Hosted browser acceptance remains pending.

Separately, the selected next Growth business increment is
[readable objectives and roadmap assessor assignment](02-development.md#roadmap-assessor-simplification).
It removes the routine technical-reference exchange and per-objective designation from the intended
employee–mentor journey. The selected policy assigns assessors to one particular roadmap and lets any one
eligible assessor decide; person-wide mentoring readership remains separate. The actual decision
maker and source revision remain attributable, and competing decisions require stale-state handling.
The current manual approval operations remain until that implementation; Help guides must distinguish
the delivered assignment flow from the selected upcoming roadmap-assessor behavior.
The [help renderer comparison](../architecture/03-ui-and-calendar.md#markdown-workflow-help) recommends
the existing Markdown/UI stack used by the separate public Help frontend.

## Remaining release interfaces

| Dependency | Needed interaction and current limit |
| --- | --- |
| Growth assistance | Draft/refine roadmap objectives and review claim coverage on explicit request. Use exact retained business inputs and permitted evidence; private dialogue/unapplied proposals stay private. Objective/completion assistants and their contracts/evals are implemented; browser and live-provider acceptance remain pending. |
| Employee personal work | Aggregate Growth-owned current responsibilities and navigate to permitted domain actions. Growth's My reviews collection exists; the cross-module Employee inbox and packaging do not. An inbox entry must not authorize or complete work. |
| Notifications and reminders | Durable in-app/email delivery, current-recipient checks, deduplication and stopping obsolete reminders. Invitation email outbox delivery and UI error toasts are not this business notification service. Event/outbox contracts, preferences and timing need design. |
| Evidence attachments | Existing text and HTTP/HTTPS references support the manual loop without fetching URLs. File formats, limits, storage interfaces and source-specific retrieval require separate design. |
| Baseline confirmation and Personnel | Independently confirm a sourced starting rating and project recognized current levels/provenance. Historical full-level ratings must not manufacture point findings. No result-publication contract is implemented. |
| Performance review | Reuse matching unchanged findings, collect independent overlapping contributions, resolve gaps/returns and perform human consolidation/approval. Objective acceptance does not substitute for this workflow. |

[Shared personal-work rules](../platform/02-personal-work.md) and
[AI rules](../platform/02-ai-assistance.md) own the common meanings. Native module persistence,
audit, current permission evaluation and tenant isolation are available; these consumer
interfaces still require their own authorization/revocation and atomicity evidence. Cloud
identity/deployment qualifications remain in the [identity evidence limits](../architecture/03-identity-and-isolation.md#evidence-and-open-questions)
without making production federation a prerequisite for local development.

## Remaining policy and acceptance

Joint cancellation initiation/confirmation, reopening accepted work, deliberate reuse against
changed requirements, baseline-confirmation authority and notification/reminder policy remain
focused design. Structured experience, technology profiles and PPR are separate scopes rather
than prerequisites for the manual objective loop.

The manual integration/browser journeys cover agreement, partial return/resubmission,
acceptance, independent scoped approval, handover and unchanged source retention. Complete
DEV-01–DEV-11 acceptance additionally requires assistant resumption/selective application,
outdated coverage checks, inbox/delivery, agreed cancellation and later PPR reuse. Keep those
release obligations visible rather than treating the manual walkthrough as complete release
acceptance.
