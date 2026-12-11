# Interview content browsing and bulk authoring

Criterion-first reusable-content browsing, native bulk drafting, personal exclusions and removal.
[Definition behavior](02-definitions.md) owns the business rules.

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

An exclusion is not an alternate read path. Excluding saved content resolves its working revision's
linked criteria through the ordinary Criterion-authorized reader, so a member who cannot read that
revision cannot snapshot it. The list returns a snapshot that links criteria only while its owner
can still view criteria; otherwise the entry carries no content, only its identity, the owner's own
reason and date, and it remains restorable. Assistance context is unaffected: it is assembled only
after the selected criterion sources resolve for the same author.

## Bulk drafting and native composition

The criterion workspace offers Library, Draft several items and My exclusions tabs. Maintainers
select an exact rubric revision, Question or Practical exercise, 1–10 items and Background notes.
Those settings remain fixed during the conversation; New conversation starts another scope.
Chat instructions refine the proposals. Apply creates only checked items as independent drafts;
publication remains an explicit separate action. The retained Created drafts queue shows saved prompts
and expandable interviewer/rubric guidance, with selection and **Publish selected drafts** in place.
Each question uses its reviewed record/source versions and its own publication transaction. The queue
shows successful publications and individual failures; stale or invalid drafts can be reloaded and
reviewed again. Publication never fetches a newer version and silently adopts it. Draft-only adoption
and individual editor links remain available. Mobile uses the same shared assistant presentation
rather than a bespoke interaction model.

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
Refinement resumes the working history, and a batch also supplies its latest proposal, only while
that fingerprint is unchanged. After a source change, such as an unlinked rubric or a library item
that was deleted, the refinement starts a fresh native session from the current sources without the
earlier proposal or turns, so removed text never reaches the provider again. The visible transcript
is retained but not replayed.
The library lock serializes short business/exclusion writes, not model generation.

Hiring owns typed JSONB proposal documents, [relational exclusion snapshots](03-relational-business-state.md) and the additional
`interview_content_batches` and `interview_content_exclusions` tables. Both native save paths
apply tenant guards. Batch reads/resumes and exclusions filter by owner in addition to tenant.
A batch Apply commits native review completion, selected drafts, audits, exclusions and its selected
head in one caller transaction. Failure rolls everything back; advanced sessions are discarded.
Provider failure retains the previous committed review and records a safe visible failure. No
compatibility migration, backfill or developer-data reset is introduced.

## Discarding retained proposals

Discard closes the author's application review in the same transaction as its transcript entry
and reversible personal exclusions. It retains the proposal and checkpoint for inspection,
without resuming or rewriting native workflow state. An older workflow definition, a missing
checkpoint or changed sources therefore cannot prevent cancellation. Ownership, permissions,
expected version and review-state checks still apply; a closed review cannot be resumed. Apply
and refinement continue to require the matching native workflow definition and checkpoint.

Reading retained work and acknowledging closure never admit new model input. Single-item and bulk
reads compute source staleness only for an open review, and an assistance context over the
200-entry bound marks that review stale instead of failing the read. A discard therefore returns
the closed review, and its transcript stays readable, however large the library or the author's
exclusions grow. Generation, refinement and Apply keep strict source admission and refuse an
oversized context.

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
