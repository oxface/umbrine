# Relational Hiring business state

Implemented 4 November 2026 following the clarified storage preference: use ordinary columns and
related tables for static business structures. JSONB is reserved for documents that actually need
a flexible/versioned shape in the same table. This supersedes the earlier business-payload JSON
mapping in the Opening, criterion, content and interviewer implementation records.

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

Every new child has explicit organization ownership, a composite key including its parent,
and a parent foreign key. Both save paths retain Gloaming tenant guards. Published rubric/content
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

MAF graph decisions remain unchanged. The extra provider-switch alias refresh branches were
removed: a new conversation uses the configured provider; existing pending state is not repaired
or migrated when providers/deployments change. There is no legacy-state bridge.

## Migration and library boundary

The migration sequence retains both recorded steps:

- `20261104065314_RelationalHiringState` converts the original business documents to relational
  state, leaving content text in `Text_*` columns and personal exclusions in their JSON document.
  Its source/target model were reconstructed from the persistent database's recorded intermediate
  schema after the original source was replaced during refactoring; they are not recovered originals.
- `20261104070848_RelationalHiringState` completes that schema: it renames content-text columns,
  consolidates the duplicate content name, and moves exclusion snapshots into columns/child rows
  before dropping their replaced JSONB column. It does not add Opening columns a second time.

Fresh databases apply both steps. Databases recording the first step apply only the completion.
Both steps preserve business values and ordering; runtime code supports only the final model.
No history IDs are rewritten and no volumes are reset.

Gloaming `1.0.0-local.1793799717115.g3b793e78` now accepts native inline complex values through
the existing tenant ownership API. `InterviewContentRevisionRow.Text` and personal exclusion
snapshots persist the immutable `InterviewContentText` value directly; the duplicated scalar
properties/projections are removed. Opening's optional `OpeningTypeSelection` also persists
directly. Explicit column names preserve the relational schema. Lock queries select the scalar
Opening ID and use ordinary EF queries for entity materialization; they do not depend on
`FromSql` complex-member aliases matching the configured store column names.

Personnel reuses its immutable `PersonProfile` for draft and optional recorded state in the
existing four profile columns. Both contexts retain the original tenant guard registration and
save paths. Scaffolding these native-value changes produced empty schema operations; only the
generated snapshots and the pending Hiring migration's target model needed updating. Historical
Personnel migration targets are unchanged.

The [Gloaming handoff](../handoffs/archive/2026-11-04-gloaming-relational-complex-values.md) contains the
full inventory. All entries have been assessed: direct text, selected-type and Personnel profile
values are adopted. Existing criterion/header scalars, qualification/requirement details, labels,
review fields and answer guidance remain ordinary scalar properties: grouping them would require
new types without removing an existing duplicated value representation. Collection/reference rows
retain keys, positions and relationships. EF 10's complex-collection and key-member limits are
separate from Gloaming; whole collection-bearing contracts are not relational complex values.
No artificial value objects or copied entity keys were introduced. Intentional versioned JSON,
audit/framework documents and native primitive arrays retain their existing mappings.

## Verification

The integration suite covers round trips, ordering, request/response isolation, published
child immutability, tenant refusal, content/exclusion filtering and native conversation recovery.
The desktop/mobile blueprint journey covers manual changes, nested reorder, autosave,
promptless generation, refinement and explicit Apply against the normalized model.

The direct OpenAI smoke case `balanced-handoffs` passed with one Terra generation and one Sol
judge, two provider calls total. Native Microsoft HTML/JSON reports and the Gloaming ledger are
retained under `.artifacts/evals/2706d14fb5e944f4bb03688c75ae7111/`. Provider configuration tests
make no model calls; the manual eval AppHost now exposes provider parameters by default while its
evaluator remains explicitly stopped. Offline profiles explicitly disable live inference.

Verification completed: 187 unit cases, 219 existing integration cases plus the populated-schema
migration case, three architecture cases, both provider configuration cases, native hosted offline
blueprint evals, and the selected Hiring Playwright journeys all passed. Formatting, lint, generated
API drift and pending-model checks passed. The migration test creates its own scratch database,
loads the previous schema, seeds all seven business payloads and compares their ordinary contract
projections after migration; the shared fixture/developer database is never downgraded.

The persistent local database now records the completion migration; see the local verification
below. Fresh-database test success alone did not certify that state. The earlier claim that no
relational migration had run locally was incorrect; see the diagnosis below.

### Gloaming relational-value adoption

The 4 November native-value adoption passes 226 PostgreSQL integration cases, including inline
text-only changes with automatic detection disabled through both save paths, foreign-tenant
refusal, published-text immutability and independence of personal exclusion snapshots. Existing
Opening selection and Personnel profile flows cover nullable values and relational filtering.
The populated Hiring migration case passes with the new target model. All 187 unit cases and
three architecture cases pass. Both contexts report no pending model changes, the coordinated
package roots restore in locked mode, and all 29 retained archive hashes verify.

The isolated Playwright selection covering Hiring criteria, Opening/type/blueprint/review flows,
interview content and interviewer pools, Personnel, account links, HR roles and people picking
passes against deterministic inference. Native offline evals pass all 13 operations with zero
provider calls; Microsoft reports and the Gloaming ledger are retained under
`.artifacts/evals/21b31862acfa42b3ae62f350ece4a4e2/`. Formatting, lint, generated API drift and
local document links pass. The user's staged review snapshot is unchanged. At this verification
stage, persistent local completion was still unverified; the subsequent local check is recorded below.

### Collection replacement and application projections

The follow-up replaces manual key reconciliation in criterion levels/defaults, Opening requirements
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

Regressions cover repeated replacement with changed/reordered/removed rubric levels, replacement
of nested guidance, and refusal of published or foreign-tenant collection replacement through
both save paths with automatic detection disabled. All 232 PostgreSQL integration cases pass,
including the populated-schema migration proof. Native offline evals pass 13 operations with
zero provider calls; reports are retained under `.artifacts/evals/2a70d7e6eab4409894c9652aa7f92f69/`.
The conceptual snapshots were regenerated; scaffolding produced empty schema operations and no
additional migration was retained. Pending-model and generated API drift checks pass. Persistent
local completion was verified separately after the sequence repair below.

Final collection-refactor verification also passes 187 unit cases, three architecture cases and
the affected isolated Hiring Playwright journeys (criteria, Opening/type/blueprint/review,
interview content and interviewer pools). Formatting, lint and generated API drift checks pass.
The user's staged review snapshot is unchanged; new refactor edits remain unstaged.

### Recorded migration sequence diagnosis

On 4 November, the local Migrator failed with PostgreSQL `42701`: `BackgroundNotes` on `openings`
already existed. Read-only inspection confirmed that `hiring.__migrations` records
`20261104065314_RelationalHiringState`. The source instead contained a regenerated
`20261104070848_RelationalHiringState`, which repeated the original column/table additions.
The database had recorded its migration correctly; replacing an already-applied migration in
source broke the sequence. Earlier statements here and in the archived handoff that the entire
relational migration was unapplied were incorrect.

The intermediate schema also retains prefixed content-text columns and JSON exclusion snapshots,
so renaming or inserting a history entry would not finish the upgrade. The restored sequence
above explicitly completes those changes. Regression tests cover both a fresh chain and a
populated database already recording the intermediate migration, comparing all seven business
payloads through the current application projections. The fresh-chain case also checks rollback
and reapplication in its own scratch database. Neither test downgrades the shared fixture or
persistent developer database. Diagnosis and source repair did not change persistent records;
the separately approved local application follows below.

Repair verification passes 233 PostgreSQL integration cases, including both populated migration
paths and scratch-database rollback/reapplication, plus three architecture cases. Formatting,
lint and the EF pending-model check pass. The regression reproduces the exact duplicate
`BackgroundNotes` failure with the broken sequence and passes with the restored sequence.
The user's staged snapshot remains unchanged.

### Approved persistent local application

After explicit owner approval, the local AppHost applied the completion migration on 4 November
2026. The Migrator ran from `18:00:19.949860` to `18:00:21.306040` UTC and finished with exit code
zero, reporting selected module migration and host provisioning completion. A read-only check of
`hiring.__migrations` confirms both `20261104065314_RelationalHiringState` and
`20261104070848_RelationalHiringState`; the former entry was retained. The obsolete `Text_*`
content columns and exclusion `ContentJson` column are absent. Queries covering all 15 affected
parent/child tables succeed as `umbrine_customer`, including the current Opening text and content
text columns. The local server, worker, identity provider and all four portals are healthy;
Hiring is ready for the acceptance pass below. Existing volumes were retained.

The first startup stopped before AppHost execution because the VM had exhausted inotify
watchers. The successful retry used the documented per-launch
`DOTNET_USE_POLLING_FILE_WATCHER=1` setting without changing machine limits or other applications.
No model inference was run for this repair. The local stack is left running for manual testing.

### Focused manual acceptance after local repair

- In a criterion draft, edit an existing level, add/remove/reorder levels, wait for autosave and
  reload. Verify full text and order; publishing and starting a new revision must retain the old one.
- In an Opening, change a target/notes and add/remove a criterion, then reload. Check the selected
  Opening type and any criterion revision overrides remain intact.
- In interview content, edit text and nested level guidance, save and reload. A personal exclusion
  must remain an independent snapshot when the shared content changes.
- In the blueprint, change section budgets and reorder/add/remove sections and assessment areas.
  Reload and verify budgets, links and order. One assistant draft/refine/Apply flow can cover the
  outstanding broader acceptance, although this migration repair changes no agent behavior.
- In interviewer expertise, replace a qualification/revision/assessable level, save and reload;
  check the Opening's coverage reflects the saved qualifications.

These checks target persisted authoring state. Authentication, theme, navigation and unrelated
organization administration do not require another manual pass for this repair.

On 4 November, after the local repair, the founder accepted a blueprint assistant proposal and
applied it to a real Opening, then approved the code checkpoint. This exercises the live initial
generation/adoption path against the relational model; the broader manual checks above remain
available without implying they were all repeated.
