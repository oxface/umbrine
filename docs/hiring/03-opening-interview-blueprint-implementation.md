# Opening interview blueprints

Ordered reusable interview areas, independent budgets, role handoffs and manual/native authoring.
[Blueprint behavior](02-assessment.md#reusable-plans-and-candidate-briefs) owns the product rules.

## Ownership and draft behavior

Each Opening has one independently versioned blueprint with a name, description, optional overall
minute budget, saved Background notes and ordered sections. Sections have stable identities,
titles, objectives, optional positive minute allocations, descriptive participant responsibilities
and links to the Opening's included criteria. A responsibility such as PM or technical interviewer
is not a permission role or named person. Structural introductions and candidate questions may
have no criterion links; a criterion can appear in several sections.

The blueprint lives in the Opening's Interview blueprint tab. Viewing requires Opening/source
viewing; editing and assistance require Opening maintenance. Registration, reviewer assignment,
technical administration or interviewer expertise grant no additional authority. The existing
Opening definition review does not implicitly approve a blueprint. There is no new publication
or candidate-readiness gate: complete and incomplete plans remain editable business drafts.

The editor composes shared Base UI/shadcn fields and controls with TanStack Form, the common
responsive TanStack Table collection, save feedback, global unsaved-change guards and the shared
assistant workspace. Authors open one section's details from its schedule, edit it, move it up/down
or remove it. Order remains authoritative; the schedule is not independently sorted. Mobile has
the same card collection and Plan/assistant switch. Discard unsaved changes explicitly replaces
only this plan and its Background notes after confirmation, preserving Opening definition state.

## Budgets, handoffs and source changes

A positive minute allocation measures the section, independent of its criterion count. The
schedule displays offsets and role handoffs in order; changing an earlier budget changes later
offsets. An unknown allocation makes subsequent offsets unknown. The review shows known allocated
minutes, unknown sections, over-allocation, remaining unallocated time when fully estimated,
missing titles/responsibilities and uncovered or unavailable assessment areas. Missing estimates
are uncertainty, not evidence that a plan fits. All these warnings are advisory and save normally.

New references must belong to the current included Opening scope. Existing references that become
removed/excluded can remain visible in a manual draft for explicit repair; they produce warnings
and do not silently move to another criterion. New foreign references are refused. AI proposals
admit only current included references. A saved source fingerprint covers the Opening's version,
requirements and resolved source content. Opening changes display a source-change notice; saving
against the observed current source acknowledges review without automatically changing sections.

Blueprint versioning is independent from Opening authoring. Writes serialize on the parent
Opening, lock selected definitions, recheck source/version and commit typed audit snapshots in the
same transaction. The current [relational mapping](03-relational-business-state.md) stores plan
scalars on the blueprint and ordered sections/criterion links in tenant-owned child tables. DTOs
project copied/read-only values. Versioned conversation proposals retain typed JSONB documents.
The module owns its migration, tenant guards in both save paths and runtime grants.

## Native authoring and review

The standalone blueprint agent receives the saved Opening requirements, saved blueprint,
Background notes, current instruction and (on refinement) its latest pending proposal. Opening
and rubric data are context rather than instructions. Refinement resumes the working history and
supplies that proposal only while the Opening source fingerprint is unchanged. After a source change,
such as an unlinked rubric, it starts a fresh native session from the currently resolved and
authorized Opening, so retained rubric text never reaches the provider again, even after the author
loses criterion viewing. The visible transcript is retained but not replayed. It may propose
section objectives, ordering,
budgets and role handoffs; it cannot change criteria, select named participants/library questions,
assess a candidate or publish content. A narrow edit preserves protected sections and unknown
estimates. Saved Background notes change only through explicit human edits.

The graph composes the existing `ReviewedDraftWorkflow` with native MAF agent binding and typed
review ports. Native start/resume, EF working history, checkpoints and versioned visible transcript
use the established Gloaming packages. Technical executor events stay in diagnostics; the user
sees preparing/drafting/review/applied/discarded/failed and retained proposals. No new orchestration
loop, checkpoint format, tool wrapper or cross-assistant context adapter is added.

Proposals/conversations are private to their human author and organization. Conversation mutations
serialize with expected versions; generation writes no business blueprint. Apply checks the saved
blueprint and observed source, resumes native acceptance without a model call, and commits content,
provenance, transcript and selected native head atomically. Stale proposals cannot overwrite newer
manual edits or changed Opening requirements. Failed generation/refinement rolls back advanced
working state and retains an attributable visible failure without losing the previous durable head.

Current definition is `opening-blueprint-authoring-v1`, prompt/schema `opening-blueprint-v1`.
Generation uses the production Terra selection, 32,768 output tokens and low reasoning; the normal
provider timeout is 900 seconds. Human authority and organization allowance remain enforced.

## Service and proposal boundaries

The plan stays an independently saved form inside its Opening; requirements remain in Definition.
Background notes already carry one-off interview-method constraints, such as reserving at least
ten minutes for candidate questions. Reusable [organization/personal methods](03-conversational-preparation-implementation.md) are available. Initial drafting can use saved Opening/plan/notes alone; extra instructions are optional.
Refinement still requires an instruction. The server records the explicit default drafting request
in visible history rather than storing an empty user entry.

The saved budget/coverage analysis stays visible during autosave, labelled as the last saved
analysis while edits are pending. Shared shell activity observes initial reads, excluding background
refreshes. Discard is adjacent to save status and appears only with unsaved edits or recovery errors;
it replaces local edits with the persisted plan/notes and does not undo earlier autosaves.
Opening type changes use an accessible edit icon beside the selected type.

The storage preference was clarified after the initial review: static business records use relational
columns/tables, including blueprint sections and links. The [relational increment](03-relational-business-state.md)
also covers existing criteria, Openings, content/exclusions and interviewer qualifications. Flexible
versioned AI/audit documents retain JSON. There is no runtime legacy-state/provider bridge.
