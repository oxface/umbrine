# Gloaming: tenant ownership with native EF JSON complex values

Prepared 1 November 2026. Gloaming delivered the local fix later that day, and Umbrine has adopted
native typed JSON mappings from the retained packages. This document preserves the original
blocker and delivery/adoption evidence. Existing tenant guards remain enabled.

## Reproduced limitation

Umbrine pins `Gloaming.Persistence.EntityFrameworkCore` to
`1.0.0-local.1793290091091.g33d5e5a9`, with EF 10.0.13 and its Npgsql provider. Configuring
`CriterionRevisionRow.Content` as a complex value with a nested rubric collection:

```csharp
builder.ComplexProperty(x => x.Content, content =>
{
    content.ToJson("ContentJson");
    content.ComplexCollection(x => x.Levels);
});
```

causes `dotnet ef dbcontext info --context HiringDbContext` to fail during model creation:

```text
Tenant ownership validation failed for 'Umbrine.Hiring.Criteria.CriterionRevisionRow':
Ownership requires an ordinary, unshared single-table entity.
```

The same model attempt configured an Opening draft with an optional selected-type value and
two complex collections, plus the organization's rating-default collection. No database
migration or write was run. The attempted mappings were removed after reproducing the failure.

The original `TenantOwnershipMetadata.ValidateTable` rejected `entity.GetComplexProperties().Any()` without
distinguishing JSON complex values from other mapping shapes. The delivered fix permits native
JSON complex values while retaining rejection of other unsupported shapes. Umbrine has not
bypassed or replaced the shared tenant guard.

EF 10 supports complex JSON objects and collections, and Npgsql recommends this mapping for
typed JSON. See [EF complex types](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types)
and [Npgsql JSON mapping](https://www.npgsql.org/efcore/mapping/json.html).

## Requested library behavior

Support tenant-owned ordinary entities containing EF complex values mapped into their owner's
JSON columns, while retaining required tenant filters, ownership concurrency, immutable tenant
keys and tracked-write validation. Preserve rejection of unsupported ownership/table mappings;
simply deleting all mapping validation is not the intended fix.

Please cover nested objects, optional nested values, complex collections and changes exclusively
inside a JSON value. Check both synchronous and asynchronous save guards, cross-tenant writes,
tenant-key changes and normal EF change detection after reload. Return a newly versioned package
and the compatibility limits; do not replace the retained package archives under the same version.

## Umbrine adoption follow-up

Adopt typed mappings for Opening drafts, criterion revision content and organization rating
defaults. Assess the analogous typed proposal/catalogue fields separately from opaque MAF/Gloaming
history and checkpoint JSON, whose representation stays owned by their native libraries.
Validate the existing immutable records/collection shapes, nested optional selection, string enum
representation, tracking, publication immutability, source locks, snapshots and tenant isolation.
Review generated migration SQL for unintended data loss; routine review must preserve developer
data. No legacy compatibility bridge is requested.

## Delivery and adoption

Exact version: `1.0.0-local.1793486474919.gc4525b63`, with 29 immutable archives retained under
`vendor/gloaming/`, manifest verification, coordinated Gloaming root pins and dependency locks.
The upstream source is baseline `9ea41deb47abe5baba17a45df1a69a70877eaf9d` plus the uncommitted
fix, identified by snapshot SHA256
`c118f4af1c1e67e22dfb4bec5b20cfe690f7b6eef8405d915a42f6859dbdfbf9`. The baseline commit alone
does not identify the fix. The retained upstream HANDOFF/source metadata preserves that distinction.

Native EF requires `IList<T>`-compatible complex collections and a materialization path for
records containing complex children. Following owner review, Umbrine maps `OpeningDraft` and
`CriterionDraft` directly, using `IList<T>` properties and private parameterless constructors with
empty lists. The initial duplicate content types/adapters were removed. Incoming edits and returned
service snapshots copy collections to isolate tracked state. JSON/API fields and leaf record types
remain unchanged. Enum strings are configured explicitly. Generated `TypedHiringJson` Up/Down
operations are empty: no column rename, type
change, JSON rewrite, reset or backfill is needed.

All 158 PostgreSQL integration cases passed, including eight retained-document, nested-only
change, detached-request/response, publication-immutability and foreign-tenant cases. Both synchronous and asynchronous
saves are covered with automatic change detection disabled. Tests seed the prior serializer's
representation directly into disposable tables, reload through native mappings, check nullable
selection transitions and string enum values, and verify returned contract arrays cannot mutate
tracked content. Fresh locked restore and the solution build passed, as did 106 unit tests,
three architecture tests, the criterion/Opening type/Opening assistant browser suites and 27
offline native evaluation operations across all three agents. Opening evaluation report
`a15e776e3f474bc0bfdf886a9ee6978c` used zero provider calls, as did the criterion/type reports.
Archive SHA256 verification and generated-client drift checks passed. The local
AppHost was stopped; this adoption did not start it or write to the developer database.
