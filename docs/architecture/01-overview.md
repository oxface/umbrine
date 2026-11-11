# Architecture overview

Umbrine's starting direction is a SaaS modular monolith consuming selected Gloaming libraries and its modular monolith application patterns. Applications organize user experiences; business modules own rules and data; hosts adapt and expose the intended operations. Those boundaries do not have to coincide with deployment or commercial packaging.

## Architectural goals

- Keep business ownership explicit even when several applications present the same records.
- Use the product as a real consumer of the shared infrastructure projects while preserving their independent lifecycles.
- Begin with a manageable shared deployment/data topology and assess scaling or extraction from concrete needs.
- Keep authentication, organization admission, resource authorization, capability availability and inference funding distinct.
- Preserve historical business meaning, human decisions and useful provenance.

## Implementation and limits

The [foundation guide](implementation/03-foundation-implementation.md) describes delivered hosts,
module setup, security, package distribution and commands. [Delivery status](../coverage.md) owns
implemented versus future scope. Local tests and dependency-package guarantees do not establish
production Azure/Entra readiness or customer capacity. [Testing and performance](03-testing-and-performance.md)
separates consumer proof, resource measurement and bounded HTTP load checks.

The [architecture index](index.md) routes to current technical topics and ADRs.
[Platform](../platform/01-overview.md) owns shared product behavior.
