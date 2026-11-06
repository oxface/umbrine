# Interview content browsing and bulk authoring

Implemented 3 November 2026, following the [single-item authoring checkpoint](03-interview-content-implementation.md)
`6270934`. [Definition rules](02-definitions.md#library-usability-follow-up) own business behavior.
Founder manual acceptance of this increment remains pending.

## Browsing and lifecycle

Interview content opens a criterion collection, then the selected criterion's linked content.
The criterion collection includes Questions and Exercises counts matching that author's visible
library: active drafts and publications count once per item, across linked rubric revisions;
archived and personally excluded items are omitted. Pending proposals count after Apply creates
the drafts. Counts are calculated for the selected page in SQL, without per-row HTTP requests.
A secondary flat library supports cross-criterion search. Both use the shared TanStack Table
collection, pagination, state/kind filters and mobile cards. Creating content within a criterion
atomically selects its current working revision; the ordinary editor still supports multiple links.

The Actions menu uses the shared Base UI dropdown with content-sized width, aligned icons and
a separator before organizational removal/restoration. The record action menu offers personal exclusion and, for maintainers, removal or restoration.
Unused unpublished drafts are deleted with an independent audit entry. Published content, content
with an authoring conversation, and adopted batch results are archived instead. Archived content
is hidden from ordinary results; the Archived filter and retained references still resolve it.
Restoring changes availability without changing published snapshots. Removal checks the observed
version and runs under the library transaction lock. Future plan/adoption references must extend
the removal dependency guard before that functionality ships.

“My exclusions” contains private snapshots, optional reasons and dates, with a reversible “Suggest
again” action. Excluding saved content hides it from that author's ordinary browsing; other people
can still use it. Rejected unsaved proposals have no shared library item to hide. Discarding a
single-item proposal or a bulk proposal and leaving items unselected at Apply remember the rejected
content privately. Removing an exclusion does not restore archived organizational content.

## Bulk drafting and native composition

The criterion workspace offers Library, Draft several items and My exclusions tabs. Maintainers
select an exact rubric revision, Question or Practical exercise, 1–10 items and Background notes.
Those settings remain fixed during the conversation; New conversation starts another scope.
Chat instructions refine the proposals. Apply creates only checked items as independent drafts;
publication remains a separate action in each editor. Created drafts are linked by name. Mobile
uses the same shared assistant presentation rather than a bespoke interaction model.

Single-item and bulk drafting use the same `InterviewContentDraftAgent` instructions and the
shared `ReviewedDraftWorkflow` composition: native typed input → native bound agent → completed
response/domain admission → typed review request port. The batch has its own structured response
and graph version; it is not a loop of single-item inference calls. Native MAF owns execution,
human input, checkpoint recovery and history. Gloaming persists those stores, while a separate
versioned conversation transcript retains user-visible proposals and progress. Technical traces
remain operational diagnostics.

The default production generation model is Terra, low reasoning, with 32,768 output tokens.
Input admission uses the shared 128K-token policy and 24-turn working-history retention; visible
transcripts remain separate. The [inference guide](../architecture/implementation/03-inference-evals-implementation.md)
owns provider configuration, allowance accounting and timeouts.

## Context, isolation and adoption

Both assistants receive authorized same-criterion content, including archived entries to avoid
recreating them, plus only the current author's personal exclusions. Current working content is
used for existing items; the item being individually edited is exempt from matching itself.
Exact normalized prompt repeats are rejected deterministically without conflating code operators
such as C++ and C#. Instructions and semantic judge cases cover equivalent paraphrases and
diversity within a batch. Semantic avoidance remains inference behavior, not exhaustive proof of
non-equivalence.

Each context category admits at most 200 entries. Larger contexts are refused rather than silently
truncating rejected questions; the token admission policy also applies. Saved batches remain readable
even when the library later exceeds that bound; pending work is marked stale. Tool-based retrieval for
larger libraries remains later work. Criterion sources and library/exclusion snapshots contribute
to the proposal source fingerprint. Apply locks sources and library writes, reloads the permitted
context and rejects stale proposals before adopting anything. Refinement refreshes those inputs.
The library lock serializes short business/exclusion writes, not model generation.

Hiring owns typed JSONB proposal documents, [relational exclusion snapshots](03-relational-business-state.md) and the additional
`interview_content_batches` and `interview_content_exclusions` tables. Both native save paths
apply tenant guards. Batch reads/resumes and exclusions filter by owner in addition to tenant.
A batch Apply commits native review completion, selected drafts, audits, exclusions and its selected
head in one caller transaction. Failure rolls everything back; advanced sessions are discarded.
Provider failure retains the previous committed review and records a safe visible failure. No
compatibility migration, backfill or developer-data reset is introduced.

## Verification

The batch suite has five generation scenarios: distinct questions, avoiding an existing question,
avoiding a private rejection, preserving refinement intent and actionable practical exercises.
Six fixed judge controls cover distinct content, within-batch paraphrases, an existing-question
paraphrase, a rejected-question paraphrase, a concrete exercise and discussion substituted for an
exercise. Deterministic admission remains separate from semantic judging. Both suites emit native
Microsoft HTML/JSON reports through Gloaming, with the raw judge reasons retained.

Commands use the production model rather than comparing all configured models:

```bash
pnpm evals:interview-content-batches:offline
pnpm evals:interview-content-batches:smoke
pnpm evals:interview-content-batches:regression
pnpm evals:interview-content-batches:calibrate
```

Use the common `Evaluation__Case` filter for selected hosted cases and `Evaluation:Case` for
the offline runner. The regression cap is ten calls: five generations and five judgments.
The 3 November live pass used 28 calls total: seven single-item calibration controls, six batch
controls, a positive batch-control recheck, five batch generations/judgments and two focused
single-item generations/judgments. The original positive batch control failed because its red
flags were generic; topic-specific evidence corrected the fixture without weakening the judge.
All generation cases and the corrected control passed. Native reports remain under
`.artifacts/evals/`, including `e4441001282e40aa8392a50828063af8` (batch generation),
`709b66bd1b91450297b5d7afd7ce5064` (single-item generation),
`f7c28edfe4414cd9aad9c130c2b30701` (original batch calibration),
`745eb33420e641f0990dcd1c1f240ab1` (corrected positive control) and
`809883432e9549eea4a0a25d5ed19baa` (single-item calibration).

Verification passed 167 unit, 207 PostgreSQL/HTTP integration, three architecture and nine frontend
utility tests. The affected single-item and library Playwright journeys passed, including mobile
cards, selective batch Apply, private exclusions, removal and archive/restore. An integration case
also verifies retained batch reads after the library exceeds inference admission. Portal/E2E type
checks, API drift, EF migration-model checks, formatting and lint passed. Local migrations completed
and the Server, Hiring portal, identity provider and Worker are healthy; developer data was retained.

## Manual acceptance

1. Open Interview content, choose a criterion and create a manual question. Confirm its rubric
   is preselected. Remove an unused draft and confirm it disappears from the library.
2. In Draft several items, request three questions from a few notes. Refine an unwanted suggestion
   through chat, uncheck one item, and Apply. Only two named editable drafts should be created.
3. Open My exclusions: the unchecked suggestion should be retained privately. Start another batch
   and check that it offers different assessment angles. “Suggest again” reverses the preference.
4. Publish an adopted draft. Remove it and confirm archive status, retained publication/history,
   absence from ordinary results and explicit restoration. An old pending proposal should refuse
   Apply after its rubric or relevant library/exclusions change, until refinement refreshes it.
5. On mobile, check criterion cards, batch review controls, named draft links and the ordinary
   editor's Assistant/Definition switch. Unsent instructions must survive switching views.

Opening interview plan assembly is the next preparation layer; candidate briefs, scheduling,
favorites, content import and code execution/grading remain later work.


Preparation shortfalls now offer an explicit [material-authoring handoff](03-interview-preparation-implementation.md#preparing-missing-reusable-material)
into this existing library and bulk assistant. Review existing drafts/proposals first; publication
and returning to preparation remain explicit human steps.

## Discarding retained proposals

Discard closes the author's application review in the same transaction as its transcript entry
and reversible personal exclusions. It retains the proposal and checkpoint for inspection,
without resuming or rewriting native workflow state. An older workflow definition, a missing
checkpoint or changed sources therefore cannot prevent cancellation. Ownership, permissions,
expected version and review-state checks still apply; a closed review cannot be resumed. Apply
and refinement continue to require the matching native workflow definition and checkpoint.

## Contextual generation and navigation

Single-item and bulk generation accept an empty initial instruction. The application records an
explicit default request and supplies saved content/Background notes, the selected rubric,
kind/count, technology context and the existing library/exclusions through the normal workflow.
Refinement still requires a message. Apply remains explicit; generation creates no shared drafts
until adoption. These compatible defaults increment implementation provenance without changing
native checkpoint identities.

A question's return link leads to its criterion's interview-content workspace. Navigation from a
criterion retains that origin through publication views. For a direct link to multi-criterion
content, the editor offers each linked criterion rather than guessing an origin. Unlinked content
returns to the general library.
