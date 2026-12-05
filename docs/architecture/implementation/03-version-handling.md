# Product, package and persisted versions

[ADR 0010](../adr/0010-independent-release-and-persistence-versions.md) separates release identity
from compatibility and concurrency. Product release inputs are independent of deployment.

## Product and build identity

`Version.props` owns the shared product version in its `Version` element. The initial
development version is `0.1.0-dev`. A numbered candidate uses an explicit version such as
`0.1.0-rc.1` in a source commit. Build each candidate from that commit. Gloaming package
versions and private pnpm workspace versions have independent purposes.

Release Please follows Conventional Commits on `main`. Its release PR updates the product
version, changelog and root release manifest. **Update release PR (Release Please)** only proposes
those changes. Merging the PR authorizes publication, but only **Qualify and publish releases**
can create the `v<version>` tag and GitHub Release after proving the exact merge. The optional Actions secret
`RELEASE_PLEASE_TOKEN` is used if configured; otherwise the bot uses the repository token and
GitHub may require workflow approval on the generated PR. Follow the
[release and recovery runbook](../03-release-rehearsal.md#qualify-and-publish-a-numbered-release).

`Directory.Build.props` imports this file for all .NET projects. `VersionPrefix` derives the
numeric file version from `Version`. `AssemblyInformationalVersion` is
`<product-version>+<Git revision>`.
The CLR `AssemblyVersion` stays at its existing `1.0.0.0`: retained native checkpoints include
that assembly-qualified identity. Changing the product version must not rename persisted types.
This identity does not replace explicit checkpoint/payload compatibility checks.
Service defaults use the informational version for OpenTelemetry `service.version`. No custom
version endpoint or authentication change is introduced.

Every portal's Vite configuration uses `eng/build-info.ts` to read the same product version and
Git commit. It emits `dist/build-info.json` with `version`, `revision` and `informationalVersion`,
and includes version/revision meta tags in the HTML. Metadata contains no paths, credentials or
environment-variable inventory. Nx build inputs include the version file and source identity,
so a cached build cannot reuse another commit's stamped metadata. Builds require a Git checkout.
Uncommitted development builds identify their base commit, not an immutable release.

```bash
pnpm version:check
pnpm test:version
pnpm release:check
```

The first command validates and prints build identity. Tests compare the portal reader with the
SDK's actual metadata for customer, Operator, Worker and Migrator projects and cover candidate
and stable version selection. `release:check` requires a clean committed checkout and a stable
or numbered rc product version. It refuses the development version by design. It does not run
release tests, create tags, publish packages or deploy. Central NuGet versions and project locks
own package selection; native locked restore enforces them. Gloaming package upgrades use the
[consumer verification procedure](03-gloaming-adoption.md).

## Persisted compatibility inventory

The database `WorkflowVersion` identifies the checkpoint contract. Hiring's `CheckpointVersion`
and Growth's `Version` constants below are existing recovery identities, independent of product
and package versions. Preserve graph/agent/executor/port names, state keys and serialized types
during package upgrades or consumer refactoring. Do not rename them merely to match a release number.

| Workflow | Current checkpoint contract |
| --- | --- |
| Hiring Criterion | `criterion-authoring-v9` |
| Hiring Opening type | `opening-type-authoring-v5` |
| Hiring Opening | `opening-authoring-v6` |
| Hiring Opening blueprint | `opening-blueprint-authoring-v1` |
| Hiring interview content | `interview-content-authoring-v5` |
| Hiring bulk interview content | `interview-content-batch-v3` |
| Hiring candidate brief | `candidate-brief-authoring-v3` |
| Hiring interview preparation | `interview-preparation-authoring-v1` |
| Hiring interview report | `interview-report-authoring-v1` |
| Growth planning | `growth-planning-v1` |
| Growth job profile | `growth-job-profile-v1` |
| Growth skill tags | `growth-skill-tags-v1` |
| Growth objective assistance | `growth-objective-assistance-v1` |
| Growth Performance review | `growth-performance-review-v2` |

Hiring's execution revision records checkpoint identity, compatible implementation revision and
participating prompt versions. It does not gate recovery. Growth checks its stored contract before
native resume. Domain validation and optimistic concurrency still apply when adopting proposals.
Transcript payload readers enforce their own type/schema versions. PostgreSQL integration cases
cover admission and transactions; retained Criterion, bulk-content and Growth objective-assistance
fixtures cover native restore/accept/refine and Growth discard without rewriting their baselines.
Extend retained evidence before adopting
a changed persisted executor/serializer or a different graph family.

Unsupported pending contracts must not be admitted by relaxing string checks or editing opaque
native checkpoint JSON. Current pre-v1 code has no general old-builder compatibility layer.
Fresh-run/discard behavior and retained-history limits are owned by each feature. Future breaking
changes require an explicit feature decision and proof before introducing compatibility machinery.
The [inference guide](03-inference-evals-implementation.md#checkpoint-compatibility-and-execution-revisions)
owns the detailed existing recovery/provenance behavior.

Module-owned EF migrations, audit/transcript schema versions and entity `ExpectedVersion` values
remain independent. A release suffix change neither creates a migration nor resets an entity's
concurrency token. Existing developer data is preserved during ordinary version/package adoption.
