---
status: accepted
recorded: 2026-10-15
record_type: retrospective
---
# Start with shared tables and tenant discriminators

Use shared database tables with trusted tenant context and tenant discriminators. Database-per-customer and mixed shared/dedicated placement are deferred. PostgreSQL RLS was a research candidate when this was recorded; [ADR 0013](0013-row-level-security-for-module-contexts.md) accepts it for the tenant-owned module contexts before v1.

**Rationale: documented in the existing discussion notes.** Operating a fleet of customer databases and migrations would add substantial early complexity. Shared tables still require ownership-aware writes, same-tenant relationships and worker isolation.

Current design: [tenant isolation](../03-identity-and-isolation.md#tenant-isolation).
