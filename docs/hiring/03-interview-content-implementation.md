# Reusable interview content

Reusable questions/exercises with criterion revisions, multi-level guidance, manual/native authoring
and explicit publication. [Content rules](02-definitions.md#questions-exercises-and-interviewer-guidance)
own business meaning; [candidate preparation](03-interview-preparation-implementation.md) selects
material for actual participants.

## Library and editor

Hiring's Interview content library contains Questions and Practical exercises, with name search,
kind/state filters, name/publication sorting, server pagination, shared TanStack Table desktop rows,
mobile cards and local column preferences. Navigation keeps Openings and Interviewer registry ahead
of reusable definitions. Create/open actions use the existing portal route and shell conventions.

One editable draft contains a kind, name, candidate prompt/instructions, optional Background notes
and separate interviewer guidance: concepts, positive signals, red flags and follow-up probes.
TanStack Form and shared Base UI fields retain incomplete drafts through debounced autosave; the
existing acknowledgement pattern preserves newer edits while an earlier save response returns.
The shared assistant workspace switches between editor and conversation on mobile without remounting
or losing unsent text. History and dated published revisions use the existing shared components.

Each item links explicit Criterion revisions. The reused paged/debounced picker excludes already
selected criteria. New links preselect the current draft, otherwise the latest published revision;
existing links stay pinned. Authors can switch revisions in place and add optional per-level answer
evidence and follow-up probes. One question can probe several levels through answer depth, without
a separate question score or assessment ceiling. Absent/retired keys remain visible for correction.
Drafts can reference draft criteria. Publication requires a name, useful prompt, at least one
published Criterion revision and valid guidance keys. Publication never publishes dependencies.
New revisions copy the previous content/references; published content remains immutable.

## Authority, persistence and source consistency

Business permissions `hiring.interview-content.view` and `.maintain` are separate from Criterion
maintenance and technical administration. Maintenance includes content viewing; resolving linked
rubrics also requires Criterion viewing. Assignment to an interviewer pool is not an access grant.
History retains accepted revision snapshots and source-conversation provenance. Private assistant
conversations remain readable only by their author even when another maintainer can edit the item.

The initial slice introduced `interview_content`, `interview_content_revisions` and
`interview_content_conversations` tables. Module migrations/runtime grants provision them. Content revisions
use [relational business storage](03-relational-business-state.md), while versioned proposals retain native EF JSONB mapping;
opaque MAF checkpoints and working-history snapshots use the Gloaming stores. Native tenant save
guards cover both save paths, and published revision changes are rejected before persistence.
No compatibility bridge, backfill or developer data reset is required.

An item version guards business edits. A source fingerprint captures the exact selected rubric
content/publication state and level guidance. Apply and publication lock selected
Criterion aggregates, re-resolve sources and refuse stale input before committing. The assistant
never creates criteria, revises rubrics or changes the item's kind/references. Its typed proposal
contains text and per-level guidance; validation requires exactly the selected Criterion identities
and revisions and valid rubric keys. Apply preserves Background notes, kind and selected references.

## Native assistant and evaluation

The dedicated content author uses Terra by default, low reasoning and a 32,768 output-token
allowance. Provider configuration, timeout, organization allowance and working-context retention
follow the [inference guide](../architecture/implementation/03-inference-evals-implementation.md).
The graph is native input preparation → bound agent → typed response/domain validation → typed
human-review port. Refine supplies current human edits and selected rubrics; Apply and Refine
resume the shared typed `AuthoringReviewExecutor<TInput, TProposal>`. Discard closes the application
review without advancing the retained checkpoint, so changed sources, unavailable providers or
a changed graph definition cannot block cancellation. The authoring graphs use that
native executor; their graphs explicitly own whether Accept ends the run or loops back to review.
MAF owns scheduling, request ports and state/checkpoints. Native graph versions change with these
contracts; no legacy conversation bridge is supplied. Gloaming persists checkpoints, EF working
history and the independent complete visible transcript. Failed inference rolls back advanced native state and records a safe visible
failure while retaining the previous committed head. Technical executor traces remain diagnostics.

The evaluation suite runs the production graph to its review port. Deterministic metrics check
domain admission and explicitly protected human fields. A separate semantic judge evaluates rubric
relevance, actionable exercises, useful guidance, source fidelity and prompt/guidance separation.
The seven fixed judge controls include irrelevant content, a discussion substituted for an exercise,
expected answers leaked into the candidate prompt and Strong guidance flattened to Basic evidence.
They test the judge's sensitivity, not just whether it accepts a happy path. Native Microsoft HTML/JSON reports and Gloaming ledgers are retained.

Use `pnpm exec nx run repository:evals-offline:interview-content` for offline fixtures.
The corresponding `evals-smoke`, `evals-regression` and `evals-calibrate` targets use the same
`interview-content` configuration.
The live regression uses the agent's configured model rather than an implicit comparison matrix;
judge/model overrides follow the common evaluation commands. `strict` is consumed by the Microsoft
OpenAI adapter for structured schema adherence; it is provider-specific, not a Terra/Sol setting.
