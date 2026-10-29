---
status: accepted
recorded: 2026-10-24
---
# Prefer Kafka for messaging and event streaming

Kafka is the first choice for all message-broker and event-streaming activities in Umbrine. This is an accepted starting direction wherever those transports are needed, with managed hosting intended for production. The managed provider, production tier and client/middleware remain open.

**Rationale: explicitly agreed on 24 October 2026.** Hands-on learning is a primary objective: partitions, consumer groups, offsets, failure recovery and replay are useful knowledge for the founder's SWE, technical-lead and architecture work. Kafka also provides retained event streams that future consumers can read independently. All considered brokers have usable local development paths, so local tooling alone is not the deciding factor.

The [cost research](../research/03-messaging-cost-research.md) identifies a potentially inexpensive managed entry through Confluent Basic, subject to actual topology, limits and regional pricing. Confluent remains a provider candidate. Service Bus Standard offers simpler operational messaging; managed RabbitMQ offers established queue semantics. Their benefits were considered, while learning and the retained-stream model favor Kafka.

## Consequences and open choices

Consumer failure handling, duplicate-safe effects, ordering, scheduling and database/publication coordination need deliberate integration. Ordinary consumer groups are a viable starting path; Share Groups are an optional capability requiring their own provider/client proof. Retention periods and bootstrap/replay contracts remain open. Choosing Kafka does not make its log the business audit store or select event sourcing for every aggregate.

Current direction: [messaging and event streaming](../03-structure-and-stack.md#messaging-and-event-streaming). The [options research](../research/03-messaging-options-research.md) retains the supporting comparison and evidence limits. This decision records the transport preference, not a completed implementation or deployment validation.
