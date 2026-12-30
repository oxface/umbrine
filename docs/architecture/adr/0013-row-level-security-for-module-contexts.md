---
status: accepted
recorded: 2026-12-09
---
# Enforce tenant isolation with PostgreSQL row-level security before v1

Add PostgreSQL row-level security (RLS) to every tenant-owned module context before v1:
Personnel (including Probation), Growth, Hiring, Handbook, Projects and Time Reporting. It sits
beneath, and does not replace, Gloaming's ownership filters and tracked-write checks. The
maintainer chose this over deferring RLS until after v1 or covering only Personnel, Growth and
Hiring first. The largest cost is wrapping read paths in transactions, not writing policies.
Enforcement is **accepted but not yet implemented**; it waits on the Gloaming releases below.

## Scope

- **Selected tables.** About 179: every `uuid "OrganizationId"` table in the six contexts (167)
  plus the Gloaming text-keyed rows in each (`history.tenant_key`; Growth and Hiring also
  `agent_checkpoints`, `agent_history` and `conversation_entries` by `PartitionKey`).
- **One setting.** `umbrine.organization_id` serves every context. Its value is the Gloaming tenant
  string, the organization Guid in `D` format. Gloaming allows one setting per context and the
  cross-context absence write needs them to match. Uuid columns compare against
  `NULLIF(current_setting('umbrine.organization_id', true), '')::uuid`; text columns compare as text.
- **Access stays without policies.** It is the pre-admission registry. `accounts` and
  `external_identities` have no tenant column, daily write usage mixes subjects, and the outbox
  relay and reminder scan read across organizations under explicit predicates.
- **Inference stays without policies.** `Scope` mixes the installation-wide row with
  organization rows, and one reservation transaction touches both. Operator administration
  crosses organizations. A policy would need an installation carve-out plus a system lane.

No runtime path needs a `BYPASSRLS` lane. Reminder delivery already initializes tenancy per
organization, and the Operator's support-page read is a `SECURITY DEFINER` function owned by the
setup login. A first-class tenantless lane (Gloaming G5) is therefore not a dependency.

## Dependencies and failure behavior

When this was decided, Gloaming 0.3.0 could not select any Umbrine table. Gloaming 0.4.0 can: its row
security accepts `Guid` ownership on `uuid` columns, and its documentation also describes an opt-in
connection scope for reads and the adoption of a same-tenant transaction. Whether these meet the needs
below is not verified yet ([#188](https://github.com/oxface/umbrine/issues/188)). The needs, as
recorded against 0.3.0:

- **G1.** Ownership on native `Guid`/`uuid`. Gloaming accepts only `string` ownership on
  `text`/`varchar`, and its policy helper emits `COLLATE "C"`, which `uuid` rejects.
- **G3.** Reads without a transaction at every call site, either connection-scoped setup or a
  join-or-begin helper. Gloaming requires a transaction the context itself began for every
  command, and about 441 of 605 module entrypoints read without one.
- **G4.** Adopting a same-tenant transaction across selected contexts, for
  `AbsenceReportingWriter`, which records a Time Reporting reconciliation atomically on the
  Personnel absence transaction.

G2 (policy scaffolding and verifier) reduces work and risk but does not block. Which G3 variant
ships decides the shape of the read changes, so the adoption card follows the Gloaming release.

Enforcement fails closed. Gloaming rejects a command without a context-begun transaction or an
operation tenant. With the setting absent or empty, the planned policies compare to `NULL`, so
reads return no rows and writes fail `WITH CHECK`. A missed read path therefore returns an error
rather than another organization's rows.

## Interim rules

Until the adoption lands, new code stays compatible with it. These are enforced by
`RowLevelSecurityReadinessTests` and listed in the
[coding conventions](../03-coding-conventions.md#tenant-isolation-readiness):

- no new `UseTransaction` or `UseTransactionAsync`;
- no module `DbContext` or `DbContextOptions` built by hand outside dependency injection and
  design-time factories;
- no `IgnoreQueryFilters`;
- new raw SQL on module tables filters by organization and runs inside its own context's
  transaction.

The hand-built context check is lexical too: it matches `new <Module>DbContext(` and
`DbContextOptionsBuilder<<Module>DbContext>` across `src/`, with or without a namespace or
`global::` qualifier. Target-typed `new(...)`, `using` aliases and reflection are not detected.

`AbsenceReportingWriter` is the one allow-listed adoption and hand-built context. Gloaming G4
replaces it; the allow-list entry is removed then, and a stale entry fails the test.

## Evidence and consequences

- **Audit rows with a null `tenant_key`.** A text policy would hide them. Gloaming's audit entry
  takes a nullable tenant key, but all 20 `AuditEntry` constructions in the six module contexts
  pass `tenantKey:`, and the module `history` query filters already require a tenant, so no module
  context writes a tenantless row. The readiness test keeps it that way: it fails when a module
  `AuditEntry` omits `tenantKey:` or passes a literal `null` or `default`. It is a lexical check,
  so a nullable value passed through a variable still needs review. Only Access and
  Inference can stage an entry without a tenant (registry and installation-wide rows), and
  neither has policies.
- **Tests.** Fixtures that read stored rows with raw SQL on the customer login use the setup login
  instead, so they prove the stored state whatever the policy shows. Tests resolve module
  contexts from dependency injection. The two Inference tests that build
  `InferenceUsageDbContext` from raw options may stay while Inference has no policies.
- **Deployment.** The setup login that owns the tables bypasses RLS today; a future
  non-superuser owner would need `FORCE` handling and a `SECURITY DEFINER` function that sets
  the tenant itself. Deployment is deferred, so this is a note for that work.

Current design: [tenant isolation](../03-identity-and-isolation.md#tenant-isolation).
