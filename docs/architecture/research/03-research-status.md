# Research status and unresolved technical work

Existing handoff status was recorded through 15 October 2026 and reconciled with the current Gloaming checkout on 26 October. Later research and decisions are dated below. Delivered research and library capabilities do not implement Umbrine's business policy or authorize every candidate abstraction.

## Existing shared-project research

The two requests below were passed to the former modulith-foundry team, now Gloaming. The [26 October readiness review](03-gloaming-readiness.md#existing-research-prerequisites) located their delivered assessments and later bounded Access, permission/query and RLS implementations. The shared-project research is available; waiting for these results is no longer a prerequisite to begin a bounded first Umbrine slice. Adopting recommendations and proving Umbrine's composition remain separate work. The original requested scopes were:

1. **Access and resource authorization:** assess users/identities/memberships/invitations, module-owned permission definitions, scoped roles and overlapping grants, OpenFGA modular/configurable models versus a focused native implementation, authoritative relationship storage, revocation/concurrency, query filtering and native HTTP/worker integration. Distinguish editable Access template policy from reusable library mechanisms. A custom FGA is an evidence-driven alternative, not a required outcome.
2. **Tenancy and PostgreSQL RLS:** verify current guarantees and authorization ordering, assess narrow optional RLS integration, and define real PostgreSQL proof cases for reads/writes, missing context, pooled connections, rollback, raw/bulk paths, privileges and concurrent workers. Preserve the independence of the tenancy core from EF, FGA and consumer Access policy.

## Membership-suspension addendum

The founder confirmed during documentation cleanup that the membership-suspension backlog addendum has already been handed to the research team. The earlier local-file references have been removed. This records delivery, not completion or acknowledgment of this addendum, and creates no additional pre-development research gate.

The existing source inspection and remaining admission/queued-work/reactivation questions are summarized in [identity and isolation](../03-identity-and-isolation.md#identity-and-admission). Product suspension behavior is retained in [organizations and access](../../platform/02-organizations-and-access.md#organizations-and-admission).

The [current readiness review](03-gloaming-readiness.md) also records the Access sample's later suspension/reactivation and atomic-audit examples. These are implementation references; Umbrine still owns its membership and queued-work policy.

## Messaging exploration

[Kafka is the accepted first choice](../03-structure-and-stack.md#messaging-and-event-streaming) for Umbrine messaging and event streaming, agreed on 24 October 2026 and recorded in [ADR 0007](../adr/0007-kafka-for-messaging-and-event-streaming.md). [Messaging options research](03-messaging-options-research.md) retains the comparison with Azure Service Bus and RabbitMQ, including KRaft, Share Groups and telemetry-pipeline context. The separate [cost comparison](03-messaging-cost-research.md) records illustrative traffic scenarios, rates and quote limits. Managed provider/tier, client integration, concrete topology and retention/bootstrap contracts remain open implementation choices; the research creates no additional pre-development gate.

## Other work and boundaries

Current external delivery requests are tracked in [handoffs](../../handoffs/index.md). The
[native MAF library request](../../handoffs/2026-10-29-gloaming-agent-persistence.md) owns its
scope and delivery/adoption status. The [29 October delivery review](../../handoffs/2026-10-29-gloaming-delivery-review.md)
verified retained packages and independent consumers. The [implementation record](../implementation/03-agent-persistence-implementation.md#verification) owns subsequent Umbrine adoption evidence and the remaining browser rerun.
Historical first-consumer feedback is retained in the [handoff archive](../../handoffs/archive/2026-10-29-gloaming-consumer-feedback.md).

### Remaining investigations

- [Export conventions research](../../platform/02-data-and-content.md#export-direction-and-pending-research) is a separately requested product slice, still planned.
- [Business audit](../03-inference-and-data.md#business-audit) needs implementation-time consumer design and feedback, not another up-front research gate.
- Identity federation/cloud rehearsal, resource/query authorization, module packaging, first implementation/AI slices, workflow restart rules and deployment/worker proof remain unresolved design or validation work.
- Gloaming owns reusable mechanisms, contracts and application patterns. Umbrine owns business policy and semantics; [Folio adoption](../../hiring/03-folio-integration.md#integration-questions-still-open) must select concrete reuse boundaries.

[Coverage review](../../coverage.md) tracks the next discussion sequence. The broad application pass did not complete these technical investigations.
