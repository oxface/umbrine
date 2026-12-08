# Relational Hiring business state

Use ordinary columns and related tables for static Hiring business structures. JSONB is reserved
for documents needing a flexible/versioned shape in the same table. This document owns the current
storage model for Opening, criterion, content and interviewer mechanisms.

## Model and ownership

Opening descriptions, Background notes and selected Opening type fields are columns on `openings`.
Additional criterion references and per-criterion requirements use `opening_additional_criteria`
and `opening_requirements`. Explicit positions preserve the author's order.

Criterion revision descriptions are columns; rubric levels use `criterion_rubric_levels`.
Organization scale defaults use `criterion_default_levels`. Both keep their level order.
Opening type revisions and criterion associations were already relational.

Interview-content revisions keep their kind, text, duration and technology context in columns.
`interview_content_criteria` and `interview_content_level_guidance` hold ordered criterion/revision
references and answer evidence. Personal exclusions also use columns and their own
`interview_content_exclusion_criteria` / `interview_content_exclusion_guidance` snapshots; removing
or changing a library item does not silently alter the user's rejected content.

Interviewer qualifications use `interviewer_qualifications`. Free technology notes and existing
person-ID sets remain native typed PostgreSQL arrays; they are not JSON documents or a technology
registry. Blueprint scalars use `opening_blueprints`; ordered sections and assessment-area links
use `opening_blueprint_sections` and `opening_blueprint_section_criteria`.

Every child has explicit organization ownership, a composite key including its parent,
and a parent foreign key. Both save paths retain Gloaming tenant guards. Interview-session children,
including the server-timed `interview_time_slices`, are tenant-owned like their parent session:
other organizations neither read nor update them. Published rubric/content
revisions also reject child-only changes, including when automatic change detection is disabled.
Runtime grants cover the child operations each feature needs. Database lists/counts filter through
the relational links. Authoring mutations replace their private child lists with validated new
instances; EF detects the relationship changes and retains the explicit positions. Public domain
collection views are read-only, and application projections return copied contract values.

## Documents that retain JSON

Private conversation proposals, observed catalogues and rating-scale snapshots are versioned
workflow documents. Several graph/prompt/schema versions can occupy the same conversation table;
they retain native typed EF JSON mappings. Heterogeneous audit entries, native MAF checkpoints,
working history and visible generic transcript entries retain their owning versioned serializers.
There is no application JSON conversion layer for ordinary business records.

New conversations use the configured provider. Existing pending state is not repaired or migrated
when providers/deployments change; provider choice does not change MAF graph ownership.

## Migration and library boundary

Hiring's `Init` migration creates the current relational model directly. Historical prototype
JSON-to-relational conversions are excluded from the pre-v1 baseline. Setup uses an empty
database and does not reset persistent developer databases or rewrite their migration history;
see the shared [migration lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).

Gloaming supports native inline complex values through
the existing tenant ownership API. `InterviewContentRevisionRow.Text` and personal exclusion
snapshots persist the immutable `InterviewContentText` value directly; the duplicated scalar
properties/projections are removed. Opening's optional `OpeningTypeSelection` also persists
directly. Explicit column names preserve the relational schema. Lock queries select the scalar
Opening ID and use ordinary EF queries for entity materialization; they do not depend on
`FromSql` complex-member aliases matching the configured store column names.

Personnel reuses its immutable `PersonProfile` for draft and optional recorded state in the
existing four profile columns. Both contexts retain tenant guard registration and save paths. Native inline complex mappings
preserve explicit relational column names without persistence-only copies.

The [foundation guide](../architecture/implementation/03-foundation-implementation.md) owns package
pins. Direct text, selected-type and Personnel profile values use native inline complex mappings. Existing criterion/header scalars, qualification/requirement details, labels,
review fields and answer guidance remain ordinary scalar properties: grouping them would require
new types without removing an existing duplicated value representation. Collection/reference rows
retain keys, positions and relationships. EF 10's complex-collection and key-member limits are
separate from Gloaming; whole collection-bearing contracts are not relational complex values.
No artificial value objects or copied entity keys were introduced. Intentional versioned JSON,
audit/framework documents and native primitive arrays retain their existing mappings.

## Collection replacement and application projections

Snapshot replacement is used for criterion levels/defaults, Opening requirements
and additional criteria, interviewer qualifications, interview-content criterion/guidance trees,
and blueprint section/criterion trees. Small child factories build validated snapshots; indexed
`Select` establishes persisted order. EF tracks replacement of both flat lists and nested trees,
including fresh instances with existing keys and repeated replacements in one context. These
privately owned authoring lists have snapshot replacement semantics; this does not redefine the
lifecycle of independently referenced business aggregates.

Aggregates keep mutation validation and business invariants. Read-only domain navigation views
are mapped through their private backing fields with native `PropertyAccessMode.Field`.
Feature-level `CriterionProjections`, `OpeningProjections`, `InterviewerProjections`,
`InterviewContentProjections` and `BlueprintProjections` own contract snapshots and response
construction. The aggregate DTO-shaped `Content`/`Draft` properties and their mapping ignores
are removed. Services project the published source when starting a new revision. Transport
contracts and document formats are unchanged; this needs no serialization adapter or Gloaming API.
