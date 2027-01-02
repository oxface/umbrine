---
status: accepted
recorded: 2026-12-09
---
# Enforce tenant isolation with PostgreSQL row-level security before v1

Add PostgreSQL row-level security (RLS) to every tenant-owned module context before v1:
Personnel (including Probation), Growth, Hiring, Handbook, Projects and Time Reporting. It sits
beneath, and does not replace, Gloaming's ownership filters and tracked-write checks. The
maintainer chose this over deferring RLS until after v1 or covering only Personnel, Growth and
Hiring first.

## Implementation state

Enforcement is **partly implemented**. [#188](https://github.com/oxface/umbrine/issues/188) adopts
it in two pull requests:

1. Handbook, Personnel (including Probation), Projects and Time Reporting, 47 tables: **enforced**.
2. Growth and Hiring, 132 tables: **not yet enforced**. Until then only the EF filters and save
   guards keep organizations apart there.

The integration tests check the enforced schemas against the PostgreSQL catalog. Their list of
schemas is `ProtectedSchemas` in `RowLevelSecurityTests`, which the second pull request completes.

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

## Mechanism

Gloaming 0.4.0 delivers what this decision waited for, in the package
`Gloaming.Tenancy.EntityFrameworkCore.Postgres`:

- **`Guid` ownership on `uuid` columns** (G1). The policy casts the setting and not the column, so it
  can use the `uuid` index.
- **Policies from the model** (G2). `HasRls()` and `HasRlsPolicy(…)` select the tables. Migrations
  contain no policies: after the migrations of a module, the migrator deploys them with
  `TenantRls.ApplyAsync`.
- **Reads without a transaction** (G3), through connection scope, described below. No read path
  changed.
- **Adoption of a same-tenant transaction** (G4), for `AbsenceReportingWriter`, which records a Time
  Reporting reconciliation atomically on the Personnel absence transaction. It takes its context from
  the registered factory and joins with EF's `UseTransaction`. Gloaming refuses a transaction of
  another organization, and one that no protected context began.

**Connection scope.** Every selected context is registered with `RlsScope.TransactionOrConnection`.
Gloaming sets the organization when EF opens a connection, and again in each transaction. It costs
one round trip for each. Every save needs a transaction that its context began or adopted.

**No transaction or statement pooler** may stand between the application and the database, such as
PgBouncer in those modes. Connection scope keeps the organization in the PostgreSQL session. Such a
pooler hands the same session to other clients, which would then work as that organization, and
Gloaming cannot detect it. Npgsql's own pool is safe: it resets a session before the next use, and
Gloaming refuses a value that is still there. A deployment that needs a transaction or statement
pooler must first switch to transaction scope. There every command needs a transaction: reads, and also
bulk statements that run without one today, such as `WorkflowNotificationReceipts.CompleteEmailAsync`.

Enforcement fails closed. Without an organization, Gloaming refuses the command before it reaches the
database. With the setting absent or empty, the policies compare to `NULL`, so reads return no rows
and writes are refused. A save path without a transaction fails with an error. None of these returns
another organization's rows.

**Verification.** The migrator deploys the policies of each protected module. Then it connects as
`umbrine_customer` and compares the policies with the models. It also checks that this login holds none
of the rights that get around the policies, such as `BYPASSRLS`, ownership or `TRUNCATE`. It does not
check ordinary grants or membership in a role without those rights; [operations](../03-operations.md#database-connections-and-poolers)
lists what it covers. A failed check fails the migrator, and the server does not start after a failed
migrator. When no customer password is configured, the migrator skips the check and says so.

The integration tests make the same check and prove the isolation with raw SQL. In the protected
schemas they also refuse views without `security_invoker`, and materialized views and
`SECURITY DEFINER` functions that the customer login may use, because these read past the policies. The
server does not verify at its start; reconsider that with the deployment work.

## Source rules

`RowLevelSecurityReadinessTests` enforces these rules, which the
[coding conventions](../03-coding-conventions.md#tenant-isolation-readiness) list with the rules for
new tables and saves:

- no `UseTransaction` or `UseTransactionAsync` outside `AbsenceReportingWriter`. One transaction across
  two modules couples them, so no second case is planned;
- no module `DbContext` or `DbContextOptions` built by hand outside dependency injection and
  design-time factories;
- no `IgnoreQueryFilters`.

The hand-built context check is lexical: it matches `new <Module>DbContext(` and
`DbContextOptionsBuilder<<Module>DbContext>` across `src/`, with or without a namespace or
`global::` qualifier. Target-typed `new(...)`, `using` aliases and reflection are not detected.

## Evidence and consequences

- **Audit rows with a null `tenant_key`.** A text policy hides them. Gloaming's audit entry
  takes a nullable tenant key, but all 20 `AuditEntry` constructions in the six module contexts
  pass `tenantKey:`, and the module `history` query filters already require a tenant, so no module
  context writes a tenantless row. The readiness test keeps it that way: it fails when a module
  `AuditEntry` omits `tenantKey:` or passes a literal `null` or `default`. It is a lexical check,
  so a nullable value passed through a variable still needs review. Only Access and
  Inference can stage an entry without a tenant (registry and installation-wide rows), and
  neither has policies.
- **Grants.** They did not change. The customer login has no `BYPASSRLS` and owns no table.
- **Migrations.** A migration that drops or retypes a policy column must first drop the policy.
- **Tests.** Fixtures that read stored rows with raw SQL on the customer login use the setup login
  instead, so they prove the stored state whatever the policy shows. Tests resolve module
  contexts from dependency injection. The two Inference tests that build
  `InferenceUsageDbContext` from raw options may stay while Inference has no policies.
- **Deployment.** The setup login that owns the tables bypasses RLS today; a future
  non-superuser owner would need `FORCE` handling and a `SECURITY DEFINER` function that sets
  the tenant itself. Deployment is deferred, so this is a note for that work.

Current design: [tenant isolation](../03-identity-and-isolation.md#tenant-isolation).
