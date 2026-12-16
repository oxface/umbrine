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
| [03-release-rehearsal.md](03-release-rehearsal.md) | Verify release artifacts, deployment, recovery and controlled live assistance |

## Implementation and ownership

The [implementation index](implementation/index.md) routes to setup, agent/evaluation API mechanics,
persistence and browser verification. [Testing and performance](03-testing-and-performance.md)
owns suite purpose, resource attribution and the bounded HTTP baseline and further performance diagnostics.
Application mechanisms stay with [Personnel](../personnel/index.md), [Hiring](../hiring/index.md)
and [Growth](../growth/index.md).
[Delivery status](../coverage.md) distinguishes implemented behavior, pending acceptance and future
scope. Completed coordination and investigation records are retained in Git rather than in docs.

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
- [0010: Separate release identity from persisted compatibility and concurrency](adr/0010-independent-release-and-persistence-versions.md)
- [0011: Bound request-driven inference before module transactions](adr/0011-bound-request-driven-inference-before-transactions.md)
- [0012: Establish a pre-v1 migration baseline](adr/0012-establish-pre-v1-migration-baseline.md)
- [0013: Enforce tenant isolation with PostgreSQL row-level security before v1](adr/0013-row-level-security-for-module-contexts.md)
- [0014: Store customer sessions server-side in Access](adr/0014-server-side-customer-sessions.md)

Each ADR identifies when the decision was recorded and whether its rationale is retrospective
or directly agreed. Accepted records describe intended design, with implementation and validation
status kept explicit.
