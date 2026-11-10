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

Content text, qualifications and personal exclusions now use [relational storage](03-relational-business-state.md).
Duration and technology context remain nullable columns. Versioned conversation and batch proposals
retain typed JSON documents. The earlier required `technologyKeys` collection/materialization issue
is historical; no legacy shape reader or backfill is added. Current database regressions verify null
optional metadata, round trips and unchanged qualification fingerprints.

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

Current prompt version is `interview-content-v8`, response schema v5, individual graph v5 and batch
graph v3. Older pending native graphs require a new conversation; retained proposals/history
remain readable and are not deleted or converted. Gloaming owns checkpoint/working-history/
transcript persistence; no additional orchestration is introduced.

## Verification and evaluations

Regression cases cover nullable metadata, draft/publication snapshots, native batch adoption and
per-criterion context round trips. The stale-rubric case confirms that editing context cannot
silently reconfirm it. Browser journeys exercise multiline context entry, timing autosave, batch
Apply and qualification/Opening presentation on desktop and mobile.

Single-item evals contain eight cases and batch evals eight, including .NET/ASP.NET Core context.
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

### Scope-sensitive timing (7 November)

The reported repeated twelve-minute estimates were not a server/UI default. The shared agent
prompt asked for realistic time without explaining how question scope affects it; existing
evals checked extreme implausibility and estimate preservation, but not brief versus deep items.
Both single-item and batch drafting now infer each estimate from reading, the ordinary answer or
discussion, and likely follow-ups. Exercises include implementation/testing work. Optional probe
banks, all rubric levels and the entire section budget must not inflate an individual estimate.
Rough prompt anchors range from 1–3 minutes for a brief distinction/example to 10–20 for substantial
design/debugging, with exercises often needing 15–45. These are guidance, not product limits.
Comparable questions can have equal estimates; artificial variation is not a quality requirement.

New synthetic cases contrast a brief HTTP status distinction (accepted benchmark range 1–4 minutes)
with a concurrent retry/recovery discussion (8–20), and cover timing-only refinement and preservation
of manually set or unknown estimates. The quality judge is `interview-content-quality-v5`; thirteen
single-item and eight batch calibration controls include overestimated brief questions, flat-twelve
batches, reasonable contrasting estimates and an explicit human estimate that must remain unchanged.
The focused paid commands are `pnpm evals:interview-content:timing` and
`pnpm evals:interview-content-batches:timing` (up to four provider calls each, requiring authorization).
These are synthetic expectations, not measured real-interview calibration.

This compatible prompt change keeps native workflow/session identities and the response schema.
It does not rewrite saved questions or pending proposals. For an existing proposal, request
"Re-estimate each item's active interview minutes from its scope; keep all content unchanged"
and review before Apply. Unrelated edits continue to preserve the current estimate, including null.

Verification for the timing change passed the solution build, 263 unit tests (one explicit test
not selected), and both affected native offline suites (7/8 cases), with zero provider calls.
Native offline report sets are `a4dfff7f208044edb63ac9f14c5c957a` and
`b6575d0a864b4055906d82b9b9defae3`.

The separately authorized live run used **22 of at most 24 provider calls**, entirely synthetic
content. Production Terra used its low-reasoning/32,768-output-token defaults; Sol judges used
low reasoning and 4,096 output tokens. Runs used one repetition, serial execution, no retries,
and the existing 900-second request timeout. Six generated cases passed deterministic admission
and semantic judging; eight selected fixed calibration controls matched their expected verdicts.
This is focused verification, not a complete paid run of both suites or every calibration control.

| Native report set | Check | Calls | Result |
| --- | --- | --- | --- |
| `0efb6d9571f54588972398b38b39c09b` | Single-item timing judge controls | 3 | Accept 2 minutes, reject unjustified 12, honor explicitly retained 12 |
| `f93b85e4f6154290943fb2b2ec79f06e` | Batch timing judge controls | 2 | Accept 2/12 minutes for different scopes; reject flat 12/12 |
| `ba3530f13975424b8bc4933ce3700a8d` | Single-item generation/refinement | 4 | Brief question: 2 minutes; timing-only refinement: 12 → 2 with other content intact |
| `e0d0036a73124609b37167dd358a9ffa` | Batch generation/refinement | 4 | Mixed-depth batch: 2/15 minutes; unrelated edit preserves existing 2/12 |
| `9ab1ab8ff9e1448aa53d5777e6035cb5` | Ordinary requests without timing instructions | 4 | Focused question: 7 minutes; implementation exercise with tests: 40 |
| `5f22b2d31dc049d4975571f47014251b` | Existing judge controls | 3 | Accept good question/exercise; reject implausible 240-minute discussion |
| `d55f03989d384aa9a2b7f639c185e498` | Previous v6 prompt, brief question | 1 | 2 minutes; deterministic checks only |
| `ca3df7f255704b1585ecca1fefc069cd` | Previous v6 prompt, mixed-depth batch | 1 | 2/20 minutes; deterministic checks only |

The v6 baseline used the same synthetic inputs/checks in a temporary detached worktree, removed
after retaining its reports. It also passed these explicit-scope benchmarks: this small comparison
does **not** reproduce the reported repeated-twelve behavior or establish statistical improvement.
The change provides clearer default guidance and regression coverage. Native Microsoft HTML/JSON
reports and Gloaming ledgers retain actual outputs, versions and judge results under
`.artifacts/evals/<report-set>/`. All eight native hosted tests completed successfully; owned
resource-bounded scopes stopped, with no observed scope OOM/task refusals. Developer hosts and
business data were untouched, and the review index remains unchanged.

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

Opening blueprints and candidate preparation now have their own linked implementation records.
The [conversational increment](03-conversational-preparation-implementation.md) records current
method settings, concise question openers, conditional probes and scoped preparation guidance;
the dated verification above retains its original contract and scope.
