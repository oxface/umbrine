# Tenant ownership with native EF JSON complex values

Prepared 1 November 2026. Implemented on `fix/tenant-json-complex-values`, created without
tracking from freshly fetched `origin/main` at `9ea41deb47abe5baba17a45df1a69a70877eaf9d`.
Changes remain unstaged and uncommitted for owner review. No Umbrine source, schema, database
or developer data was changed.

## Outcome and cause

A minimal model-only regression reproduced the exact reported `TenantOwnershipException`:
`Ownership requires an ordinary, unshared single-table entity.` It failed before a database
connection was opened. Even a single scalar JSON complex value was sufficient to trigger it.

The base ownership validator rejected all complex properties. Its optional PostgreSQL RLS
adapter had an independent copy of that restriction. Both now reject a top-level complex
property only when its native `ComplexType.IsMappedToJson()` is false. EF supplies JSON
container inheritance for nested values. The owning entity remains an ordinary single-table
entity; JSON values introduce no independent entity/table ownership.

All other metadata conditions remain intact: views, inheritance, owned entities, shared tables,
entity splitting, non-JSON complex values and mixed JSON/inline complex shapes stay excluded.
Late-added unsupported values are rejected at tracked-write validation. Required filters,
native ownership concurrency, immutable tenant keys and tracked-save logic are unchanged.
No new public interface or reusable mechanism was introduced; this extends the existing
ownership/RLS mechanism's verified mapping compatibility.

Review the two library changes:

- [TenantOwnershipMetadata.cs](/home/oxface/repos/modulith-foundry/src/Gloaming.Persistence/Gloaming.Persistence.EntityFrameworkCore/TenantOwnershipMetadata.cs)
- [TenantRowSecurityExtensions.cs](/home/oxface/repos/modulith-foundry/src/Gloaming.Persistence/Gloaming.Persistence.EntityFrameworkCore.Postgres/TenantRowSecurityExtensions.cs)

The [package contract](/home/oxface/repos/modulith-foundry/src/Gloaming.Persistence/Gloaming.Persistence.EntityFrameworkCore/README.md#native-json-value-setup-and-compatibility)
and [independent consumer](/home/oxface/repos/modulith-foundry/src/Gloaming.Persistence/tests/Fixtures/JsonOwnership/README.md)
describe setup and native compatibility limits. The three touched test projects explicitly
select their native MTP runner so the documented CI command discovers/runs their proofs.

## Newly delivered local packages

Version: **`1.0.0-local.1793486474919.gc4525b63`**.

Delivery directory:
`/home/oxface/repos/modulith-foundry/.artifacts/package-adoption/1.0.0-local.1793486474919.gc4525b63`

- `feed/`: the exact 29 Gloaming archives, including repaired
  `Gloaming.Persistence.EntityFrameworkCore` and `Gloaming.Persistence.EntityFrameworkCore.Postgres`.
- `manifest.json`: archive hashes/dependencies, source baseline/fingerprint and consumer paths.
- `json-ownership-consumer/`: standalone source/entrypoint, exact package references, source-mapped
  NuGet configuration and dependency lock. It imports no Gloaming source projects or Umbrine DTOs.
- `source/` and `source.json`: exact package-time source and per-file hashes.
- `evidence/`: successful package logs/manifest, regression/build/check results and the small
  diagnostic native-EF comparison (kept as diagnostic evidence, not shipped library code).

Source baseline is `9ea41deb47abe5baba17a45df1a69a70877eaf9d` plus this uncommitted fix.
The exact source SHA256 is
**`c118f4af1c1e67e22dfb4bec5b20cfe690f7b6eef8405d915a42f6859dbdfbf9`**, over 1249 files.
HEAD alone does not contain the fix. No new delivery commit is claimed or authorized.

Map `Gloaming.*` to the retained `feed/`, keep nuget.org for third-party dependencies, and pin
selected Gloaming roots together to `[1.0.0-local.1793486474919.gc4525b63]`. Retain exact archives
and locks; copy the feed artifact for another machine/runner and adjust its local source path.
Do not repack under this version. A hosted NuGet service is unnecessary. The prior delivery's
29 archive hashes were checked against its manifest and are unchanged.

To rerun the retained consumer, supply `GLOAMING_PACKAGE_TEST_CONNECTION_STRING` for a disposable
PostgreSQL provisioning server. It creates/drops its own random database. In a copy of the
retained consumer directory, choose an initially empty cache:

```sh
NUGET_PACKAGES=/absolute/path/to/empty-cache dotnet restore Consumer.csproj --locked-mode --configfile NuGet.Config --no-http-cache
NUGET_PACKAGES=/absolute/path/to/empty-cache dotnet run --project Consumer.csproj --configuration Release --no-restore
```

## Native CLR compatibility findings

Verified with EF 10.0.13, Npgsql provider 10.0.3 and PostgreSQL 18.6:

- Multiple JSON columns, nested objects, optional nested selection transitions to/from null,
  root and nested complex collections, record replacement and in-place collection changes
  round-trip after reload. Both save paths detect changes with automatic detection disabled.
- Init-only positional records work with appropriate native materialization constructors.
  EF cannot bind constructor parameters for nested complex values or complex collections.
  Affected records need a bindable path, such as a private parameterless constructor, or
  persistence-specific value types. Scalar-only leaf records are exercised without that extra path.
- Complex collection declarations must implement `IList<T>`; `IReadOnlyList<T>` declarations
  fail native model validation. The consumer uses `List<T>`, with empty collection initializers
  and explicit initial data when creating a new row. Native EF can populate an existing
  collection during materialization, so a pre-populated entity initializer can duplicate values.
- String enum representation is explicitly configured using `.HasConversion<string>()`,
  including nullable enum values. Preserve each existing JSON member name and representation
  through native configuration and prove the retained-data round trip; the guard is no serializer.

These are native EF shape/materialization requirements, separate from the repaired Gloaming
model gate. In particular, Umbrine's current `CriterionDraft`, `OpeningDraft` and read-only
collection declarations must not be assumed to map unchanged after upgrading the package.

A diagnostic probe initially appeared to show collection data loss. Plain EF and guarded EF
behaved identically; the cause was the probe's nonempty collection initializer being populated
again on reload. Empty initializers plus explicit seeding fixed all four single/multiple-column,
guarded/unguarded comparisons. No upstream data-loss issue is claimed and no tracker workaround,
SQL rewrite, disabled guard or serializer bridge was added.

## Fresh verification

- Minimal red/green loop: `dotnet run --project src/Gloaming.Persistence/tests/EntityFrameworkCoreTests/EntityFrameworkCoreTests.csproj
  -p:UseMicrosoftTestingPlatformRunner=true -p:NuGetAudit=false -- --filter-method '*JsonComplexValueKeepsItsOrdinaryOwnerTableAndOwnershipToken'`.
  Original failure and subsequent passing run are retained as evidence.
- Affected native suites: **31 model + 20 provider + 33 RLS + 36 existing adoption = 120 tests
  passed**, no skips. Commands use `dotnet test --project <project> --no-build --no-restore
  -p:UseMicrosoftTestingPlatformRunner=true -p:NuGetAudit=false` after the full build.
- **86 architecture tests passed** with the same native runner property.
- Full solution restore/build passed with zero warnings/errors:
  `dotnet restore Gloaming.slnx -m:1 -p:RestoreDisableParallel=true -p:NuGetAudit=false`, then
  `dotnet build Gloaming.slnx --no-restore -m:1 -p:UseMicrosoftTestingPlatformRunner=true -p:NuGetAudit=false`.
- `npm --prefix tools/release run check`: types/format plus **19 tooling tests passed**.
- `npm --prefix tools/repository run check`: types/format plus **14 tests passed**; 987 Markdown
  and 378 project/source targets checked, zero broken references.
- `npm --prefix tools/release run verify`: **all 29 archives and 25 package profiles passed**.
  The JSON consumer passed a second initially empty-cache locked restore and its PostgreSQL
  sync/async/isolation/concurrency/rollback journey. Existing RLS, native agents and eval profiles
  also passed freshly against the same snapshot.
- Whole-repository CSharpier passed (1031 files), targeted native style and `git diff --check`
  passed. The initial empty index SHA256 remains
  `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855`.

Tests used only disposable owned databases/containers. No actual Umbrine adoption, application
data conversion, migration generation/application, remote CI or other-provider proof was run.

## Umbrine adoption follow-up

1. Upgrade selected Gloaming roots to the exact new snapshot. Keep existing guard integration,
   tenant filters, scalar ownership keys, concurrency and business transaction boundaries.
2. Model Opening draft, criterion revision content and organization rating defaults as native
   EF-compatible values. Consider persistence value types/adapters to preserve read-only public
   Contracts rather than exposing mutable EF collections as business state. Keep publication
   immutability, source locks and snapshot rules in the module; test their JSON-only edit cases.
3. Reuse intended existing JSON column names (for example `ContentJson`/`DraftJson`) and match
   actual retained member/enum representation. Review generated migration SQL and representative
   retained-data round trips for drops, type changes or data loss. Routine adoption must preserve
   developer data; no destructive database reset is needed or authorized by this library change.
4. Assess typed proposal/catalogue business fields separately. Leave opaque native MAF and
   Gloaming checkpoint/history payloads under their library-owned text serialization contract.
5. Pass Umbrine's own model, tracking/reload, sync/async saves, publication/source-lock/snapshot
   and tenant isolation proofs before replacing its manual JSON strings. No legacy bridge is supplied.

The owner must approve the exact complete change set before any commit.
