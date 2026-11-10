# Candidate interview preparation

Implemented 5 November 2026. This is the manual and native assisted candidate-specific preparation increment from
[assessment behavior](02-assessment.md#reusable-plans-and-candidate-briefs), following
[candidate sources and briefs](03-candidates-and-briefs-implementation.md). It does not imply
completion of interview scheduling, independent feedback or hiring decisions.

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
the candidate case’s attributable history.

Selecting someone is preparation data, not an invitation or a permission grant. Existing
creator/view-all case isolation remains in force. Preparation remains a preparer-owned workspace. The separate
[interview-session increment](03-interview-session-implementation.md) adds explicit session sharing
and private notes without granting candidate-case access. Independent submitted contributions remain
subsequent work. Shared candidate sources and private assistant
transcripts are not republished by this operation.

## Selection and feasibility

Eligibility requires an active Opening-pool participant, a published, unarchived content revision
and at least one section criterion whose exact rubric revision is linked by that material and
covered by that person’s current confirmed qualification. Technology text remains descriptive;
`.NET` in notes does not qualify someone automatically. The picker defaults to the latest published
revision, while an existing selection retains its explicitly chosen immutable revision.

A registered person’s linked application account supplies their personal exact-item exclusions.
An exclusion removes the option for that person, not for every participant. Private exclusion
reasons and ownership data are never returned. An unlinked Personnel identity has no application
account’s exclusion set. The assistant avoids equivalent prompts within its proposed guide.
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

## Manual baseline verification

The increment has deterministic policy tests and PostgreSQL service tests for persistence/audit,
version/source conflicts, exclusion privacy and tenant/archive refusal. The isolated Playwright
journey exercises named assignments, published selection, explicit save, warnings/history,
mobile layout/discard and refusal to read another author’s case. Verification completed:

- Solution build and portal/E2E type checks passed; generated OpenAPI types match.
- All 226 deterministic unit/policy cases and all 262 PostgreSQL integration cases passed.
  The five preparation integration cases passed again after the final source-removal fix.
- The final isolated desktop/mobile Playwright journey passed, including named audit snapshots,
  saved selection, discard and private-case refusal. Screenshots were visually inspected.
- Formatting, lint, documentation links and EF model/migration consistency checks passed.
- The local finite Migrator completed on 5 November at 09:52 UTC with exit code zero.
  Migration history, the three tables and read access under `umbrine_customer` were checked in
  a read-only transaction. Existing business values were not changed.

A subsequent [resource-pressure investigation](../../orchestration/README.md#shared-vm-verification-resources)
found shared task-limit exhaustion during the verification window, including Aspire thread/process
creation failures. Heavy verification is now explicitly serialized. This supplements the original
startup observations; it does not turn a failed browser attempt into a test pass.

Earlier browser attempts encountered prepared-account startup/sign-in failures, and an initial
assertion used a button selector for a history heading. The selector was corrected; the final
run passed after compilation and other suites finished. No infrastructure reset or timeout
increase was used. That manual baseline made no inference calls and did not establish founder manual
acceptance. The assisted follow-up is described below.

## Native assisted preparation

The next increment adds **Draft with AI → Refine → Apply** through the shared assistant workspace,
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
level guidance. New selections must have been read in that turn; retained previous selections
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
Existing history reduction (24 turns/128K estimated tokens), allowance and explicit adoption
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
pnpm evals:preparation:offline
pnpm evals:preparation:smoke
pnpm evals:preparation:regression
pnpm evals:preparation:calibrate
```

Verification on 5 November:

- Solution build, all 230 policy/unit cases, all 267 PostgreSQL integration cases and three
  module-boundary cases passed. All ten preparation integration cases passed again after
  including candidate-profile versions in the source fingerprint. EF model/history checks passed.
- Portal/E2E type checks passed. The isolated desktop/mobile journey passed Generate, restored
  review after reload, Refine, Apply, both attributable saves, view switching, manual discard and
  private-case refusal. The final screenshots were visually inspected.
- The final eight-case offline production-graph run passed with zero provider calls. Its native
  reports are under `.artifacts/evals/a2cf3803ca4a4a0cbe5d647102a34142/`.
- Sol matched all six fixed calibration expectations (six calls; run
  `d5a7ea20b0ab403f944800ea8261dfa6`). Terra passed the `known-shortfall` production-graph smoke
  with the Sol judge (three generation/tool-cycle calls plus one judge call; run
  `46cd6bea81d144f69c75419ebbd89d63`). Both retain native HTML/JSON reports under `.artifacts/evals/`.
  This is bounded live evidence, not a full live regression pass or founder acceptance.

The initial browser attempts found a prepared-account full-load timeout, the missing workforce
allowance fixture, and assertions that did not account for the default tab after reload or the
second audit entry. The fixture now uses DOM readiness plus its existing sign-in/account checks
and funds only its disposable organization through the normal staff API. Assertions were
corrected; the final run passed. No local reset, credential automation or timeout increase was
used. The local AppHost was left stopped; normal startup runs the new forward migration before
runtime hosts.

The subsequent [interview-session increment](03-interview-session-implementation.md) delivers
explicit participant sharing and private during-interview notes. Organization/personal method
libraries, scheduling and submitted independent assessment remain separate slices. Preparation
uses existing notes for conversational preferences and does not create a method library.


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

### Verification and focused acceptance, 5 November 2026

The solution build, 248 policy/unit cases, 276 PostgreSQL integration cases, three architecture
cases and eleven frontend utility cases pass. The full database runner also completed with a
clean exit. Formatting, lint, portal/browser types, generated API drift and EF migration/model
checks pass. The existing bulk-library journey passes after the form-defaults change.

The isolated preparation journey passes desktop/mobile screening rejection and reconsideration,
reason validation and history, review-first material handoff, exact-revision/budget prefill,
proposal recovery after reload, Apply, individual publication and return navigation. It verifies
that the published question becomes eligible while the remaining drafts do not, explicitly
reviews changed sources and exercises manual discard. A punctuated section key covers the
handoff route's admission rules. Screenshots under `.artifacts/hiring/preparation/` were visually
inspected. These checks use deterministic inference; no live model calls or quality claims were
added. Existing production workflows and their evaluation targets are reused unchanged.

The browser checks caught and resolved prefill defaults being reset by the form and a test that
needed to review changed case sources before editing. One isolated startup retry encountered a
random Mailpit port collision; the subsequent completed journeys passed. A final review aligned
handoff key validation with the blueprint's existing nonblank/100-character rule.

Read-only Aspire/database checks confirm the local stack is healthy and migration
`20261105180158_ScreeningDecisions` is present with all eight columns. No developer data was reset
or business records modified. New changes remain unstaged; the owner's staged snapshot is
unchanged. Founder acceptance for these additions remains pending.

1. From a gap in the saved preparation or a pending proposal, choose **Prepare material**. Check
   existing Library drafts and the assistant's saved proposal before starting another conversation.
2. Choose **Use preparation settings in a new conversation**. Confirm the selected rubric revision,
   shared section budget and optional technology context; edit them or select an exercise as needed.
   Generate/refine and Apply selected suggestions, then review and publish their individual drafts.
3. Return to Preparation, review changed sources and save/refine or manually select the published
   material. Unpublished drafts must remain unavailable; warnings must continue to show real gaps.
4. With **Record Hiring screening decisions** granted through an organization role or direct grant,
   use the brief tab to reject with a reason, reconsider with another reason and inspect both
   decisions and their evidence in History. Shared Candidate and other Opening cases must be unchanged.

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

The grouped-material Playwright journey passes on desktop and mobile with deterministic inference.
It verifies moves in both directions, retained notes/interviewer/revision, persisted backup state,
changed time/criterion coverage after saving, proposal application, history, mobile controls and
discard. Fresh desktop/mobile screenshots were visually inspected. Portal/browser-test type
checks, lint and formatting also pass.

The earlier attempt stopped at its isolated 5 GiB cap and was recorded as failed. The completed
run used a dedicated window after the developer stopped Umbrine, with an 8 GiB/no-swap test scope,
1000-task cap and two CPUs. The native test reported one success and zero failures. The test scope
peaked at about 5.41 GiB, monitored VM-wide available RAM stayed above 11.71 GiB, and no scope OOM,
task-limit refusal or pressure cancellation occurred. Temporary containers/processes were cleaned
up; Full Party was untouched. The [shared-VM guide](../../orchestration/README.md#shared-vm-verification-resources)
records the resource policy and earlier failure evidence.
