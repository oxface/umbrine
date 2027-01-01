# Gloaming package integration

Umbrine consumes the published **Gloaming 0.4.0** packages from nuget.org. The selected roots
are pinned in `Directory.Packages.props`; project NuGet locks own the resolved versions and
package content hashes. The [foundation guide](03-foundation-implementation.md#package-distribution-and-ci)
owns setup and CI restore commands.

## Ownership

Gloaming owns actor/tenant mechanisms, protected persistence, audit, durable delivery, native
agent history/checkpoint storage and evaluation execution. Umbrine owns organization admission,
permissions, funding, prompts, agent configuration, native graph composition and business Apply.
`Umbrine.Inference/Authoring/ReviewedAgentWorkflow.cs` remains consumer code shared by Hiring
and Growth. Its executor/message identities are part of Umbrine's saved workflow contracts.

Use each selected package's README and source metadata when assessing its guarantees.
Gloaming's [compatibility policy](https://github.com/oxface/gloaming/blob/gloaming-v0.4.0/docs/compatibility.md)
and [changelog](https://github.com/oxface/gloaming/blob/gloaming-v0.4.0/CHANGELOG.md)
describe the selected release. Pre-1.0 minor updates can require consumer changes; CLR assembly
identity is independent of package/product SemVer. Before 1.0 neither Gloaming nor Umbrine
promises to read data stored by an earlier version (maintainer decision 8): a package update
carries no retained-data fixtures, converters or readers.

Gloaming has admission limits that Umbrine's workflows must stay within. A native agent checkpoint
nested deeper than 64 JSON containers is rejected before saving. An inbox or outbox store checks the
UTF-8 text of a payload as it was supplied, before it writes, and rejects more than 1 MiB. Reading a
message for dispatch does not check the size again. One history snapshot and one checkpoint are
limited to 8 MiB each. These sizes are Gloaming's defaults, which Umbrine does not change. Umbrine's only outbox message carries an invitation
id and a protected email address, far below that size. Gloaming's outbox failure policy offers
`RetryAfter` and `DeadLetter` only; there is no separate defer result, so the invitation
publisher still signals a suspended organization by throwing `InvitationDeliveryWithheldException`,
which `InvitationDeliveryFailurePolicy` maps to a capped `RetryAfter` with the
`organization-suspended` code. The dispatcher still counts each such deferral in the message's
failure counters; Umbrine distinguishes it by code and never dead-letters it.

## Agent guidance

`.agents/skills/modular-monolith-patterns/` is a copy of the `modular-monolith-patterns` folder of
Gloaming's release tag, with its links pointed at that tag. This is repository-local agent
guidance; Umbrine's instructions and decisions take precedence over the distributed defaults.

To update it, delete the folder and install it again from the tag of the selected Gloaming
version, with the commands in the folder's `README.md`. Keep local guidance in Umbrine's own
instructions and documentation. Reload agent skill discovery when needed.

## Package updates

Update exact central package versions and refresh the entire solution's locks together. Review
public interface/dependency changes, EF models/migrations, tenant/save guards, transaction/audit
behavior and native history/checkpoint serialization. Restore from an empty cache when verifying
registry delivery, then repeat locked restore from another empty cache to check the committed
hashes. Ordinary developer restores can use NuGet's normal package cache.

Run module boundaries, restricted-role and rollback integration cases, payload-reader
malformed-input cases, affected inference/evaluation cases and relevant browser journeys.
Add a reviewed module migration only when the model actually changes.

`access.outbox_messages` is the exception. Gloaming's SQL text creates it, copied into an Access
migration, and the EF model does not contain it, so EF never reports a pending change for it. When
a Gloaming release changes this table, write the migration by hand from the release's upgrade page.
`AccessDelivery_StorageVerification_FindsNoDifferenceInOutboxTable` fails until then. That
verification does not see grants: a migration that drops the table drops them too, and the migrator
grants them again when it runs with the role passwords.

Row-level security comes from `Gloaming.Tenancy.EntityFrameworkCore.Postgres`. Each context of
Handbook, Personnel, Projects and Time Reporting selects its tables in the model and is registered with
`AddPostgresTenantRls<TContext>(RlsScope.TransactionOrConnection)`. Each `*DatabaseSetup` deploys the
policies after its migrations, and the migrator verifies them with the customer login. Growth and Hiring
follow with [#188](https://github.com/oxface/umbrine/issues/188). `HasRls` changes no schema, so it needs
no migration: the next scaffolded migration of a context adds the `Gloaming:PostgresTenantRls…`
annotations to its snapshot. When a Gloaming release changes the policy text, the next run of the
migrator replaces the policies. See
[ADR 0013](../adr/0013-row-level-security-for-module-contexts.md#mechanism) for the decision.

Every registration of a context also registers the save guards that its model needs
(`AddAuditSaveGuard`, `AddTenantOwnershipSaveGuard`, `AddPartitionedRecordsSaveGuard`). A context
without any registered guard saves unchecked and reports nothing. `SaveGuardTests` checks the
registrations of the customer, Operator and worker hosts; extend it with a new context or host.

Native graph IDs, persisted executor/message types, selected history heads and business Apply
stay consumer-owned. The [version guide](03-version-handling.md) inventories current contracts;
the [inference guide](03-inference-evals-implementation.md) owns recovery and execution behavior.

## Future reuse candidates

Keep a candidate in Umbrine until a second consumer demonstrates useful depth behind its
interface. A new adapter introduced only to justify extraction is not evidence of reuse.

| Candidate | Existing use and proposed ownership |
| --- | --- |
| Bounded CSV ingestion | `Umbrine.Contracts/BaselineCsv.cs` supports Personnel, structure and Projects imports. Parsing, row limits and malformed-input handling may be reusable; source-key meaning, preview versions, business validation and apply transactions remain module-owned. Compare native parsing facilities first. |
| Reviewed native agent graphs | `Umbrine.Inference/Authoring/ReviewedAgentWorkflow.cs` supports Hiring and Growth. Generic native graph composition may fit Gloaming's workflow helpers after independent consumer proof. Preserve executor/port identities; proposals, source authorization and business Apply remain Umbrine-owned. |
| Inference reservation accounting | `InferenceAllowance.cs` and `AllowanceChatClient.cs` conservatively reserve each provider call. Atomic reservation and uncertain-outcome accounting may provide leverage across products. Organization admission, Operator grants, customer opt-out, pricing and presentation remain Umbrine policy. Require concurrent-reservation, cancellation and failure proofs. |

Actor/tenant context, EF ownership guards, auditing and native history/checkpoint persistence
already come from Gloaming. Shared React controls, forms and the customer shell belong to the
frontend workspace; broader reuse needs a separate frontend package interface and consumer.
HTTP concurrency admission uses native ASP.NET Core facilities in the host; it needs no additional
Gloaming mechanism.
