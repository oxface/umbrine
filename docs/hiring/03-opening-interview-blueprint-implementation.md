# Opening interview blueprints

Implemented 4 November 2026 under the [blueprint behavior](02-assessment.md#reusable-plans-and-candidate-briefs).
This is the next significant Hiring increment after the [content library](03-interview-content-library-implementation.md)
and [timing/context metadata](03-interview-content-timing-and-scope.md). On 4 November the founder
accepted the initial assistant generation and Apply flow on a real Opening and approved the code.
The combined checklist below retains the broader manual scenarios; this acceptance does not
claim every listed scenario was exercised.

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
and rubric data are context rather than instructions. It may propose section objectives, ordering,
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

## Evaluation and verification

Commands are `pnpm evals:blueprints:{offline,smoke,regression,calibrate}`. They use the same generic
Gloaming suite runner and Microsoft native reports as other Hiring agents. Offline executes four
fixtures through the production graph with no provider calls. Regression covers balanced role
handoffs, a 45-minute constraint, a protected manual introduction and preservation of an unknown
section budget. Deterministic checks cover domain/reference admission, explicit total budgets and
exact protected sections. The task judge checks substantive assessment scope, time plausibility,
role sequence and boundaries against question scripts, named candidates and assessment decisions.

Four synthetic calibration controls cover a useful plan, unrelated objectives, fabricated candidate
decisions and an overrun of an explicit total. They matched the proposed labels; these initial
controls are not a human-calibrated release standard. The 4 November bounded run used 12 calls:
four Sol calibration calls and four production Terra generations with one Sol judgment each.
All passed. Native Microsoft HTML/JSON and Gloaming ledgers are retained under `.artifacts/evals/`:

- `861c24c61b4b41b6bb47d052f6731f99`: four offline fixtures, zero calls.
- `ecb6ec6b0925406f8920212fd295a72d`: four calibration controls.
- `d3b90aca08174aaa8d2416fe6fa4b8aa`: four judged production-model cases.

Unit cases cover budget uncertainty, offsets/handoffs, per-section counting, exclusions, retained
references and read-only values. PostgreSQL scenarios cover draft/history round trips, independent
versions, private restored refinement/adoption, stale manual/source refusal, source repair,
authority/tenant isolation and failures before/after a durable proposal. The isolated Playwright
journey covers actual OIDC/CSRF, manual autosave, warnings, refinement after reload, explicit Apply,
reordering and responsive presentation. Final verification passed 184 policy/unit tests, 219 PostgreSQL/HTTP integration tests and three
architecture checks. The seven blueprint integration cases passed again after service naming
alignment. The final browser run also verifies that all twelve schedule sections are accessible,
without accidental inheritance of the common table’s default page size. Portal builds/type checks,
browser type checks, native API drift and EF model consistency passed, along with format/lint.
Initial founder generation/Apply acceptance is recorded above; the broader manual checklist remains
available below. Local startup applied migration
`20261104025549_OpeningInterviewBlueprints`; read-only schema inspection confirmed both new tables,
and the backend/portals are healthy. This VM had exhausted its inotify instance limit, so this
local run uses process-local `DOTNET_USE_POLLING_FILE_WATCHER=1`. No system setting, other project
or persistent volume was changed.

## Combined founder acceptance

1. Open an existing Opening and its Interview blueprint tab. Create a 60-minute interview with
   PM introduction, technical assessment, PM discussion and candidate questions. Enter objectives
   and roles, link several assessment areas to the technical section and leave structural ones
   unlinked. Check autosave and reload.
2. Change a section's budget/order and inspect later offsets and handoffs. Try an unknown estimate,
   an over-budget plan and a newly uncovered criterion. Saving should work with clear warnings.
3. Ask the assistant to draft/refine the plan. Protect your introduction wording and budget;
   review the proposal, reload while pending, refine again and explicitly Apply. Background notes
   should remain unchanged. An intervening manual or Opening edit should make adoption stale.
4. Check Plan/assistant access and the section collection on mobile, then History for attributable
   saved/applied snapshots. Try Discard unsaved changes with a manual edit and verify its scope.
5. Revisit the recent question/exercise library: manual context/duration edits, a batch of questions,
   explicit Apply, exclusions, archive/removal and interviewer-specific technology notes. Test the
   shared Light/Dark/System preference and permission subgroups as convenient during this loop.

Actual candidates/CVs, named interview assignment, question selection, content-time feasibility,
organization/personal interview methods, interview capture and feedback remain subsequent slices.

## Review follow-up, 4 November 2026

The plan stays an independently saved form inside its Opening; requirements remain in Definition.
Background notes already carry one-off interview-method constraints, such as reserving at least
ten minutes for candidate questions. Reusable personal/organization methods remain a subsequent
slice. Initial drafting can use saved Opening/plan/notes alone; extra instructions are optional.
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

Verification after this follow-up: 187 unit tests and all 219 integration tests passed. The
focused Playwright journey passed on desktop and mobile, including blank initial instructions,
analysis remaining visible during Background notes autosave, refinement, Apply and history.
Four offline blueprint evaluations
passed with native reports and zero provider calls. Formatting, lint, portal/test type checks
and generated API drift checks passed. Direct OpenAI HTTP fixtures cover endpoint, bearer auth,
model selection and disabled response storage; the direct OpenAI smoke case subsequently passed with one Terra generation and one Sol judge
(two calls), retaining native reports under `2706d14fb5e944f4bb03688c75ae7111`.
The existing staged review snapshot was preserved; these follow-up edits remain unstaged.

## Founder checkpoint, 4 November 2026

After the relational migration sequence was repaired and verified on the persistent local database,
the founder reported that a first blueprint proposal from limited instructions closely matched
the intended result and was applied to a real Opening. The code was approved for checkpointing.
This confirms the useful initial generation/adoption path; it does not claim that all error,
mobile, exclusion and publication scenarios in the combined checklist were manually repeated.
The [storage record](03-relational-business-state.md#approved-persistent-local-application)
retains the migration and runtime verification evidence.
