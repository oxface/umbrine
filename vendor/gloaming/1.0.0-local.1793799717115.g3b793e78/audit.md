# Tenant mapping restrictions: reverse audit

Research date: 2026-11-04. Initial audit baseline: JSON fix `0a48dc9` plus the
then-unstaged relational-complex fix. Final implementation and executed evidence below
include the subsequent boundary repair. Package pins: EF Core 10.0.13 and Npgsql EF Core
10.0.3; native database probes used PostgreSQL 18.6. The foreground task ran the tests;
this researcher inspected the final source, fixtures and historical probe logs and
updated this ignored note. No tests were rerun by this researcher.

## Outcome

The final change admits native inline complex payloads without expanding the documented
single-table ownership boundary. Fresh provider evidence covers required and nullable
record structs, primitive arrays/lists at the root and inside inline values, a root
primitive `jsonb` array, a converted payload scalar, and optional values with all-null
consumer leaves distinguished by a native discriminator.

The reverse audit also confirmed two gaps in enforcing the exclusions. Before the repair,
separate-table owned dependents bypassed validation: all four PostgreSQL combinations
(reference/collection × sync/async) persisted a foreign child change while the root
remained Unchanged. A red regression run also exposed late-added TPH inheritance.
The final implementation rejects owned-dependent graphs and validates every selected
root's completed model before change detection and changed-entry filtering. Native-valid
TPH/TPT/TPC and owned-reference/collection controls now prove Gloaming rejection for both
registration orders. This is enforcement of the existing boundary, not newly supported
owned or inherited graphs.

Several exclusions reject valid native EF mappings deliberately: entity inheritance,
entity splitting, shared tables/owned entities, view-plus-table mapping, and converters
on the tenant scalar. Native validity alone does not establish the tenant filter,
concurrency predicate, child-write, or RLS guarantees for these mappings.

## Current mechanism and historical scope

`TenantOwnershipShape.IsSupported` now owns one internal structural predicate shared by
the base package and optional PostgreSQL adapter. The base project grants its adapter
`InternalsVisibleTo`; no public interface was added. The predicate requires a table and
rejects view mappings, entity inheritance, owned entity selection, ownership foreign keys
referencing the selected owner, mapping fragments and same-table entity sharing.
`ComplexValuesUseTable` recursively checks inline scalar columns on the owner table and
accepts JSON complex payloads. Tenant-scalar restrictions remain separate.

`TenantOwnershipMetadata.ValidateModelShape` uses a `ConditionalWeakTable<IModel, object>`
to validate completed models once. `ValidateTenantChanges` calls it before
`DetectChanges` and entry-state/annotation filtering. Consequently an unchanged root
cannot hide an unsupported dependent or derived write. The PostgreSQL adapter uses the
same predicate during registration and runtime model selection, retaining its independent
enforcement even when the base validation callback is absent.

Before `0a48dc9`, `GetComplexProperties().Any()` rejected every complex property.
`0a48dc9` replaced that with rejection of each complex property not mapped to JSON.
The relational change replaces the second blanket veto with recursive inline-column
checks. The final audit repair consolidates that policy and closes graph-validation
bypasses. These changes strengthen the existing filter, token and tracked-write mechanism;
they establish no new public reusable mechanism.

Local evidence: `git show 0a48dc9^:.../TenantOwnershipMetadata.cs`, `git show 0a48dc9`,
and the current source files. The fresh test run covers the committed JSON fixtures and
unstaged relational fixtures, including mutable/immutable classes, nested inline values,
optional reference values, JSON siblings and registration order. See the executed-evidence
section for counts and the boundaries of the new value-shape journey.

## Native shapes and support classification

| Shape | Native EF/Npgsql position | Final Gloaming classification / evidence |
| --- | --- | --- |
| Inline `struct`, `readonly struct`, `record struct` | Individual complex values are supported; immutable struct/record-struct mapping is documented with saves. [EF8 value objects](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-8.0/whatsnew#immutable-struct-record). | Native/base/RLS external model controls accepted structs. Fresh `ValueShapeJourney` proves required readonly record-struct persistence and replacement; it is not a provider/RLS mutation matrix for every CLR variant. |
| Nullable struct/record-struct complex value | EF10 has explicit `ComplexProperty` overloads for `Nullable<TProperty>` with `where TProperty : struct`. [EF10 API](https://learn.microsoft.com/en-us/dotnet/api/microsoft.entityframeworkcore.metadata.builders.entitytypebuilder-1.complexproperty?view=efcore-10.0). | Native/base/RLS model controls accepted the shape. Fresh provider journey proves nullable readonly record struct null → value → null round trips for both save/registration orders. |
| Optional inline complex reference with all optional consumer leaves | Optional inline complex values need a required identifying scalar. A discriminator can provide a required shadow scalar. [Complex types, optional values](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types#optional-complex-types). | Fresh provider journey proves `HasDiscriminator()` preserves an instance with a null consumer leaf, then removal to null. All-optional without marker remains a native EF failure. |
| Primitive arrays / `List<T>` directly on entity | Npgsql maps arrays and lists to PostgreSQL array columns and detects element mutations. Multidimensional arrays remain unsupported. [Npgsql array mapping](https://www.npgsql.org/efcore/mapping/array.html). | Fresh provider journey proves root array element mutation and list addition with automatic change detection disabled. A forged foreign root-array update receives native concurrency failure. |
| Primitive arrays / lists inside inline complex | EF recursively validates primitive scalar collections in complex types. [EF core validator, `ValidatePrimitiveCollections`](https://github.com/dotnet/dotnet/blob/b0f34d51fccc69fd334253924abd8d6853fad7aa/src/efcore/src/EFCore/Infrastructure/ModelValidator.cs). | Fresh provider journey proves `int[]` and `List<string>` persistence, inline-collection-only updates and foreign-owner rejection. A primitive collection is an `IProperty`, not an EF complex collection. |
| Primitive collections mapped to root JSON column, or nested inside JSON | Npgsql10 supports root scalar collections explicitly mapped to `jsonb`, and JSON arrays for scalar collections within a JSON document. [Npgsql10 primitive collection changes](https://www.npgsql.org/efcore/release-notes/10.0.html#better-support-for-json-scalar-primitive-collections). | Fresh provider journey proves root `string[]` with `HasColumnType("jsonb")`. This new journey does not independently prove every nested primitive JSON collection variant. |
| JSON complex values and complex reference collections | EF10 allows `ToJson()` complex values and collections. Complex collection elements must be reference types. [EF10 complex types](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew#complex-types). Npgsql recommends this native modeling from EF10 onward. [Npgsql JSON modeling](https://www.npgsql.org/efcore/mapping/json.html#ef-modeling-with-tojson-recommended). | Admitted by the JSON branch and already represented by fixtures. Distinguish nested JSON collections from separately mapped JSON below an inline parent. |
| Inline complex containing a JSON-mapped complex subtree | EF10.0.13 `RelationalModelValidator.ValidatePropertyMapping` throws `NestedComplexPropertyJsonWithTableSharing`; tracked as an open EF feature. [Pinned validator](https://github.com/dotnet/efcore/blob/v10.0.13/src/EFCore.Relational/Infrastructure/RelationalModelValidator.cs#L127-L136), [EF issue 36558](https://github.com/dotnet/efcore/issues/36558). | Native EF limitation confirmed by the external differential controls and fresh native-limit tests. The accepting JSON branch does not establish provider support for this combination. |
| Complex collection mapped inline / to its own table | Relational EF10.0.13 requires a complex collection to map to JSON. [Pinned validator](https://github.com/dotnet/efcore/blob/v10.0.13/src/EFCore.Relational/Infrastructure/RelationalModelValidator.cs#L91-L109). | Native inline-collection rejection is confirmed by fresh native-limit tests. Complex collections are not an alternative spelling of `OwnsMany` tables. |
| Complex collection of structs or record structs | Core validation rejects value-type complex collection elements; the feature remains open. [EF issue 31411](https://github.com/dotnet/efcore/issues/31411). | Native limitation; do not expand Gloaming for this shape. |
| Read-only declared complex collection | Core `ValidateFieldMapping` requires the declared complex collection type to implement `IList<T>`. [Core validator source](https://github.com/dotnet/dotnet/blob/b0f34d51fccc69fd334253924abd8d6853fad7aa/src/efcore/src/EFCore/Infrastructure/ModelValidator.cs). | Existing fixture explicitly distinguishes native failure. A `List<T>` runtime object does not repair an incompatible declared `IReadOnlyList<T>` type. |
| `OwnsOne` / `OwnsMany` with separate tables | Native owned types have their own tracked identity; `OwnsOne` may use a separate table, collections use owned entity identity, and loading the root includes owned dependents. [Owned entity types](https://learn.microsoft.com/en-us/ef/core/modeling/owned-entities). | Confirmed pre-fix bypass; final shared predicate rejects both graph shapes. Fresh base and independent RLS regression controls cover both registration orders. See the historical evidence below. |
| Owned/shared-table entity graph | Native table sharing is supported, but concurrency tokens must be represented on every participating entity type. [Advanced table mapping](https://learn.microsoft.com/en-us/ef/core/modeling/table-splitting#concurrency-tokens). | Deliberately rejected; valid EF is not evidence that the existing root token guards every independently tracked participant. |
| TPH, TPT, TPC entities | All are native relational inheritance strategies. TPH uses one hierarchy table, TPT uses related tables and TPC repeats inherited columns on each concrete table. [EF inheritance](https://learn.microsoft.com/en-us/ef/core/modeling/inheritance). | Deliberately excluded. Fresh native model controls accept each; base regressions reject each before/after ownership registration, including changed-derived-only entry paths. |
| Entity splitting | Native `SplitToTable` maps one entity to multiple required rows; splitting cannot be combined with entity hierarchies. [Entity splitting](https://learn.microsoft.com/en-us/ef/core/modeling/table-splitting#entity-splitting). | Deliberate boundary. A payload-fragment-only update must still get a tenant predicate on the affected table before this could become supported. |
| View plus explicitly mapped writable table | EF queries the view and writes the explicit table. [EF entity view mapping](https://learn.microsoft.com/en-us/ef/core/modeling/entity-types#view-mapping). | A real native-valid rejected shape. Supporting it would need view provenance/filter and writable-table concurrency/RLS proofs, plus consumer-owned view deployment. Pure view mappings have no ordinary update table. |
| Scalar tenant `ValueConverter` | Native EF supports conversions for ordinary scalars, typed keys and concurrency values. [Value conversions](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions). | Tenant conversion remains excluded; the external differential model control confirms native acceptance and Gloaming rejection. Fresh provider journey proves a converted non-tenant scalar leaf remains accepted. |

The current general complex-type page includes EF11 features (nested keys/indexes,
TPT/TPC with complex/JSON mappings). It must not be read as an unconditional EF10 support
matrix. For this task, prefer the tagged 10.0.13 validator and executable 10.0.13/10.0.3
probes when the major-version docs leave combinations ambiguous.

## Confirmed pre-fix gaps and final repairs

### Owned dependents on other tables

The pre-fix source only rejected the *selected entity* when `IsOwned()` was true. Scanning for
other entities with the same `(table, schema)` catches inline owned entities and owned JSON
entities, but did not catch owned dependents whose table differed. No ownership-FK
traversal checked whether the selected root owned children.

The pre-fix `ValidateTenantChanges` only called `TenantOwnershipMetadata.Validate` for an Added,
Modified or Deleted entry that has the Gloaming ownership annotation. An owned child is
its own EF entry. Mutating only that child can leave the root Unchanged and the child
unannotated, so neither entry caused ownership validation. With optional RLS, declaring
policies only on the root table cannot secure writes to separate child tables.

The PostgreSQL 18.6 probe confirmed this was executable behavior, not merely suspicious
metadata: a beta owner's child label was changed during an alpha operation for both
`OwnsOne` and `OwnsMany`, in sync and async saves. Each case logged `parent=Unchanged`,
`children=Modified`, a successful foreign child write, and the changed stored label.
Historical evidence: [/tmp/gloaming-mapping-audit-provider.log](owned-child-bypass-before.log).

The final predicate rejects incoming ownership foreign keys using
`GetReferencingForeignKeys().Any(relationship => relationship.IsOwnership)`. The completed
model pass happens before changed-entry filtering, so late-added mappings do not avoid
that root check. Fresh regressions prove separate reference/collection native model
acceptance, Gloaming configuration rejection in both registration orders, and independent
RLS rejection before opening a connection. Normal navigations to independent entities
remain consumer-owned relationship policy; the repair does not ban every relationship.

### Inheritance introduced after registration

Pre-fix registration rejected a root with existing derived metadata. A derived type
introduced later could carry the inherited tenant property/filter while lacking the
root's custom annotation. The write loop's lookup on the changed derived entry could
skip it without rechecking the root. The PostgreSQL model-selection loop was stronger:
it visits selected roots even if they have no changed entry, so its root structural
check can catch late inheritance once that runtime selection executes.

The pre-fix red run confirmed five missing failures: both registration orders for the
separate owned reference and collection, and ownership-first TPH inheritance. It had
nine cases total (five failed, four passed); it does not establish that untested
pre-fix TPT/TPC variations succeeded. Historical evidence:
[/tmp/gloaming-mapping-boundary-red.log](graph-regressions-before.log).

The final completed-model pass validates every selected root before entry filtering.
Fresh regressions include native-valid TPH, TPT and TPC controls and reject each for
both registration orders. Native EF requires global query filters on hierarchy roots,
not derived types, so moving registration to every derived type would not be a
native-compatible solution.
[EF query-filter limitations](https://learn.microsoft.com/en-us/ef/core/querying/filters#limitations).

## Fresh executed evidence and remaining scope

The foreground task reported these completed test runs after the repair:

| Test project | Passed |
| --- | ---: |
| EntityFrameworkCoreTests | 58 |
| PersistenceTests | 24 |
| PostgresTests | 43 |
| Adoption | 36 |
| Total | 161 |

These are fresh results, distinct from historical logs and source-based claims. The full
solution build passed with zero warnings/errors; formatting, style, analyzers, release and
repository tooling passed. All 86 architecture tests and all 26 package profiles passed.
The expanded value-shape journey also ran against exact packages after a second empty-cache
locked restore. The retained snapshot is `1.0.0-local.1793799717115.g3b793e78` under
`.artifacts/package-adoption/`; all 29 new archive hashes and all 29 earlier-delivery hashes
were verified, the current source matches the packed source hash, and the staged snapshot
is unchanged. No commit or push was made.

Review-worthy proof owners:

- [ValueShapeJourney.cs](../../../src/Gloaming.Persistence/tests/Fixtures/RelationalOwnership/ValueShapeJourney.cs)
  is the shared consumer fixture linked into provider tests and the package proof. Fresh
  PostgreSQL execution compares native and guarded create scripts for exact equality,
  exercises the positive value shapes above, both registration orders, sync/async saves,
  and `AutoDetectChangesEnabled = false`. It covers null transitions, inline collection-only
  mutation, foreign-owner guard rejection and native concurrency on a forged root update.
  Its own context selects the base guard; acceptance of value shapes by `WithRls` comes
  from the external model matrix, not a new complete per-shape RLS policy/write matrix.
- [Base MappingBoundaryTests.cs](../../../src/Gloaming.Persistence/tests/EntityFrameworkCoreTests/MappingBoundaryTests.cs)
  contains five native acceptance controls and ten rejection cases across the two owned
  shapes and three inheritance strategies, before/after registration.
- [RLS MappingBoundaryTests.cs](../../../src/Gloaming.Persistence/tests/PostgresTests/MappingBoundaryTests.cs)
  contains eight reference/collection × RLS selection order × sync/async cases. They omit
  the base guard, use an unusable connection, and assert adapter rejection while the
  connection remains closed and before tenant resolution is needed.
- Native-limit tests distinguish inline complex-collection and nested-JSON-under-inline
  failures from Gloaming configuration rejections. Existing tests continue to classify
  incompatible declared JSON complex collection interfaces and constructors.
- [/tmp/gloaming-mapping-audit-models.log](native-model-differential-before.log)
  preserves the pre-fix external native/base/RLS model differential controls. It is
  historical diagnostic evidence, not final validation of the repaired graph policy.

View-plus-table, shared tables, entity splitting, inherited/owned graphs and tenant
converters remain deliberately unsupported until their separate filter/concurrency/RLS
obligations are established. No blanket statement of arbitrary EF/provider mapping
support follows from these tests. Struct collections and the other native EF limitations
above remain native limitations rather than deferred Gloaming implementations.

This researcher changed only this ignored note and did not stage, commit or push.
The foreground implementation strengthens an existing reusable capability without a new
public API or separate reusable mechanism. Consumer business rules, tenant admission,
schema/view deployment, relationships and converter meanings remain consumer policy.
