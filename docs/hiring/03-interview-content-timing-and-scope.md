# Interview content timing and technology context

Implemented 3 November 2026, simplified 4 November after founder review. The
[definition rules](02-definitions.md#questions-exercises-and-interviewer-guidance) own content
meaning and [assessment rules](02-assessment.md#technology-scope-for-assessment-qualifications)
own interviewer qualifications. Founder manual acceptance of the simplification remains pending.

## Authoring and qualification context

Questions and practical exercises have nullable positive integer `EstimatedMinutes` (1–1440).
Null means unknown; duration measures active interview work, not elapsed take-home time. It
participates in autosave, publication snapshots, revision copying, proposal previews and audit.
Publishing an otherwise complete item does not require inventing a time estimate.

`TechnologyContext` is optional multiline text (up to 8,000 characters), on both interview content
and individual criterion qualifications. For example, Backend Engineering through Strong can
carry "Node.js; not Python/Java/.NET", while Cloud Engineering can describe Kubernetes (k8s).
These are ordinary editable notes for humans and later assistant suggestions, not controlled tags,
criterion proficiency or deterministic suitability rules. Missing context means unspecified.
Profile-wide technology/specialism notes remain available; criterion-specific context appears
beside the qualification in the registry, Opening pool and audit snapshots. Search includes it.

The short-lived organization technology catalogue, its HTTP endpoints/picker and ID-based
matching policy have been removed. The already-applied migration is retained; a subsequent
migration removes the unused catalogue and batch key column and adds nullable batch context.
There is no alias administration, inferred framework equivalence or Growth/Projects integration.
Future modules may contribute experience/proficiency evidence without conflating those claims
with Hiring assessment qualification.

## Persistence and missing metadata

Content text and qualifications remain native EF complex JSON mappings. Optional context is a
nullable scalar, so older JSON with no such member remains readable. The earlier required
`technologyKeys` backing collection caused EF materialization to fail on older batch proposals;
a schema migration alone did not add that nested JSON member. Removing that required collection
fixes the read path without backfilling JSON, rewriting old proposals or resetting the database.
Duration remains nullable too. The same mapping is used in revisions, conversations, exclusions
and nested batch proposals. The database regression deliberately removes the optional metadata
from persisted JSON, then reads it through ordinary service operations.

Descriptive context changes do not change the asserted rubric qualification. Saving context or
unrelated notes therefore retains an unchanged historical fingerprint and does not accidentally
reconfirm a changed rubric. Authority, optimistic checks and attributable audit stay with the
existing content/interviewer services; no extra technology permissions or service remain.

## Native assistance

Single-item drafting receives the current item's context. Bulk drafting accepts optional context
alongside its rubric/kind/count/Background notes. Both use the existing native MAF agent/review
composition. The agent interprets context and explicit limits, proposes content and realistic
timing, and preserves unrelated fields during narrow edits. Apply alone writes business drafts.
There is no fixed-ID admission or string-equivalence rule for technology suitability. Criterion
reference admission, level guidance, exclusions and permissions remain enforced.

Current prompt version is `interview-content-v6`, response schema v5, individual graph v5 and batch
graph v3. Older pending native graphs require a new conversation; retained proposals/history
remain readable and are not deleted or converted. Gloaming owns checkpoint/working-history/
transcript persistence; no additional orchestration is introduced.

## Verification and evaluations

Regression cases cover nullable metadata, draft/publication snapshots, native batch adoption and
per-criterion context round trips. The stale-rubric case confirms that editing context cannot
silently reconfirm it. Browser journeys exercise multiline context entry, timing autosave, batch
Apply and qualification/Opening presentation on desktop and mobile.

Single-item evals retain five cases and batch evals six, including .NET/ASP.NET Core context.
Native deterministic metrics check contract validity and protected human fields/duration;
semantic judges assess fit to described technology context, meaningful content and realistic time.
Wrong-stack and implausible-time calibration controls remain. Use
`evals:interview-content:{offline,smoke,regression,calibrate}` and corresponding
`evals:interview-content-batches:*` commands; case selection remains available. Microsoft native
HTML/JSON reports and Gloaming ledgers remain required.

The 3 November bounded live run used 40 provider calls under the previous ID-based contract,
including a caught and corrected unrelated-duration edit. Its retained evidence is historical:
`a31de2eea30543d4859cc3e6217a4854` (calibration),
`4c0b7ae4ffb74c6ea839af6bc6c521bc` (partial-edit correction), and
`a221513a8eba4c309aeda85fea6267ef` (batch regression). It does not validate the new text-context
contract. The 4 November simplification uses offline fixtures and makes no paid provider calls;
new live quality/calibration verification remains pending an explicit bounded run.

Verification passed 174 unit tests, 212 PostgreSQL/HTTP integration tests and three architecture
tests; both affected isolated Playwright journeys passed on desktop/mobile. Both native offline
evaluation suites passed (five single-item and six batch cases), with zero provider calls.
Portal type checks/builds, generated API consistency, EF pending-model checks, formatting and
lint passed. Local schema inspection confirmed the new migration and nullable batch context;
local services remain healthy. No volumes were reset, and the user's staged snapshot is retained.

## Manual acceptance

On 4 November the founder approved the code checkpoint and deferred manual acceptance until
the next significant Hiring increment, when both flows will be checked together. Automated
verification above does not replace that pending acceptance.

1. In a question/exercise, set an estimate and multiline Technology context, then wait for Draft
   saved. Reload to verify both. Clear the estimate to retain unknown.
2. Start a new assistant conversation. Ask for .NET-specific material, then request follow-up-only
   changes. Review context and timing before Apply; unrelated metadata should remain intact.
3. From a criterion, start a bulk conversation with .NET / ASP.NET Core context. Review/refine,
   Apply chosen items and open each resulting draft. Context and estimates remain editable.
4. Give Backend Engineering a Node.js qualification context and Cloud Engineering a Kubernetes
   context. Check registry, Opening pool and audit presentation. Criterion-level coverage does
   not promise suitability for a Python candidate; candidate-specific suggestions remain later work.
5. Reopen an older batch proposal or content draft with no optional metadata. It must load without
   the former `technologyKeys` null-materialization error. Resume new authoring in a new conversation
   if the saved native workflow definition is older.

Opening blueprints, budget feasibility warnings, candidate preparation and personal methods remain
subsequent work under their owning business rules.
