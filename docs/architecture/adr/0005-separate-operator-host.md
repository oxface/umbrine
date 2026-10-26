---
status: accepted
recorded: 2026-10-15
record_type: retrospective
---
# Separate the Operator host and authentication

Use a distinct ASP.NET host, app registration, workforce identity and administrative endpoint surface for Operator, reusing appropriate module services. Customer accounts do not acquire Operator authority.

**Rationale: confirmed during coverage review on 16 October 2026.** A clearer staff-authentication and administrative-endpoint boundary justifies the additional hosting and identity configuration.

Current design: [Operator and support architecture](../03-identity-and-isolation.md#operator-and-support).

Separate hosting does not grant private customer-content access; customer-authorized support remains a separately designed product mechanism.
