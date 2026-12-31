# Historical assessment sources

Growth retains earlier external assessments as structured source records for the current linked
Personnel person's development planning. This is separate from the [native HR-initiated performance
review workflow](03-performance-reviews-implementation.md). Recording a transcription verifies neither its claims nor proficiency against the
current framework; it creates no native review approval or Personnel decision.

## Content and meaning

A record retains the source document name/reference/hash, exact source text, known assessment date,
original person/position context and explicit limitations. Raw source text is retained for existing
provenance but is neither displayed nor required by the product form. Named source participants are names and
roles, without application accounts, assignments or access grants. Per-skill rows preserve original
skill and required/assessed level labels, rubric references, source locations and result narratives.
Identified previous findings, new evidence and remaining gaps can be retained separately; ambiguous
source paragraphs stay together rather than receiving inferred classifications or authorship.

Attributed skill contributions and overall conclusion sections remain separate. Source experience
claims retain optional amounts, scope, qualifications, evidence and locations. They are never
summed, converted into active-use duration or treated as independently verified experience. This
archive does not implement the organization experience policy or current rubric point findings.

Grade comparison uses the source labels: a missing assessment is unassessed, equal known labels
match, and different labels compare only with an explicitly supplied order. Other comparisons remain
unknown. Original reported summary counts are retained independently. No old result is mapped to a
current rubric by matching its name, and a positive overall recommendation does not erase gaps.

## Lifecycle and access

Draft transcriptions autosave incomplete content. Recording requires a title, source name and
names for retained participants, skills and conclusion sections. Recorded content is read-only.
Correcting it requires an explicit reason and opens a draft; earlier snapshots remain in retained
history. This is a transcription correction, not a formal review return or reassessment.

Overview, Skills, Conclusions, Baseline confirmation and History each have an addressable tab. Skill
results use the shared collection/detail workspace; the selected source row also has URL state.
Its result, evidence, attributed contributions, scoped experience and optional source references
have local sections. The table retains the reported required/assessed ratings and comparison;
source totals remain separate on Overview. Controlled conclusion disclosure stays open while
typing. Missing required names have section links that reveal/focus the relevant field. All
edits still belong to the single transcription draft and optimistic version.

Every operation requires live organization admission, `growth.roadmap.manage-own` and the current
trusted Personnel person/account link. Queries and history are restricted to that person. Framework
maintenance, technical administration and source participant names do not grant access to another
person's record. Mentoring and objective-review assignments do not grant access to these private
source documents; permitted PPR sources must be included explicitly through review operations.

The API lives under `/api/organizations/{organizationSlug}/growth/me/assessment-history` and supports
paged listing, create, get, save, record and correct. Change history is a page of summaries (action,
time and actor) at `.../{assessmentSlug}/history`; one retained transcription snapshot and its
correction reason are read from `.../history/{entryId}` behind the same own-source admission, and an
entry of another record is not found. Writes require CSRF and optimistic
versions. A nonempty source SHA-256 is unique for a person within the organization. The hash is
source identity for duplicate prevention, not a verified document upload or authenticity claim.

## Persistence and verification

The Growth module owns relational source rows, tenant-scoped composite keys, migration and runtime
grants. Synchronous/asynchronous save guards freeze recorded roots and children until correction
is explicitly opened. Every accepted change commits a full attributed snapshot in the same
transaction. Snapshots stay retained in full; history pages never select or evaluate them, so a
record with large source text pages as cheaply as a small one. Runtime audit storage remains append-only. Privileged SQL is outside these application
guards; arbitrary database administrators are not isolated by PostgreSQL RLS, which is accepted for
Growth before v1 ([ADR 0013](../architecture/adr/0013-row-level-security-for-module-contexts.md)) but not yet enforced.

`GrowthHistoricalAssessmentTests` exercises admission, current person links, independent source
counts, exact nested text, corrections/history, summary-only history pages observed at the command
level, per-entry snapshot reads, stale versions, duplicate hashes, other people and
tenants, entries of other records, revoked authority, audit rollback and HTTP/CSRF validation. The historical-source browser
journey exercises editing, recording/correction, retained snapshots expanded one at a time and desktop/mobile presentation
on the disposable E2E topology.

## Source setup boundary

There is no product spreadsheet importer. Manual setup preserves wording and requires explicit
source mappings. One-time local loading of a supplied workbook uses the same module operations
against the existing organization/person, with private source artifacts outside version control.
Identical shared rubrics can be reused across disciplines; differing source rubrics retain distinct
variants. Target profiles retain all original requirements in source text and remain drafts while
language/binary rubrics or other required definitions are missing. Partial role matrices remain
clearly labelled drafts. Historical results remain external source records without invented current
rubric equivalence or participant accounts. Recording alone establishes no independent confirmation.

## Independent baseline confirmation

From a dated, recorded assessment, an employee with private history access shares one source skill.
Growth snapshots the source name and reference, date, original labels and selected skill narrative.
The source text, other skill rows, conclusions, notes and experience claims remain private. Use the
recorded source's optimistic version when sharing. A source correction invalidates outstanding
shares. Previously confirmed shares preserve their snapshot.

The reviewer must have active organization membership, be the employee's currently assigned HR
reviewer and hold `growth.review.confirm-historical-baseline`. A reviewer cannot be the subject or
the requester. Growth audits the request and confirmation. Confirmation pins a published rubric
revision and supported full level. It does not infer point findings or credit experience.

Personnel reads the recognized level and minimal historical provenance through
`IConfirmedSkillLevels`. Explicit native review confirmations and withdrawals take precedence.
Among historical decisions for the same skill, the latest original assessment date takes precedence,
then confirmation time and request ID.
