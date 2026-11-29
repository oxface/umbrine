# Gloaming package integration

Umbrine consumes the published **Gloaming 0.1.0** packages from nuget.org. The selected roots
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
Gloaming's [compatibility policy](https://github.com/oxface/gloaming/blob/gloaming-v0.1.0/docs/compatibility.md)
and [change notes](https://github.com/oxface/gloaming/blob/gloaming-v0.1.0/eng/release/changes.md)
describe the 0.1.0 baseline. Pre-1.0 minor updates can require consumer changes; CLR assembly
identity is independent of package/product SemVer. No package version alone proves native
checkpoint or business-payload compatibility.

## Package updates

Update exact central package versions and refresh the entire solution's locks together. Review
public interface/dependency changes, EF models/migrations, tenant/save guards, transaction/audit
behavior and native history/checkpoint serialization. Restore from an empty cache when verifying
registry delivery, then repeat locked restore from another empty cache to check the committed
hashes. Ordinary developer restores can use NuGet's normal package cache.

Run module boundaries, restricted-role and rollback integration cases, persisted payload readers,
retained-checkpoint recovery, affected inference/evaluation cases and relevant browser journeys.
Keep original fixtures and migrations; routine upgrades preserve developer data. Add a reviewed
module migration only when the model actually changes.

Native graph IDs, persisted executor/message types, selected history heads and business Apply
stay consumer-owned. The [version guide](03-version-handling.md) inventories current contracts;
the [inference guide](03-inference-evals-implementation.md) owns recovery and execution behavior.
