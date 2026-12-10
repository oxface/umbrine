# Candidate interview preparation

Candidate-specific participant/material selection, saved blueprint snapshots and native assistance.
[Preparation behavior](02-assessment.md#reusable-plans-and-candidate-briefs) owns the business rules.

## Delivered flow

A visible candidate case has an **Interview preparation** tab when its viewer can also view
the interviewer registry and interview-content library. The preparer assigns available people
from that Opening’s pool to ordered blueprint sections, then selects published questions or
exercises for a particular assigned person. Structural sections can have participants without
library material. The paged, searchable picker shows duration and descriptive technology context.
Selected material opens its exact published revision.

The manual form uses shared Base UI controls, TanStack Form and the shared TanStack Table
collection, including mobile cards. Save is explicit: the user can assemble assignments before
committing them. Shared save/error feedback and the global unsaved-change guard apply. Discard
requires confirmation and restores the last saved preparation. Each successful save appears in
the candidate case’s attributable history. Every case-history reader sees that a preparation was
saved, by whom and when. Its snapshot (participants, selected material, selection and delivery
notes) follows the Preparation tab's audience: the server returns it only to viewers who can also
view the interviewer registry and interview-content library, and otherwise withholds it. The
check uses current grants, so revoking either one hides earlier snapshots as well; the stored
audit is unchanged.

Selecting someone is preparation data, not an invitation or a permission grant. Existing
creator/view-all case isolation remains in force. Preparation remains a preparer-owned workspace. The separate
[interview-session implementation](03-interview-session-implementation.md) owns explicit session sharing
and private notes without granting candidate-case access. Independent submitted contributions
follow the [assessment publication rules](03-interview-assessment-drafts-implementation.md).
Shared candidate sources and private assistant
transcripts are not republished by this operation.

## Selection and feasibility

For a workflow activity, preparation also shows the Opening blueprint’s pinned
question revisions. Choosing the first eligible participant in a section proposes its
matching kit questions. Existing preparations can explicitly add kit questions with a single
eligible assignee. Registration, pool changes, and qualification changes can be made within
preparation. Source changes still require review before saving an existing preparation.
[Workflow interview plans](02-recruiting-workflow-proposal.md#opening-requirements-and-reuse-of-interview-blueprints)

Eligibility requires an active Opening-pool participant, a published, unarchived content revision
and at least one section criterion whose exact rubric revision is linked by that material and
covered by that person’s current confirmed qualification. Technology text remains descriptive;
`.NET` in notes does not qualify someone automatically. The picker defaults to the latest published
revision, while an existing selection retains its explicitly chosen immutable revision.

A registered person’s linked application account supplies their personal exact-item exclusions.
An exclusion removes the option for that person, not for every participant. Private exclusion
reasons, ownership data and the exclusion records themselves are never returned. The eligible-material
list is nevertheless person-specific: it accepts one pool participant and filters their exact
exclusions in `InterviewPreparationService.ListMaterialsAsync`. A reader of the private case who
knows the other eligibility conditions (active pool membership, published material, linked criterion
revisions and the person's confirmed qualification) can therefore infer that the selected person
excluded an item when it is absent from their list but would otherwise qualify. v1 accepts this
inference; the exclusion records and reasons stay private. An unlinked Personnel identity has no
application account’s exclusion set. The assistant avoids equivalent prompts within its proposed guide.
It receives only positive eligibility, so it cannot compare new paraphrases against another
participant’s hidden exclusions. Exact saved exclusions are enforced; semantic private-preference
matching is not guaranteed.

Checks on the saved preparation remain advisory:

- Missing/unavailable participants and qualification gaps.
- Available eligible material with known time below the section allocation.
- Unknown duration counts, kept separate from known minutes.
- Selected time over the section budget, and intended criteria without selected material.
- Selected material that has become unavailable, and repeated items across sections.

An item linked to multiple criteria contributes its duration once. Repeated selections across
sections contribute selected time to their first section only. Available time is calculated per
section from distinct current items, not as a globally packable schedule. Unknown estimates are
uncertainty rather than evidence of adequate time. Structural sections have no material-time
requirement. These checks cannot prove that an interview will cover every topic or fit exactly;
conversation depth and follow-ups remain human planning decisions.

The [conversational preparation increment](03-conversational-preparation-implementation.md) adds
per-use guides/budgets and interview-method instructions. Ordinary spare selected time is shown
without a shortfall warning; insufficient eligible inventory remains a separate advisory check.

The current checks describe the saved preparation, with an explicit prompt to save when the
editable selection differs. No shared questions are generated, changed or published implicitly.

## Persistence and source changes

The Hiring module owns `interview_preparations`, `interview_preparation_sections` and
`interview_preparation_materials`, added by migration
`20261105093540_CandidateInterviewPreparation`. Fixed-shape state uses relational columns/children;
participant IDs and criterion identifiers use PostgreSQL primitive value collections. Ordered
sections retain their blueprint text/budgets and selected published material references. Module
provisioning grants the customer Server access to the new tables.

The preparation has an independent optimistic version. A source fingerprint captures the current
case and candidate-profile versions, resolved Opening/blueprint, pool qualifications/availability and relevant published
material/exclusions. Save checks both versions inside a serializable transaction and commits
business state and case audit together. PostgreSQL serialization conflicts become normal record
conflicts. Editing preparation does not change the case’s screening/brief version.

A source change retains the saved snapshot and displays a notice. **Use current blueprint and
review selections** explicitly adopts current sections, retaining assignments for matching section
keys and dropping removed sections. Saving then captures the current blueprint and sources.
Existing unavailable selections remain inspectable/removable and produce warnings; the same
reference cannot be newly added or reassigned through the retention exception. Case archive
prevents preparation writes while preserving reads/history.

## Native assisted preparation

**Draft with AI → Refine → Apply** uses the shared assistant workspace,
including desktop full-width views and the mobile editor/assistant switch. Initial instructions
are optional. Choose attending interviewers once to restrict the next proposal, or leave the
selection empty to suggest people from the active Opening pool. Section assignments remain
editable after Apply. Changing the attendee restriction requires refinement before adoption.

The native agent uses the current blueprint, Opening targets, selected candidate sources, brief
and saved guide. A stale brief is explicitly identified. Candidate statements remain unverified;
preparation does not score ability or decide progression. Descriptive technology context helps
choose suitable material without becoming a deterministic qualification or candidate requirement.

Read-only native tools search eligible published material by section/person (ten items per page,
with known/unknown duration totals) and read exact revisions including prompts, follow-ups and
level guidance. A request makes at most ten native model calls (`MaximumModelCalls`); the
Opening and Opening type assistants' [per-request ceilings](03-authoring-composition.md#evaluation-and-verification)
sit beside it. New selections must have been read in that turn; retained previous selections
still undergo current eligibility checks. Tools expose positive eligibility without private
exclusion ownership/reasons or private authoring notes. They cannot create, revise or publish
shared library content. Missing material produces a gap and an explicit suggestion to author it
separately, rather than hidden generation.

Proposals contain a summary, section participants, delivery notes and exact material references
with selection rationale. Optional backups are marked separately and do not contribute planned
time or planned coverage. Deterministic checks accompany the proposal; timing/coverage remain
advisory, not proof of a complete interview or an exact schedule. Manual edits use the same fields
and save rules.

`InterviewPreparationWorkflow` composes the existing native reviewed-draft graph. MAF owns tool
execution, the human review port, refinement cycle and checkpoint traversal. Gloaming supplies
EF working history/checkpoints, typed native start/resume and a separate visible transcript.
Refinement resumes the working history and supplies the previous proposal only while the case
source fingerprint is unchanged. After a source change, such as removed background, it starts a
fresh native session from the current case without the previous proposal; the visible transcript
is retained but not replayed. Existing history reduction (24 turns/128K estimated tokens),
allowance and explicit adoption
policies apply. Technical traces stay in diagnostics; visible instructions/proposals/progress
stay in the private conversation.

Migration `20261105112649_InterviewPreparationAssistance` adds relational delivery-note,
backup and rationale fields plus `interview_preparation_conversations`. Versioned proposals use
typed JSONB in the conversation; the applied business guide remains relational. Apply rechecks
case/source and guide/conversation versions, active attendees and exact material eligibility in
a serializable transaction. Guide, audit, visible completion and selected native checkpoint
commit together. Failed refinement retains the previous durable review head and proposal.

The `hiring-interview-preparation` evaluation target runs the production graph on Terra by
default, with its native tools and typed output. Eight synthetic scenarios cover known shortfall,
unknown durations, empty eligible library, optional backups, OR technologies and preservation of
human notes during refinement, panel coverage and equivalent-question avoidance. Deterministic admission checks exact section/participant/material
references; a separate Sol judge evaluates source fidelity, useful complementary selection,
coverage/timing honesty, refinement and absence of hiring conclusions or hidden library writes.
Six fixed positive/negative calibration outputs exercise false readiness, fabricated library
work and counting backups as scheduled time. Reports and metric/usage metadata remain native
Microsoft evaluation reports through Gloaming; no keyword quality gate is substituted.

Each generated scenario is capped at ten provider calls plus one judge; calibration uses six
judge calls and no generation. Offline runs make zero provider calls and do not establish model
quality. Run only the affected target during development:

```bash
pnpm exec nx run repository:evals-offline:preparation
pnpm exec nx run repository:evals-smoke:preparation
pnpm exec nx run repository:evals-regression:preparation
pnpm exec nx run repository:evals-calibrate:preparation
```

The [session workspace](03-interview-session-implementation.md) provides explicit sharing, private notes and the shared clock. Organization/personal methods guide preparation; calendar scheduling and internal feedback collection remain deferred.

Focused commands:

```bash
pnpm test:unit --filter-class Umbrine.InferenceTests.Hiring.Preparation.InterviewPreparationRulesTests
pnpm test:integration --filter-class Umbrine.IntegrationTests.InterviewPreparationTests
pnpm test:e2e --environment Playwright__Test=interview-preparation.spec.ts
```

## Preparing missing reusable material

Feasibility shortfalls and empty proposed sections link to the corresponding criterion's existing
Interview content library. Safe route identifiers retain the source case/section and offer a
return to its Preparation tab. The library remains the first view: check saved drafts, then the
existing bulk assistant for pending proposals before requesting more material.

“Use preparation settings in a new conversation” explicitly selects the exact criterion revision,
target label, reusable section objective and shared section budget, plus active, reviewed
interviewer technology context. These remain editable ordinary bulk-authoring settings. The
section budget is shared across its criteria, not assigned to every question. Candidate CV,
screening, brief and private delivery notes are never copied into reusable authoring input.
Normal preparation reads enforce source-case access; URL text supplies no trusted content.

Following the link or using its settings makes no inference call and creates no draft. Existing
pending proposals remain stored until explicitly applied/discarded. Apply uses the existing bulk
authoring workflow and creates individually reviewable drafts; each needs ordinary publication
before it is eligible in preparation. Return to Preparation, refresh its sources and refine or
manually select newly published material. There is no automatic cross-workflow acceptance or
library authoring inside the preparation agent.

## Review usability

Content is the default authoring view; Split view and Assistant remain available. Saved
preparation warnings have a summary above the sections and a shortcut to **Preparation checks**.
Unsaved selections show a reminder to save before interpreting the checks. Applying a proposal
updates those same saved checks; warnings remain advisory rather than blocking adoption.

When exactly one active interviewer is selected in a section, new material is assigned to them
automatically. Multiple active selections require an explicit assignee; no active selection
prevents adding material. Existing material assignments stay visible.

### Section coverage and material selection

Each section displays saved known material minutes against its budget, the remaining/extra known
minutes, and the number/names of criteria covered or missing. Coverage requires planned,
non-backup material aligned to the exact criterion revision and its assigned participant's
confirmed qualification. Unavailable or excluded material cannot establish coverage. Repeated
material counts in its first section only. A question linked to several criteria counts once in
time and once for each eligible criterion; linkage is not proof of sufficient assessment depth.
Unknown durations remain explicit. Unsaved edits replace the section summary with a save reminder.

Each interview section groups its selections into **Planned material** and **Backup material**.
Backups are alternatives for that same section and retain their interviewer, exact material
revision and selection notes. **Move to backup** and **Move to plan** move the existing selection
between groups without changing the shared library item. New selections start in Planned material.
Save persists the move and recalculates time and criterion coverage; backups contribute neither.
Assistant proposal previews and saved history show the same two groups. Empty groups remain
visible in assessment-section editors so it is clear whether a section has reserve material.
Structural sections without selected material omit these groups.

**Selection notes** explain the choice or delivery of an item in this candidate interview; they
do not change the shared question/exercise. Section delivery notes apply to the whole section.

**Add material** uses a searchable, server-paged list of question/exercise cards with duration,
technology context and an Add/Added action. Search and pagination remain outside its single
vertical results scroller; there is no horizontally scrolling table inside the sheet.
