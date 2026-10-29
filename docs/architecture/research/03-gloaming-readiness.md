# Gloaming readiness for initial Umbrine implementation

Assessment date: 26 October 2026. Inspected sibling checkout: `/home/oxface/repos/modulith-foundry`,
now named Gloaming, clean at `7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d`.
Source links use its verified Git remote, `https://github.com/oxface/modulith-foundry`,
and immutable revisions. Umbrine requirements were read from the current working documents;
their untracked state means Umbrine's Git HEAD does not pin them.

## Assessment

**The inspected foundation is sufficient to begin one bounded Umbrine implementation slice.**
The review found no concrete missing reusable mechanism that must be added to Gloaming first.
This combines a source/design review with the scoped fresh package checks below;
it is not proof of a running Umbrine application or its production configuration.

Gloaming supplies independently selected technical capabilities and application guidance.
Its [patterns](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/modular-monolith-patterns/README.md)
and [first-module walkthrough](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/modular-monolith-patterns/first-module.md)
connect native hosts, Contracts, module-owned persistence/migrations, admitted contexts,
ownership guards and transactional accepted-change audit. The example Access module,
identity lifecycle and resource permissions remain consumer-owned source. They are not a
ready-made Umbrine authentication, invitation or authorization module.

## Existing research prerequisites

The two assessments previously awaited in
[research status](03-research-status.md#existing-shared-project-research) were delivered in the
source history, with later bounded implementation evidence:

| Prerequisite | Findings and current evidence | Readiness implication |
| --- | --- | --- |
| Access and resource authorization | The [A1 assessment](https://github.com/oxface/modulith-foundry/blob/bd2adb7dea58de304aa2eb3df3c587c6fe348320/docs/reports/access-authorization-assessment.md) compares native relational predicates with OpenFGA, scoped roles, relationship ownership, revocation and complete queries. Current [Access](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/samples/Wholesale/modules/Access/README.md) supplies sample suspension/reactivation, concurrency and atomic audit; [Sales](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/samples/Wholesale/modules/Sales/README.md) demonstrates module-owned Read/Edit grants and permission predicates before detail/count/page selection. | Research is available for review; no general permission engine is selected. Native module-owned permissions are the research recommendation, not a newly accepted Umbrine engine decision. Role/delegation design, cross-module facts, grants and query/AI/export semantics remain application work. |
| Tenancy and PostgreSQL RLS | The [A2 assessment](https://github.com/oxface/modulith-foundry/blob/bd2adb7dea58de304aa2eb3df3c587c6fe348320/docs/reports/tenant-authorization-assessment.md) analyzes ordering, worker lanes and bypasses. The current [optional RLS contract](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/src/Gloaming.Persistence/Gloaming.Persistence.EntityFrameworkCore.Postgres/README.md) and [provider proofs](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/src/Gloaming.Persistence/tests/PostgresTests/RowSecurityTests.cs) cover transaction-local setup, missing context/transactions, physical connection reuse, rollback, raw/bulk writes and restricted roles. A [separate admitted reply-worker composition](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/samples/Wholesale/Worker/Broker/sales-inbox-rls.md) addresses processing before protected claim SQL. | The earlier absence of RLS mechanisms is superseded. Umbrine still owns policies/table inventory, restricted credentials, migrations and operation-specific worker authority. The bounded samples do not establish application-wide RLS. |

These results answer the research handoffs; adopting their recommendations and proving
Umbrine's chosen composition remain separate work. The historical assessments contain
baseline limitations and proposed follow-ups that later implementations supersede.

## Boundaries that matter for the first slice

- **Authorization ordering:** the [HTTP tenancy contract](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/src/Gloaming.Tenancy/Gloaming.Tenancy.AspNetCore/README.md)
  establishes tenancy after native authorization. The actor adapter can establish actor context
  before native handlers; those handlers cannot assume established tenancy. Perform tenant-aware
  resource checks after admission, with enforcement inside module operations for direct/worker
  callers. Neither context publication nor technical administration grants business permission.
- **Queries and revocation:** the [Sales permission implementation](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/samples/Wholesale/modules/Sales/Sales/DraftOrders/DraftOrderAuthorization.cs)
  intersects grants before materialization. It supplies no general roles/groups, permission-at-commit
  fence or export/AI selection. Fresh admission rejects suspended membership; an already admitted
  operation retains immutable context. Umbrine must choose the needed snapshot/recheck semantics.
- **RLS:** all commands on a selected context, including reads, require a caller-owned transaction.
  `WithRls`/`UseRls` do not deploy policies or certify roles. The mutable tenant setting is trusted
  application input; a credential holder can forge it. Within-tenant permissions, business invariants,
  audit and same-tenant relationships retain their own enforcement. External poolers, failover and
  DbContext pooling have no proof from this composition. See the RLS contract above.
- **Kafka:** [ADR 0007](../adr/0007-kafka-for-messaging-and-event-streaming.md) now has a matching
  [native recipe and independent package consumer](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/modular-monolith-patterns/kafka.md).
  It composes existing inbox/outbox interfaces, retains intake before offset commit and reconciles
  duplicate delivery. It introduces no Kafka library runtime. The checked-in proof covers selected
  process/acknowledgement failures, ownership loss and poison handling, using sequential intake,
  one partition per topic, classic groups and one plaintext broker/controller. Managed TLS/ACLs,
  HA, parallel intake, throughput and production retention/replay remain qualification work.

## Next implementation scope

Follow the [release priority](../../release-scope.md#v1-priorities-and-scope-definition): supporting
foundation, then Hiring, then Growth. Select one actual business operation and its protected read,
with an explicit module/transaction owner. Resolve only the identity, admission, grant and
relationship facts that this slice needs. Self-registration, organization creation, invitation
acceptance/replay, trusted Personnel linking, customer federation and Operator support authority
remain Umbrine implementation/design work under [identity and isolation](../03-identity-and-isolation.md).

Use [foundation acceptance](../../platform/02-foundation-acceptance.md) to prove two-organization
isolation, denial after suspension, separate administration/business authority, permission-filtered
selection and atomic accountable changes. Include actual PostgreSQL rollback and the selected
HTTP/OIDC boundary. Add Kafka, event sourcing or longer-process capabilities when the selected
journey requires them; their absence from an initial path is not a library blocker.

## Package distribution and CI

The local archives are already ordinary NuGet packages. The
[release tooling](https://github.com/oxface/modulith-foundry/blob/7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d/tools/release/README.md)
creates unique completed snapshots with package-source mapping and exact consumer references;
its CI verifies packaging/adoption but does not publish a remotely consumable release.
The existing sibling folder feed is sufficient for local development. An independent CI runner
needs access to the exact adopted archives through a hosted feed or retained build artifacts,
or an explicit pinned-source packing step. The current pack command generates a new version
each time, so packing alone does not recreate an application's already-pinned version.

Recommendation: publish immutable prereleases to an appropriate hosted feed before enabling
independent Umbrine CI, while keeping the local feed for cross-repository development.
Public nuget.org, Azure Artifacts and GitHub Packages are distribution options; public
publication is not required for CI. Feed selection, publication and credentials are not
configured by this review. [Microsoft: feed options](https://learn.microsoft.com/en-us/nuget/hosting-packages/overview),
[source mapping](https://learn.microsoft.com/en-us/nuget/consume-packages/package-source-mapping).

## Verification record

The independent reviewer read repository instructions, patterns, historical assessments,
current contracts and selected implementations/test definitions. Fresh execution then used a
disposable clone of the inspected revision, leaving the sibling checkout untouched:

- Packed all **24 libraries** with the existing `npm --prefix tools/release run pack` command.
  The fresh snapshot is `1.0.0-local.1793051583826.geb410cac`; every archive's `.nuspec`
  records source commit `7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d`. Snapshot suffixes are random;
  the version suffix is not a source revision. The earlier attached feed's latest snapshot,
  `1.0.0-local.1793030458873.gcde8a641`, records `34aa81df4949e16d1428b26020a9310790c962ef`.
- Restored and built three external consumers from the fresh snapshot, each with its own
  initially empty package cache: the retained Core, HttpEstablishment and PersonnelSlice
  examples. Assets and package-source metadata confirmed exact Gloaming versions, the intended
  folder feed and **zero source ProjectReferences**. Builds had zero warnings/errors.
- Executed Core lifecycle checks and the HTTP consumer's **14 requests**, covering native
  scheme selection, actor/authorization/tenant ordering, admission failures and request isolation.
  The PersonnelSlice consumer was compiled; its PostgreSQL behavior was not executed here.
- Executed the compiled architecture suite directly: **86 passed**, zero failures or skips.
  The documented `dotnet test --project tests/ArchitectureTests/ArchitectureTests.csproj
  --no-build --no-restore` invocation also passed all 86 tests.

The environment had SDK **10.0.402** and Node **24.21.0**. This smoke check used locally cached
third-party NuGet archives, disabled network vulnerability auditing and serialized MSBuild in
the disposable checkout. The HTTP check needed loopback networking outside the restricted
socket sandbox. Those are verification-environment adjustments, not Gloaming source fixes.
No full seventeen-profile package verifier, PostgreSQL/RLS process suite, Kafka broker journey,
cloud federation or deployment was rerun. Checked-in proof definitions and older retained
results describe their own scope; they are not fresh execution of the current revision.

This review creates no Umbrine application code and publishes no packages. The staged review
snapshot is preserved.
