# Shared-project and Folio reuse evidence

This is scoped technical reference, not a second product contract. Library contracts remain owned by Gloaming, and Folio behavior by its source documents. The earlier cleanup did not revalidate these sources or tests. The separate [26 October Gloaming readiness review](03-gloaming-readiness.md) records newer library/package checks; Folio evidence below retains its own dates and limits.

## Folio implementation lessons

The [Folio integration source](../../hiring/03-folio-integration.md#source-and-status) was read on 14 October 2026 at the pinned revision. Its observations include:

- Workspace authorization and isolation, immutable revisions, coherent saves and conflict recovery are reusable patterns. Folio uses scoped query filters and tenant-qualified relational constraints, with explicit limitations around attached writes and arbitrary SQL. Umbrine now has a shared-table starting direction; its RLS and enforcement proof remain pending.
- Folio records business changes and audit metadata in the same transaction. Actor, action, time, revisions and changed field names are retained without copying private business values into the audit log.
- Funded inference uses explicit Workspace approval, installation ceilings, conservative reservations, immutable reviewed model prices and worker fencing. Those controls are useful references; SaaS billing and customer entitlements remain new product decisions.
- The shared shadcn Base UI library, server modules and separate customer and Operator portals provide implementation references. Umbrine has since separated Employee and Operator audiences and selected a distinct Operator host; detailed authority/support mechanics remain open.
- Local, E2E and evaluation compositions are independent and use self-owned test data. Local Aspire uses Keycloak, PostgreSQL, Redis, Azurite and Mailpit without Azure credentials. Real inference has its own provider and funding prerequisites.

Read [architecture](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/architecture.md), [accepted trade-offs](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/decisions.md), [development](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/development.md) and [testing](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/conventions/testing.md) when choosing what to reuse. Folio's implementation conventions are reference material for this project, rather than automatic Umbrine repository rules.

Folio's private candidate documents, credentials, captures and deployment state remain outside the product repository. Reuse needs explicit dependencies rather than copying its conventions wholesale.

## Hosting evidence

The disposable ACA trial established basic native routing, managed-identity SQL and migration ordering, and basic customer and Operator access. Its [assessment](https://github.com/oxface/folio/blob/79935d14b324e5d875fee77de4cc5d788438f2ac/docs/history/azure-minimal-installation-assessment-2026-10-10.md) distinguishes those observations from unverified long-lived authentication, renewal, recovery and funded-generation paths.

The later retained installation stopped after hosting preparation. Its Preview failed at Azure OIDC login because the trusted subject did not match the issued GitHub subject; resource comparison and migration execution were not reached. A future Umbrine deployment should validate its actual identity settings and token exchange. The retained AppHosts are useful reference code, and generated provisioning names remain coupled to Folio's pinned Aspire SDK.

These trial results are historical Folio observations, not proof of Umbrine's identity configuration, worker competition, long-lived sessions, recovery or funded-inference paths. Cloud proof and later module extraction remain Umbrine design/validation work.

## Remaining adoption work

Select UI components, audit/revision mechanisms, inference contracts and self-owned test fixtures with clear ownership. [Audit inspection](../03-inference-and-data.md#business-audit), [identity/tenancy inspection](../03-identity-and-isolation.md) and [research status](03-research-status.md) hold current directions and their limits. No new shared abstraction is authorized merely because Folio implemented a similar feature.
