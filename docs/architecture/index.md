# Architecture documentation

Cross-cutting technical direction. Platform owns user-visible shared behavior; application slices
own their specific behavior and technical specializations.

## Reading order

| Document | Read for |
| --- | --- |
| [01-overview.md](01-overview.md) | Architectural goals, boundaries and evidence limits |
| [03-coding-conventions.md](03-coding-conventions.md) | Agreed naming, contracts, documentation, endpoint composition, frontend behavior and enforcement |
| [03-structure-and-stack.md](03-structure-and-stack.md) | Monorepo, selected frontend/build baseline, modules, contracts, hosts and Kafka messaging direction |
| [03-identity-and-isolation.md](03-identity-and-isolation.md) | Admission, identity, cookies, credentials, tenancy and resource authorization |
| [03-inference-and-data.md](03-inference-and-data.md) | Inference spending, pseudonymization, revisions, deletion and audit |
| [03-ui-and-calendar.md](03-ui-and-calendar.md) | Shared UI/localization contracts, dates and draft/concurrency representation |
| [03-operations.md](03-operations.md) | Hosting, deployment, local development, email and deferred offline archival |

## Implementation and evidence

| Folder | Read for |
| --- | --- |
| [Implementation](implementation/index.md) | Delivered mechanisms, setup, verification and current limits: foundation, invitations, roles and native AI infrastructure |
| [Research](research/index.md) | Dated API/source evidence, option comparisons, readiness assessments and unresolved investigations |
| [Handoffs](../handoffs/index.md) | Current external delivery requests and archived correspondence; coordination material rather than architecture contracts |

Application implementation records stay with their owners, including
[Personnel](../personnel/03-people-implementation.md) and
[Hiring](../hiring/03-criterion-authoring-implementation.md).

## Ownership and dependencies

This slice has no separate level-2 product specification. [Platform](../platform/index.md) and
application documents own business behavior. [Coverage](../coverage.md) tracks review status
and remaining work; pending candidates are not accepted ADRs. Durable technical direction stays
at this level, while implementation and research retain their separate status and proof limits.

## Decisions

- [0001: Begin with a modular monolith and independent shared projects](adr/0001-modular-monolith-and-shared-projects.md)
- [0002: Keep Umbrine in one monorepo](adr/0002-monorepo.md)
- [0003: Preserve module persistence ownership and explicit contracts](adr/0003-module-persistence-and-contracts.md)
- [0004: Start with shared tables and tenant discriminators](adr/0004-shared-tenant-database.md)
- [0005: Separate the Operator host and authentication](adr/0005-separate-operator-host.md)
- [0006: Target Azure Container Apps through Aspire](adr/0006-aca-through-aspire.md)
- [0007: Prefer Kafka for messaging and event streaming](adr/0007-kafka-for-messaging-and-event-streaming.md)
- [0008: Use public slugs while retaining stable internal identities](adr/0008-public-slugs-and-stable-identities.md)
- [0009: Use Microsoft Agent Framework for AI execution and workflows](adr/0009-use-microsoft-agent-framework.md)

Each ADR identifies when the decision was recorded and whether its rationale is retrospective
or directly agreed. Accepted records describe intended design, with implementation and validation
status kept explicit.
