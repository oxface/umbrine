---
status: accepted
recorded: 2026-10-15
record_type: retrospective
---
# Begin with a modular monolith and independent shared projects

Build Umbrine as a .NET SaaS modular monolith consuming modulith-foundry and selected Gloaming libraries. Those shared projects retain independent lifecycles. Service extraction is a later validation direction, and self-hosting is not an initial commitment.

**Rationale: documented in the existing discussion notes.** Umbrine should deliver useful company workflows while giving the shared infrastructure projects a real consumer. The notes preserve scaling options through workers/replicas and busy-module persistence before service extraction.

Current design: [application and delivery shape](../03-structure-and-stack.md#application-and-delivery-shape).
