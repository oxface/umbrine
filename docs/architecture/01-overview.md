# Architecture overview

Umbrine's starting direction is a SaaS modular monolith consuming selected Gloaming libraries and its modular monolith application patterns. Applications organize user experiences; business modules own rules and data; hosts adapt and expose the intended operations. Those boundaries do not have to coincide with deployment or commercial packaging.

## Architectural goals

- Keep business ownership explicit even when several applications present the same records.
- Use the product as a real consumer of the shared infrastructure projects while preserving their independent lifecycles.
- Begin with a manageable shared deployment/data topology and assess scaling or extraction from concrete needs.
- Keep authentication, organization admission, resource authorization, capability availability and inference funding distinct.
- Preserve historical business meaning, human decisions and useful provenance.

## Evidence and limits

The [first foundation implementation](implementation/03-foundation-implementation.md) records the delivered operations, setup and verification limits. Technical documents otherwise distinguish agreed starting arrangements, working proposals, candidates and pending research. The [26 October Gloaming readiness review](research/03-gloaming-readiness.md) records source/package checks and their limits. Earlier Foundry/Gloaming/Folio observations retain their own dates and proof boundaries; library checks do not establish Umbrine application guarantees.

The [architecture index](index.md) routes to technical topics and ADRs. ADRs explain consequential decisions; current technical documents describe the intended arrangement and its unresolved details. [Platform](../platform/01-overview.md) owns shared product behavior.
