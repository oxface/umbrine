---
status: accepted
recorded: 2026-10-15
record_type: retrospective
---
# Target Azure Container Apps through Aspire

Use Azure Container Apps as the initial deployment target and the Aspire AppHost/publish/deploy path as the intended mechanism. AKS requires a demonstrated need beyond ordinary replica or worker scaling.

**Rationale: confirmed during coverage review on 16 October 2026.** Keep early operations simple while retaining hosted-worker and replica-scaling options. A demonstrated need beyond those options should justify adopting AKS.

Current design: [hosting and development](../03-operations.md).

Local trial evidence does not prove production deployment readiness. Identity, migration compatibility, shared keys and competing workers require their own validation.
