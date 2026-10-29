# Architecture documentation

Cross-cutting technical direction. Platform owns user-visible shared behavior; application slices own their specific behavior and technical specializations.

## Reading order

| Document | Read for |
| --- | --- |
| [01-overview.md](01-overview.md) | Architectural goals, boundaries and evidence limits |
| [03-structure-and-stack.md](03-structure-and-stack.md) | Monorepo, selected frontend/build baseline, modules, contracts, hosts and Kafka messaging direction |
| [03-business-roles.md](03-business-roles.md) | Delivered organization-defined roles, additive grants, membership, history and UI |
| [03-identity-and-isolation.md](03-identity-and-isolation.md) | Admission, identity, cookies, credentials, tenancy and resource authorization |
| [03-inference-and-data.md](03-inference-and-data.md) | Inference spending, pseudonymization, revisions, deletion and audit |
| [03-inference-evals-implementation.md](03-inference-evals-implementation.md) | Native MAF criterion agent/review graph, checkpoint recovery proof, Foundry parameters and deterministic/judge eval reports |
| [03-agent-framework-research.md](03-agent-framework-research.md) | Pinned Microsoft API/source evidence for agents, tools, context/history, checkpoints, typed human input, Durable Task hosting and evaluation |
| [03-list-workspaces-research.md](03-list-workspaces-research.md) | Record-list evidence, comparison verdict, shared controls and pending backend query work |
| [03-ui-and-calendar.md](03-ui-and-calendar.md) | Localization contracts, dates and draft/concurrency representation |
| [03-operations.md](03-operations.md) | Hosting, deployment, local development, email and deferred offline archival |
| [03-research-status.md](03-research-status.md) | Shared-project handoffs, delivered suspension addendum and remaining research |
| [03-reuse-evidence.md](03-reuse-evidence.md) | Dated Folio technical lessons and deployment proof limits |
| [03-foundation-implementation.md](03-foundation-implementation.md) | Delivered first slice, source ownership, local setup, CI package bridge, verification and remaining foundation work |
| [03-invitations-implementation.md](03-invitations-implementation.md) | Recipient proof, invitation lifecycle, scoped administration, typed audit, transactional email delivery, acceptance/replay and local identity policy |
| [Personnel implementation](../personnel/03-people-implementation.md) | First tenant-owned business module, explicit grants, profile drafts and separate portal |
| [03-gloaming-readiness.md](03-gloaming-readiness.md) | 26 October source/package readiness review, delivered Access/RLS research, first-slice boundaries and CI package distribution |
| [03-gloaming-consumer-handoff.md](03-gloaming-consumer-handoff.md) | Forwardable first-consumer feedback: package distribution, owner-requested tooling/template defaults and verification expectations |
| [03-messaging-options-research.md](03-messaging-options-research.md) | Supporting Kafka, Service Bus and RabbitMQ comparison: hosting, local fidelity, replay/retention, Share Groups, KRaft, telemetry pipelines and remaining provider/client proof; Kafka is the accepted first choice |
| [03-messaging-cost-research.md](03-messaging-cost-research.md) | Dated broker/streaming budget scenarios, verified Azure rates, managed Kafka/RabbitMQ reference prices, formulas and feature/region/capacity qualifications |

## Ownership and dependencies

This slice has no separate level-2 product specification. [Platform](../platform/index.md) and application documents own business behavior. [Coverage](../coverage.md) tracks review status and remaining work; pending candidates are not accepted ADRs.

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

Each ADR identifies when the decision was recorded and whether its rationale is retrospective or directly agreed. Accepted records describe intended design, with implementation and validation status kept explicit.
