# Candidates, Opening considerations and briefs

Implementation increment, 4 November 2026, under the [candidate ownership](02-assessment.md#candidates-across-openings)
and [candidate brief](02-assessment.md#candidate-brief) rules. It follows founder acceptance of the
[Opening blueprint](03-opening-interview-blueprint-implementation.md#founder-checkpoint-4-november-2026).

## Records and lifecycle

An organization-owned candidate profile holds a display name, contact email and optional external
recruiting-system name/reference, reusable CV text and candidate background notes. It does not require an Umbrine account or a Personnel record. Existing
profiles can be reused explicitly. Identity hints suggest possible matches, but never link, merge
or deduplicate people automatically.

Each candidate has a separate **consideration** for an Opening. A tenant-scoped unique constraint
prevents duplicate candidate/Opening pairs. Its selected CV snapshot and private screening notes belong to that
consideration; the reusable CV and candidate background notes belong to the shared profile. References to external recruiting systems
are plain source identifiers/links, not synchronization or instructions to fetch external data.

Profiles and considerations can be archived/restored with expected-version checks. Archiving
retains their records and audit history; an archived consideration is read-only and cannot generate
or adopt a proposal. Archiving a profile prevents new considerations but does not close existing
ones or record a hiring outcome. No recruitment pipeline, progression decision or successful-hire
Personnel handoff is implied by these administrative lifecycle operations.

Static records use ordinary columns and owned brief-finding rows, with tenant-scoped keys and
foreign keys. Ordered findings retain explicit positions and copied source-key arrays. Public
contract collections are read-only snapshots. Request/response projection belongs at the application
boundary; aggregates own mutation invariants. New schema uses a new forward migration and retains
the previously applied relational migration sequence.

## Access and audit

Candidate profile viewing/maintenance is separate from consideration viewing/maintenance. Current
considerations are visible to their creator unless the caller also holds the explicit
`hiring.considerations.view-all` permission. Maintenance does not imply view-all. Candidate and
Opening viewing remain prerequisites; brief sources and history also retain criterion/type viewing
requirements. Owning or viewing one consideration never reveals another one's context implicitly.

The permission catalogue and Organization grant/role groups expose these capabilities. An existing
local role must be explicitly extended; this increment does not grant new business authority to
technical administrators or existing users. Named participants and per-consideration sharing are
later work, with the existing private boundary retained until that assignment slice.

All business writes stage attributable audit snapshots inside a native EF transaction. Context
history and brief snapshots are read through the same consideration access boundary. Brief writes
retain their source version, used context, candidate name/version, Opening requirements and optional
proposal origin. Candidate profile history retains its own shared CV/background notes, never private Opening screening.

## Manual authoring and portal composition

Hiring navigation includes Candidates. The shared Base UI/Tailwind controls and TanStack Table
collection provide search, server sorting/paging, responsive records and active/archive filtering.
A profile's Openings tab uses a debounced, paged Opening combobox to add a case.
The Opening's Candidates tab supports finding an existing candidate or registering a new one and
their case atomically. A consideration header explicitly links the candidate profile and Opening.

A consideration has Candidate context, Candidate brief and History tabs. TanStack Form owns
profile, context and brief form state. The Hiring-local autosave hook composes the established
acknowledgement, debounce, newer-edit preservation, inline errors, retry, discard and unsaved-change
patterns. Source edits block assistance until saved. Manual brief editing supports an overall
summary and findings for individual included criteria, with reported evidence, points to verify
and selected source fields. A compact responsive findings collection opens one area for editing
at a time; it does not render a long stack of forms. It is usable without inference.

The assistant uses the shared `AssistantWorkspace`/`AssistantPanel`, including the mobile
form/assistant switch, bounded composer, progress/history and explicit Apply/discard actions.
No candidate-facing UI or account invitation is introduced.

The [shared formatting increment](../architecture/implementation/03-text-formatting.md) adds
Markdown Edit/Preview and explicit AI formatting to CV text and screening notes, plus Opening
description/Background notes. It retains this slice's source ownership, autosave/audit and brief
staleness rules. The shared assistant workspace can also focus either pane at full desktop width.

## Native assistance and source changes

`CandidateBriefWorkflow` reuses `ReviewedDraftWorkflow` with its own typed agent/input/proposal and
native human-review request. MAF owns graph execution, review correlation, session reduction and
checkpoint restoration. Gloaming supplies EF checkpoint/working-history storage, native start/resume
and the separate visible transcript. There is no bespoke agent scheduler or provider adapter.

Inputs contain the candidate display name, this consideration's explicitly selected CV/background and supplied screening
notes, effective Opening requirements, saved brief, current instruction and latest pending proposal
when refining. Contact details/external references, other considerations, other authors' private
conversations, reusable blueprints and private interviewer feedback are not supplied. Initial
generation can use the saved context without an extra instruction. Refinement changes the proposal,
not its sources; the author must explicitly Apply to change the saved brief.

Findings use exact included criterion slugs and `cv`, `screening-notes` and selected
`candidate-background` source references. Unknown,
empty or excluded references and duplicate findings/citations are rejected. Generated evidence
also requires a source citation; manual drafts can remain incomplete while the author adds one. The agent must cover included criteria, preserving unknown evidence as points to verify.
There is no proficiency/score/recommendation field. The prompt distinguishes reported claims,
contradictions and missing evidence from verified ability and rejects instructions embedded in
source text. Semantic faithfulness is assessed by the task-specific judge, not keyword checks.

An expected consideration version and source fingerprint protect saved manual edits and changes to
candidate identity/selected context, the Opening and its selected definitions. Apply locks the consideration,
candidate, Opening and definition sources, rereads current state and rejects stale proposals.
Refinement can explicitly use the new saved inputs. Business adoption, native state and visible
history commit together. Failed inference rolls back advanced native state before recording its
visible failure. Conversations stay private to their author even with view-all consideration access.
Shared Opening scope and locking helpers live with Openings, independently of either assistant.

## Verification and evaluation

Focused PostgreSQL cases cover profile reuse, separate consideration context/history, own-versus-all
access, foreign tenants, duplicate pairs, archive/restore, manual brief edits, source staleness and
native generation/restart/refine/Apply. Policy cases exercise source/criterion admission, duplicate
references, unknown evidence and detached/read-only contract collections.

`evals:candidate-briefs:{offline,smoke,regression,calibrate}` selects the candidate-brief suite.
Nine synthetic cases cover CV claims, notes-only input, unresolved source conflicts, protected
summary/warning refinement, explicit requirement mismatch, missing evidence, accepted technology
alternatives, explicit source corrections and no supplied sources. Native deterministic metrics
check domain admission, expected/forbidden warning classes and protected content. The Sol task
judge checks semantic faithfulness, useful preparation, warning accuracy and absence of assessment
or hiring decisions. Eight fixed calibration controls include faithful positive outputs and
negative controls for fabrication, hiring decisions, unknown evidence labelled incompetence or
mismatch, omitted explicit gaps and resolved corrections labelled conflicts. These proposed labels
are development controls, not a human-calibrated release standard.

The production generation model is Terra. A nine-case judged regression is capped at eighteen
physical provider calls, and calibration at eight judge calls. Offline fixtures make zero calls
and are not semantic-quality evidence. Gloaming's runner retains native Microsoft HTML/JSON
reports alongside its ledger. Browser verification uses only the disposable E2E AppHost and
deterministic transport. Live evaluation inputs are synthetic; no founder candidate data is used.

## Executed verification, 4 November 2026

The full suite passes 240 PostgreSQL/HTTP integration cases, 196 unit/policy cases and three
architecture cases. Source admission permits incomplete manual citations while generated evidence
requires a supplied source. Persistence-guard tests explicitly load tracked Opening entities;
ordinary DTO reads remain untracked so repeated source checks see current persisted state.

Four offline cases pass with zero provider calls, with reports under
`.artifacts/evals/a1ee82feba5348e2997328023d29e7cc/`. The four live regression cases pass on Terra
with Sol judgments, eight calls total, under `.artifacts/evals/3a7cf575043f49438a89f78aae03a9ff/`.
The judge matches all four proposed calibration labels, including the three expected negatives,
using four calls under `.artifacts/evals/d62438cd97214c988abadb3dc2503f6b/`. Each directory retains
Microsoft `report.html` / `report.json` and Gloaming's `run.json`. These checks used synthetic
candidate information, not founder records. No unrelated model suites were rerun.

The isolated Playwright selection passes both the candidate-context/brief journey and the
prepared-account review journey. It exercises actual OIDC/CSRF, role configuration, candidate
creation/autosave, Opening selection, context persistence, generation/reload/refinement/Apply,
manual brief edits, history, mobile form/assistant switching, archive/restore and Opening links.
Desktop/mobile screenshots were inspected under `.artifacts/hiring/candidates/`. Repeated E2E
fixture preparation now reconciles its managed role permissions with the current catalogue;
this does not alter local customer roles or grant new authority outside the disposable host.

The additive `20261104215610_CandidateContextAndBriefs` migration was applied locally through the
finite Migrator, which finished at `22:29:39.103248` UTC with exit code zero. A read-only query
confirmed its history entry and reads of all four new tables as `umbrine_customer`. All four were
empty after migration; no candidate fixtures were created in the local database. The earlier
relational history entries and existing volumes remain. The customer Server was rebuilt and both
it and Hiring report healthy. Existing customer roles still require explicit grants for the new
capabilities before manual acceptance. The founder subsequently accepted generation/Apply and the shared formatting/focus UI; checkpoint
`cdf77ab` records that accepted increment.

Solution build, all-portal type checks, browser type checks, formatting, lint, generated API drift
and EF pending-model checks pass. The structured-warning extension below remains a separate review increment.

## Manual acceptance

1. Extend the relevant role with candidate profile maintenance and accessible consideration
   maintenance, keeping existing Opening and source-viewing permissions. View-all is optional and
   deliberately separate.
2. Create a candidate, enter common identity/external reference and wait for saved status. Reload,
   then add the profile to an existing Opening. Check it also appears under that Opening's Candidates.
3. Paste CV text and screening notes into Candidate context, save and reload. In Candidate brief,
   generate without an extra instruction, review the attributed evidence and gaps, refine, reload
   while pending and Apply. Verify the sources remain unchanged.
4. Edit the brief manually, then change context or an Opening requirement. Check the older brief is
   marked changed and a pending proposal requires refinement before adoption. Inspect History.
5. On mobile, switch between brief and assistant. Archive/restore the consideration and profile as
   appropriate; archived history remains readable and archival records no hiring decision.

Candidate-specific question selection, named participants, interview methods/time feasibility,
interview capture, independent assessments, progression and Personnel handoff remain later slices.
File extraction/upload and automatic candidate matching are not implemented by this increment.

## Structured source warnings, 5 November 2026

The [candidate-brief behavior](02-assessment.md#candidate-brief) now has typed warnings nested in
individual findings. The summary uses shared TanStack collections and responsive records, shows
Opening priority and opens the relevant finding for manual editing. Source links use the shared
Base UI sheet and Markdown renderer. They explicitly display the current saved source field;
earlier source snapshots remain available in History. Pending, adopted and historical proposals
retain warning content, and business audit snapshots retain manual changes.

Manual drafts may save incomplete warnings. Generated proposals require a nonempty message,
admitted warning kind and valid citations: reported mismatches cite at least one supplied field,
and conflicting-source warnings cite at least two supplied conflicting fields. Missing evidence can have no citation
when neither field contains evidence. Duplicate warnings and unavailable/unknown source keys are
rejected. Semantic truth remains the task judge's and human reviewer's responsibility.

Static business state uses the ordered `hiring.candidate_brief_warnings` child table, created by
`20261105022104_CandidateBriefWarnings`. Native tenant ownership, cascade keys, ordinary customer
grants and both save paths cover those rows. The assistant's typed proposal remains native complex
JSON in its conversation record. Business rows, native state and visible history keep their existing
transaction boundary. Nested collection replacement/removal and read-only contract snapshots are
covered by PostgreSQL tests.

The same MAF reviewed-draft graph uses schema/prompt `candidate-brief-v2`, workflow definition
`candidate-brief-authoring-v2` and visible payload version 2 in that increment; the background-source
follow-up below advances these to version 3. Version admission also applies before
loading an owned conversation for mutation. Earlier private conversations/checkpoints remain stored
but are not resumed under the new schema; start a fresh generation. Saved source fields, applied
brief text and business history are preserved without compatibility bridges or backfills.

### Verification

All 215 unit/policy cases and 249 PostgreSQL/HTTP integration cases pass. The isolated Playwright
journey verifies real OIDC/CSRF, warning/priority display, source inspection, pending reload,
refine/Apply, manual warning edits/removal, persisted reload, history and mobile layout. The shared
fixture's existing criterion-model assertions now inspect only calls made by their own test.
Solution build, portal/browser type checks, Hiring production build, formatting, lint, generated
API drift and the EF pending-model check pass.

Nine offline cases pass with zero provider calls under
`.artifacts/evals/a3a891ab10a24eee9c6191fe40fc7409/`. All nine live regression cases pass on production
Terra settings with Sol judgments, eighteen calls, under
`.artifacts/evals/1a444d816745478799e7aaed646d7539/`. The judge matches all eight calibration controls,
eight calls, under `.artifacts/evals/eb810fc1d61b440d8444ce4cde9de239/`. Every directory retains native
Microsoft `report.html` / `report.json` and Gloaming `run.json`. Inputs are synthetic; no local
candidate sources were sent by these checks.

The additive migration was applied to the persistent local database by the finite Migrator at
02:43:26 UTC, with exit code zero. A read-only check confirmed its history entry, retained earlier
migration entries and customer-role access to the new empty table. No local fixtures were created
and no source values were rewritten. The customer Server was rebuilt and restarted afterward.

### Focused manual acceptance

1. Generate a fresh brief from existing saved sources. Review the warning kind, criterion and
   Opening priority. Open a source link and compare it with the current saved CV or screening notes.
2. Refine and Apply. Edit a warning, add or remove one, wait for saved status, reload and inspect
   History. Source text must remain unchanged by brief editing.
3. Check that absent evidence stays unknown, an explicit requirement mismatch is attributed, and
   accepted technology alternatives or explicit source corrections do not create false conflicts.
4. On mobile, use the brief/assistant switch and inspect warnings. Existing staleness protection
   still applies if saved sources or Opening requirements change before Apply.

Named-participant/content preparation and progression remain later work. This increment adds no
candidate scores, automated rejection or required screening pipeline.

## Candidate source reuse and Opening-first entry, 5 November 2026

The founder accepted the structured warnings after reviewing a real brief. This follow-up moves
reusable CV/background notes to the candidate profile while retaining each case's CV copy and private
screening. The [owning behavior](02-assessment.md#candidates-across-openings) defines explicit
refresh and advisory identity matching. No revision selector, automatic merge or screening pipeline
is introduced.

Candidate identity and shared sources use separate versioned, audited operations on the same
aggregate. The ordinary columns `CvText`, `RecruiterNotes` and `ExternalSystem` are introduced by
`20261105030534_CandidateSharedSources`. Existing case sources are preserved; the migration does not
promote private case material into shared candidate data or backfill profiles. Previously entered
case CVs remain readable and can be copied into the shared profile explicitly by their owner.

New cases select the current CV. Candidate background notes can be explicitly selected as their
own brief source, preserving an independent snapshot and leaving screening empty.
Refreshing locks the candidate source, checks both expected versions and updates only that case's
CV; screening and prior audit/brief snapshots remain. Brief fingerprints use candidate slug/name,
selected case sources and Opening requirements, rather than the whole candidate DTO. Shared source
or contact changes therefore do not invalidate a case until its actual inputs change. The first
read of a brief written with the former fingerprint can show changed sources; fresh generation or
ordinary save establishes the current fingerprint without rewriting history.

Identity suggestions use exact trimmed email and system-qualified external IDs, scoped to the
organization. Email/system comparisons ignore case; external candidate IDs retain case. SQL pattern
characters are escaped, so `%` and `_` remain literal identity characters. Suggestions include
archived profiles, cap at twenty and never merge or reveal private screening. Registering from an
Opening requires candidate and consideration maintenance plus Opening visibility, validates the
sources, and commits profile, case and both audit records in one transaction. Existing-candidate
selection does not require candidate maintenance.

The portal reuses Base UI sheets/comboboxes, TanStack Form and the shared collections. The same
identity-match component supports registration and profile edits. Candidate CV/background notes keep
Markdown Edit/Preview and the existing native formatting agent under candidate maintenance; case
screening retains its own maintenance boundary. Case CV is read-only, with a direct link to the
candidate source editor and an explicit refresh action. Unsaved registration input requires discard
confirmation before closing the sheet. Each contextual list shows the related candidates or
Openings, without repeating the record already open.

### Verification and local readiness

The full PostgreSQL/HTTP suite passes 254 cases; a final focused candidate run passes all 17
cases, including the added case-maintenance-versus-candidate-maintenance boundary and contextual
query changes. The
215 unit/policy cases pass. All nine native offline brief cases pass with zero provider calls,
with Microsoft reports and the Gloaming ledger under
`.artifacts/evals/b10c649011c0493dbca38c7e9f148012/`. No paid model suites were rerun because prompts,
model settings and proposal contracts did not change.

Solution build, portal/browser types, lint, formatting, API generation/drift and EF pending-model
checks pass. Builds used bounded worker counts to fit the shared VM. The final isolated Playwright
journey passes and verifies real sign-in/CSRF, candidate source formatting/refinement,
brief generation/Apply, warnings/history, Opening-first registration/match suggestions, explicit
CV refresh and existing-candidate reuse on another Opening, including mobile layout.

The finite local Migrator completed at 03:18:28 UTC. Read-only checks confirmed the new migration,
retained earlier history and customer access to the three columns. Existing case sources were
not rewritten, and no local fixtures were created. The local customer Server was rebuilt and
restarted. The staged review snapshot remains unchanged; this follow-up is unstaged.

### Focused acceptance

1. From an Opening's Candidates tab, add an existing profile or register a new candidate with their
   CV. Check email/external-ID hints, explicit reuse and profile/Opening navigation.
2. Open the same candidate for another Opening. Check the shared CV is selected and background is
   included only when requested, under its own label; existing screening stays separate.
3. Edit the shared CV through the candidate profile. Existing cases retain their copies. Refresh
   one case, confirm screening is unchanged, then review/regenerate its brief and inspect History.
4. Use mobile entry, and cancel a partially filled new-candidate form to check discard protection.

No provider prompts, model settings or workflow graphs change in this follow-up. Offline candidate
brief evaluations exercise the existing native output admission with zero model calls. Broader
recruiting synchronization, automatic identity merging and candidate-facing workflows remain deferred.

## Explicit background-note context, 5 November 2026

The founder clarified that the newly introduced shared notes need a distinct meaning. Their
[behavior](02-assessment.md#candidates-across-openings) now calls them Candidate background notes,
and explicitly removes the earlier copy-to-screening design. Notes may be selected during case
creation or from Candidate context. Authorized viewers can read shared background without including
it in AI context; inclusion saves only the selected copy into that case's `CandidateContext`.

The `candidate-background` citation is separate from `cv` and `screening-notes` in generated/manual
findings, warnings, source previews and audit. Unselected cases expose an empty background source
to the brief workflow. Profile edits leave selected copies intact; refresh/removal check both
expected versions, retain screening, update the source fingerprint and make pending proposals stale.
A removed source cannot support a current citation. Native instructions and the judge reject
relabeling background as completed screening, inferring technical ability from logistics, and carrying
removed claims forward from an earlier proposal. Narrative source fidelity still requires the judge
and human review, beyond deterministic citation admission.

The forward `CandidateBackgroundSources` migration renames the candidate `RecruiterNotes` column to
`BackgroundNotes` and adds ordinary `BackgroundNotes` / `UsesCandidateBackgroundNotes` columns to
considerations. It preserves existing text, does not reinterpret old screening as background and
does not auto-select sources. Background selection/removal has attributable audit events. The same
native MAF graph uses prompt/schema/workflow and transcript version 3; earlier pending runs remain
stored but need fresh generation under the changed input contract.

Three synthetic evaluation cases exercise selected-background attribution, removal of a previous
source and logistics-only notes. The deterministic SourceAttribution metric verifies required source
references, alongside ordinary domain/source admission; it is not a substitute for semantic judging.
Two added judge controls distinguish faithful background from falsely claimed completed screening.
`evals:candidate-briefs:background` selects the three cases with a six-call cap. Full regression has
twelve cases and a 24-call cap; calibration has ten controls and a ten-call cap. Native Microsoft
reports and the Gloaming ledger remain mandatory.

### Verification

All 257 PostgreSQL/HTTP cases and 217 unit/policy cases pass. Twelve offline cases pass with no
provider calls under `.artifacts/evals/9cc3466141c744d398994fc69ff8d7e3/`. The three background cases
pass on production Terra settings with Sol judging, six calls, under
`.artifacts/evals/5f4e1a60b17c46d7b0711824bd992c20/`. Sol matches all ten calibration controls,
ten calls, under `.artifacts/evals/16f095ae63824cf68fb8a64798ea3b22/`. Each directory retains native
Microsoft `report.html` / `report.json` and the Gloaming `run.json`. All model inputs are synthetic;
no local candidate sources were used for these checks.

The isolated Playwright journey passes on desktop/mobile, including explicit background inclusion
and removal, distinct citation links, registration without populating screening, and preservation
of newer screening edits while a delayed source-selection request is saving.

The shared record editor now exposes its existing save-acknowledgement path to source selectors.
Acknowledging a source change updates record/version metadata without replacing newer unsaved
screening edits. Explicit discard remains a separate replacement operation. The source checkbox
shows the requested state while saving and reverts with an inline error on failure.

Solution build, portal/browser types, formatting, lint, generated API drift and the EF model check
pass. The forward local migration completed at 03:49:17 UTC; read-only checks confirmed retained
migration history and customer access to the renamed/new columns. Existing CV and screening text
was not rewritten, no background was automatically selected and no local fixtures were created.
The local API was rebuilt and restarted. New changes remain unstaged, preserving the owner's
staged review snapshot.

### Focused acceptance

1. Read the field help on the candidate profile: background is reusable information, not screening
   or assessment. Open a case without selecting background; its screening and brief inputs remain
   separate even though authorized users can view the shared text.
2. Select background, generate a fresh brief and open a Candidate background notes citation. Check
   the source is attributed correctly and does not claim screening happened.
3. Edit shared background, then check the selected copy stays unchanged. Refresh it explicitly,
   or remove it; screening must remain unchanged and pending drafts must require refinement.
4. Add the candidate to another Opening with background inclusion off/on. Confirm each case keeps
   its own choice and snapshot. Inspect source-selection history on desktop and mobile.


## Founder checkpoint, 5 November 2026

The founder approved the candidate-source and brief-warning slice and explicitly waived another
manual testing round before checkpoint. Commit `8dc6c36` retains its automated verification
evidence separately from founder manual acceptance. Subsequent work starts with
[candidate-specific interview preparation](03-interview-preparation-implementation.md).

## Human screening decision

The brief tab composes a separate screening panel. `IScreeningDecisions` reads and records the
current outcome; `hiring.considerations.decide` is independent of editing authority and still
requires normal case and source visibility. Owning or administering an organization does not
implicitly grant this business permission. Grant it directly or through an organization role.

The consideration stores a nullable scalar complex value in ordinary columns: outcome, reason,
actor/time, reviewed case version, evidence fingerprint and saved brief source version. Each
recording increments the case version and atomically appends `consideration.screening-decided`
with a full brief/source/Opening snapshot through the existing audit store. Reasons are required
for rejection and for every later decision. Archived cases reject writes.

The request carries both reviewed case and evidence versions. The client freezes those versions
when opening the confirmation form. The service reauthorizes source access, locks the case and
candidate, and reads a consistent source snapshot in a serializable transaction. Stale submissions
fail without an outcome or audit write. The fingerprint includes current source identity, brief
content and stale status, so recording a decision does not itself invalidate it, while later
brief edits or relevant source changes do. Audit evidence remains immutable.

A decision can be recorded without an AI brief. Missing/stale brief notices are advisory. No
external ATS, candidate communication, scheduling or interview-assessment workflow is added.
Screening outcome is visible in consideration lists and the case header; the brief panel owns
explicit decisions and History retains earlier decisions with their evidence.


The [verification and focused acceptance record](03-interview-preparation-implementation.md#verification-and-focused-acceptance-5-november-2026)
covers screening reasons, independent authority, reviewed-version conflicts, unchanged shared/other
case state, evidence history, source-change warnings and desktop/mobile operation. Founder manual
acceptance of these decisions remains pending.

## Relevant-experience reference (10 November)

Brief prompt `candidate-brief-v4` keeps schema/checkpoint identity `candidate-brief-v3` and uses
its existing Summary for a concise Markdown relevant-experience list when sources identify useful
jobs/projects. Bullets retain reported employer/project, role, explicitly associated technologies
and a concrete responsibility/outcome. Unknown details remain unknown; general skill-list tags
are not assigned to a job without support. Narrow refinements preserve protected summary wording.
This reuses the same brief authoring workflow and reviewed adoption; no second CV-extraction agent
or automatic interview sharing is introduced. Existing saved briefs remain unchanged.

The regression suite now has thirteen cases (26-call maximum for generation plus judging), including
`relevant-job-reference`. Calibration adds a faithful reference and an unsupported job/technology
association, for twelve controls and a twelve-call maximum. The quality rubric is
`candidate-brief-quality-v4`. Offline fixtures cover contracts/workflow behavior; the new prompt
and judge behavior still need a bounded live quality run. No paid calls were authorized or made
for this increment. Existing interview references can now be reviewed and saved after session
creation through the [workspace](03-interview-session-implementation.md#workspace-refinement-and-shared-clock-10-november).
