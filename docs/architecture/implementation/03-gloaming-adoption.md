# Gloaming package adoption

Gloaming owns reusable .NET mechanisms and modular monolith guidance. Umbrine owns business
modules, organization admission, permissions, inference funding, prompts and application effects.
The package interface, including transaction and lifetime obligations, is the integration seam.

## Current distribution

`eng/gloaming.json` and the retained package manifest identify the exact consumed source and
archives. `NuGet.Config` maps `Gloaming.*` to the immutable local feed; dependency locks pin the
resolved package hashes. The [foundation guide](03-foundation-implementation.md#package-distribution-and-ci)
owns current setup. A newer sibling checkout is research material, not the contract of the
already packed version. Read each archive's README and source revision when checking behavior.

## Release transition

Before Umbrine 0.1, publish a selected Gloaming release and adopt its real packages. Gloaming
retains an independent version and release lifecycle; it is not required to share Umbrine's number.

1. Select the Gloaming source revision, package set and hosted feed. Pack and verify a new,
   immutable version upstream, including package-only consumers. Never replace an archive under
   an existing version.
2. Review changes from Umbrine's pinned snapshot, especially tenant/save guards, native MAF
   session/checkpoint contracts, serializer identities and EF mappings. An upstream current
   README alone does not establish compatibility with retained Umbrine checkpoints.
3. Update source mapping, exact package versions and dependency locks together. Keep any feed
   credentials in CI/developer secret stores. Source mapping constrains downloads, so prove
   restore from an initially empty package cache rather than relying on a warm global cache.
   [NuGet source mapping](https://learn.microsoft.com/en-us/nuget/consume-packages/package-source-mapping)
4. Run module dependency checks, migration/model checks, protected read/write and transaction
   rollback integration cases, retained-checkpoint recovery and affected workflows. Verify CI
   restores from the selected feed before removing the corresponding retained-feed setup.
5. Update the adoption manifest and foundation guide to describe the delivered distribution.
   Public-feed publication is not implied by selecting a hosted private feed.

Existing Umbrine migrations and persistent developer data remain intact during ordinary package
adoption. Add reviewed forward migrations when the model changes. Destructive resets require
separate authorization.

## Reuse candidates

These are candidates to assess against Gloaming's current implementation before extraction.
A candidate stays in Umbrine until it has a stable, useful interface and package-only proof.
Do not introduce another adapter solely to make an extraction appear necessary.

| Candidate | Current implementation | Proposed split and evidence required |
| --- | --- | --- |
| Bounded CSV ingestion | `Umbrine.Contracts/BaselineCsv.cs` used by Personnel, structure and Projects imports | Parsing, row limits and malformed-input handling may provide reusable depth. Keep source-key semantics, preview revisions, validation and apply transactions in the owning Umbrine module. Compare native parsing facilities before introducing a package. |
| Native draft/review graph composition | `Umbrine.Inference/Authoring/ReviewedAgentWorkflow.cs` used by several assistants | Generic graph construction may belong with Gloaming's MAF helpers. Preserve executor/port identities and recovery contracts; keep proposals, source authorization and business Apply in Umbrine. Require independent consumer graphs and retained-checkpoint proof. |
| Inference reservation accounting | `Umbrine.Inference/Allowance/InferenceAllowance.cs` and `AllowanceChatClient.cs` | Atomic conservative reservation and provider outcome accounting may provide leverage across products. Keep organization admission, Operator funding, customer opt-out, pricing and UI in Umbrine. Prove concurrent reservations, uncertain failures and cancellation before extracting a mechanism. |

Shared React UI, customer shell and business forms currently belong to the Umbrine workspace.
A .NET package is not their distribution seam. Broader frontend reuse would need its own package
contract and real second consumer.

Tenant selection, EF ownership guards, auditing and native history/checkpoint persistence already
come from Gloaming. Avoid extracting duplicate mechanisms or moving Umbrine authorization into
those libraries. Apply the deletion test: removal should reveal meaningful shared obligations,
not just remove a pass-through name.
