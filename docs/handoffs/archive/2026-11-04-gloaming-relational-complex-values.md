# Gloaming: tenant ownership with relational EF complex values

Prepared and delivered 4 November 2026. Gloaming merged the fix as
`f7a998ae352542b8cddb858e7a167178e0e4acd2`. Umbrine adopted the retained package
`1.0.0-local.1793799717115.g3b793e78` and removed the corresponding flattened-value workarounds.
The sections below preserve the request and its original inventory; the adoption outcome follows.

## Confirmed blocker

Umbrine pins `Gloaming.Persistence.EntityFrameworkCore` to
`1.0.0-local.1793486474919.gc4525b63`, with EF Core 10.0.13 and Npgsql EF 10.0.3.
The immutable archives, manifest and source metadata are under
`vendor/gloaming/1.0.0-local.1793486474919.gc4525b63/` in Umbrine.
This follows the [delivered JSON-complex fix](../2026-11-01-gloaming-tenant-json.md).

Inspecting the pinned assembly confirms this condition in `TenantOwnershipMetadata.ValidateTable`:

```csharp
entity.GetComplexProperties().Any(value => !value.ComplexType.IsMappedToJson())
```

It rejects every top-level relational complex value. The sibling source at
`src/Gloaming.Persistence/Gloaming.Persistence.EntityFrameworkCore/TenantOwnershipMetadata.cs`
contains the same condition; the package observation does not rely on sibling HEAD matching it.

During Umbrine's relational Hiring change, mapping `InterviewContentRevisionRow.Text` with native
`ComplexProperty`, without `ToJson`, produced a valid EF model/migration. A protected save failed:

```text
Tenant ownership validation failed for
'Umbrine.Hiring.InterviewContent.InterviewContentRevisionRow':
Ownership requires an ordinary, unshared single-table entity.
```

The stack reached `TenantOwnershipMetadata.ValidateTable` through `ValidateTenantChanges` and
`HiringDbContext`'s save guard. Registering ownership after configuring the complex value can reject
it earlier, because registration uses the same validation. No tenant guard was disabled.
The current consumer temporarily stores the eight text fields directly on the entity and projects
`InterviewContentText`; this duplicates the same shape in personal exclusions.

The intended native mapping is ordinary EF configuration, for example:

```csharp
builder.ComplexProperty(x => x.Text, text =>
{
    text.Property(x => x.Name).HasColumnName("Name").HasMaxLength(200);
    text.Property(x => x.TechnologyContext).HasColumnName("TechnologyContext").IsRequired(false);
    // Configure the other text columns/facets through the native builder.
});
```

This illustrates the desired property after consumer cleanup; the current `Text` getter is a
projection and cannot be persisted merely by replacing `Ignore` with this configuration.

## Requested behavior and proof boundary

Permit scalar and nested complex values whose leaves belong to the containing entity's ordinary
table. Keep the tenant key as a directly mapped entity scalar. Prefer the existing
`HasTenantOwnership`/`ValidateTenantChanges` API with native `ComplexProperty` configuration;
no consumer serializer, alternate save path or additional ownership registration should be needed.

EF calls this inline-column mapping "table splitting", but a complex value has no separate entity
identity. It must be distinguished from multiple entity types sharing a table. Keep rejecting the
latter, owned entities, inheritance, entity splitting and views unless separately proven supported.
Retain the existing JSON-complex support, ownership concurrency predicate and filter validation.
Check nested mappings, rather than treating removal of the single condition as sufficient proof.

Suggested acceptance cases on EF 10/PostgreSQL:

- Insert/reload/replace a required scalar complex value, including null leaf fields and explicit
  column names; confirm it produces columns on the owner table without an extra entity/table.
- Nested complex-only updates and nullable complex transitions, using both synchronous and
  asynchronous saves with automatic change detection disabled.
- A relational complex value and a separate JSON complex value/collection on the same entity;
  retain the existing JSON-only regression cases.
- Foreign-owner inserts, attached updates/deletes, tenant-key mutation and a detached object
  claiming the current tenant while targeting a foreign stored row. Preserve both guard failures
  and the native concurrency refusal where applicable, including nested-only updates.
- Missing/replaced filters, modified ownership tokens and the other unsupported mapping shapes
  must remain rejected. Exercise configuration before and after ownership registration.

EF 10 supports inline complex values, nested values and optional values; an optional value needs a
required member to distinguish absence. Complex collections on relational providers require JSON,
and complex values cannot contain entity navigations. Consequently our ordinary collection child
tables remain necessary. EF 11-only features, including keys/indexes into complex members, are
outside this request. Sources: [Microsoft complex-type documentation](https://learn.microsoft.com/en-us/ef/core/modeling/complex-types)
and [EF 10 release notes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew).

## Umbrine cleanup inventory

The scan covered current Access, Personnel, Hiring and inference persistence configuration, excluding
generated migration history. Only the content-text mapping was attempted and reproduced as a
relational-complex failure. Other rows below are affected opportunities, not additional observed bugs.

| Area / current owner | Follow-up after delivery | Boundary |
| --- | --- | --- |
| `InterviewContentRevisionRow` | Persist `InterviewContentText` directly as an inline complex value; remove duplicated text fields/projection | Confirmed blocker; keep criterion/guidance relationships |
| `InterviewContentExclusionRow` | Use the same text value for the rejected-content snapshot | Same duplicated eight-field shape; equivalent guard restriction |
| `Opening` | Assess direct optional `OpeningTypeSelection` in place of separate slug/revision fields | Existing scalar value object; retain additional-criteria and requirement rows |
| `CriterionRevisionRow` | Assess a scalar description/name value if it simplifies the model | Whole `CriterionDraft` contains levels and cannot become one relational complex value |
| `OpeningBlueprint` / `BlueprintSection` | Assess scalar header/section values where they remove duplication | Sections and section-to-criterion links stay relationships; keys/positions stay on entities |
| `OpeningRequirement` | Assess a value for target, priority, notes, exclusion and revision override | Criterion slug is part of the entity key; do not duplicate it inside a mapped value |
| `InterviewerQualificationEntry` | Assess a qualification-details value for revision, assessable level, fingerprint and technology notes | Qualification collection stays relational; criterion slug stays in the entity key |
| `CriterionRubricLevel` / `CriterionDefaultLevel` | Assess label/description values only if they simplify these small rows | Whole `RubricLevelDraft` / `RatingScaleLevel` includes the entity key; do not move that key into a complex member |
| `ContentLevelGuidance` / `ExcludedContentGuidance` | Assess a shared signals/follow-ups value | Level key stays in the entity key; guidance collections stay relational |
| `OpeningAdditionalCriterion`, `ContentCriterion`, `ExcludedContentCriterion`, `BlueprintSectionCriterion`, `OpeningTypeCriterionRow` | Keep ordinary relationship rows | References participate in identity, foreign keys and/or nested relationships; no whole-record complex replacement |
| `OpeningTypeRevisionRow` / `OpeningPreparation` | Review scalar content/review groups for a useful value-object boundary | Existing relational design; no demonstrated workaround or mandatory new abstraction |
| Personnel `PersonRow` | Review draft and recorded `PersonProfile` groups | Possible scalar/optional value reuse; no previous complex-mapping failure established |
| Access and inference allowance/usage | No current complex-value workaround identified | Existing scalar mappings need no speculative conversion |
| Hiring conversations, audit, native checkpoints, working history and visible entries | Keep the intentional document mappings/serializers | Versioned or heterogeneous documents; fixing this guard does not imply flattening them |

For the "assess" entries, simplify only where a real domain value is useful. Do not introduce
duplicate contract/persistence types, shadow copies of keys or artificial value objects merely to
use the new capability. Preserve collection encapsulation and published revision immutability.
Native PostgreSQL primitive arrays also remain arrays; this is not a request to replace them.

## Delivery and adoption

Please return a newly versioned immutable package/feed, supported-shape guidance and the proof
results. Do not overwrite our retained archives. Identify any additional consumer changes required
by the implementation; the existing JSON compatibility and other selected Gloaming roots must
continue to restore together.

Umbrine will adopt the delivery, work through the inventory, verify column/migration stability,
and rerun tenant isolation, nested tracking, publication guards and the affected authoring flows.
The pending `20261104070848_RelationalHiringState` migration was tested on a populated scratch
database but has **not** been applied to the persistent local database. Adoption may adjust that
unapplied migration/model before local application. Preserve developer records; no compatibility
bridge or data reset is requested. Current consumer behavior and verification are recorded in
[the relational Hiring implementation](../../hiring/03-relational-business-state.md).

## Adoption outcome, 4 November

The later immutable delivery contains 29 packages and the upstream source patch, audit and proof
results. Upstream reports 161 persistence cases, 86 architecture cases and 26 package profiles
passing; Umbrine did not rerun that upstream matrix. The pinned assembly was inspected directly
for the recursive owner-table classifier, and the retained source patch reverse-checks against
the merged source. Package baseline/fingerprint and merged revision remain separately recorded.

The guard uses one recursive shape classifier, shared with the optional PostgreSQL adapter.
It validates completed model shapes before selecting changed entries, retaining rejection of
owned-dependent and inherited graphs even when only a child/derived entry changes. Existing
ownership registration and native save APIs require no consumer wrapper or new opt-in.

Umbrine maps content/exclusion `InterviewContentText`, optional `OpeningTypeSelection` and Personnel's
required/optional `PersonProfile` directly through native relational complex configuration.
The [owning implementation record](../../hiring/03-relational-business-state.md#migration-and-library-boundary)
records every inventory disposition. Remaining small scalar groups were assessed and retained;
no new value types, copied keys or complex collections were invented. Intentional documents remain JSON.

Both conceptual model updates scaffolded empty schema operations. Existing column names, facets
and nullability remain unchanged. The snapshots and the pending Hiring migration's target model
were regenerated; no extra schema migration or developer-data write was needed. The populated
migration check still passes against the current model. Two Opening lock queries now read the
scalar ID and use normal EF materialization, avoiding raw-SQL aliases for complex members.

Consumer verification: 226 PostgreSQL integration cases, 187 unit cases and three architecture
cases pass. Both context snapshots report no pending model changes, and the retained feed verifies
all archive hashes and restores in locked mode. The affected isolated Hiring/Personnel browser journeys and all 13 native offline evaluation
operations pass, with zero provider calls. Formatting, lint, generated API drift and document
links also pass; the owning implementation record retains the selected scope and report location. The persistent local migration remains
unapplied; this package adoption did not start the local AppHost or change developer records.

## Migration-state correction

Subsequent read-only diagnosis found the local database had already recorded the intermediate
`20261104065314_RelationalHiringState`. The earlier “unapplied” statements above were incorrect
for that database. Replacing its source with a regenerated migration ID caused the duplicate-column
failure. The [owning migration record](../../hiring/03-relational-business-state.md#recorded-migration-sequence-diagnosis)
now records the restored sequence and completion status. This does not change the Gloaming API findings.
