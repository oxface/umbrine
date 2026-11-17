# Technical dependencies for the employee–mentor loop

Design map for the [selected journey](02-first-internal-journey.md). The manual
[roadmap](03-personal-roadmap-implementation.md), [mentoring](03-mentoring-implementation.md)
and [objective-review](03-objective-review-implementation.md) increments supply self-tracking,
shared readership and the ordinary agreement/completion loop. The released journey also
includes [objective assistants](03-objective-assistance-implementation.md), [planning assistance](03-planning-assistance-implementation.md)
and [native PPR reuse](03-performance-reviews-implementation.md). Employee inbox/delivery remain
separate from the delivered operations.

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
| Roadmap assessor | Independent active linked account, explicit per-roadmap assignment and approval capability; any one eligible assessor may decide its objective requests. |
| Growth coordinator | Coordinate relationships, roadmap assessors and pending status; content readership needs its own relationship/capability. |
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
Personnel skill level. The [native PPR workflow](03-performance-reviews-implementation.md)
implements matching carry-forward, consolidation and separate approval.

## Global Help and assessor assignments

The [global Help portal](../platform/02-product-help.md) supplies one public reader/catalogue,
with contextual links and Markdown guides across modules. Hosted browser acceptance remains pending.
The [roadmap-assessor model](02-development.md#roadmap-assessor-simplification) assigns independent assessors
once per roadmap and lets any one eligible assessor decide. Person-wide mentoring readership remains
separate. The actual decision maker and source revision remain attributable; competing decisions reject
stale state. Help now describes this implemented workflow. Further release interfaces remain below.

## Native performance reviews

The [native PPR implementation](03-performance-reviews-implementation.md) covers full/partial
reviews from assigned-HR preparation through independent stages, consolidation and final approval.
It reuses attributable matching findings and projects explicit approved level outcomes in Personnel.
The shared tabbed workspace and private MAF drafts support the manual operations without making
inference a prerequisite. Browser and live-provider acceptance remain pending.

The [review behavior](02-reviews.md), [Personnel confirmation rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels)
and implementation guide own scope, privacy, returns, withdrawals and persistence. Historical starting
level confirmation remains separate from native review approval. A PPR neither closes a roadmap nor
changes job assignment or employment status.

## Remaining release interfaces

| Dependency | Needed interaction and current limit |
| --- | --- |
| Growth assistance | Draft/refine roadmap objectives and review claim coverage on explicit request. Use exact retained business inputs and permitted evidence; private dialogue/unapplied proposals stay private. Objective/completion assistants and their contracts/evals are implemented; browser and live-provider acceptance remain pending. |
| Employee personal work | Aggregate Growth-owned current responsibilities and navigate to permitted domain actions. Growth's My reviews collection exists; the cross-module Employee inbox and packaging do not. An inbox entry must not authorize or complete work. |
| Notifications and reminders | Durable in-app/email delivery, current-recipient checks, deduplication and stopping obsolete reminders. Invitation email outbox delivery and UI error toasts are not this business notification service. Event/outbox contracts, preferences and timing need design. |
| Evidence attachments | Existing text and HTTP/HTTPS references support the manual loop without fetching URLs. File formats, limits, storage interfaces and source-specific retrieval require separate design. |
| Baseline confirmation | Independently confirm a sourced starting rating; historical full-level ratings must not manufacture point findings. Native PPR confirmation/withdrawal and the Personnel read projection are implemented separately. |
| Performance review | Native stages, source reuse, consolidation/approval, private drafts and explicit level outcomes are implemented; browser/live-provider acceptance, request/reminder delivery and broader source ingestion remain. |

[Shared personal-work rules](../platform/02-personal-work.md) and
[AI rules](../platform/02-ai-assistance.md) own the common meanings. Native module persistence,
audit, current permission evaluation and tenant isolation are available; these consumer
interfaces still require their own authorization/revocation and atomicity evidence. Cloud
identity/deployment qualifications remain in the [identity evidence limits](../architecture/03-identity-and-isolation.md#evidence-and-open-questions)
without making production federation a prerequisite for local development.

## Remaining policy and acceptance

Joint cancellation initiation/confirmation, reopening accepted work, deliberate reuse against
changed requirements, baseline-confirmation authority and notification/reminder policy remain
focused design. [Practical experience/XP](03-practical-experience-implementation.md) now supplies reusable claims and
PPR-confirmed totals. Technology profiles and project/time integration retain separate scope.

The manual integration/browser journeys cover agreement, partial return/resubmission,
acceptance, independent scoped approval, handover and unchanged source retention. Complete
DEV-01–DEV-11 acceptance additionally requires assistant resumption/selective application,
outdated coverage checks, inbox/delivery, agreed cancellation and later PPR reuse. Keep those
release obligations visible rather than treating the manual walkthrough as complete release
acceptance.
