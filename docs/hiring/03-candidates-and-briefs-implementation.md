# Candidates, Opening considerations and briefs

Shared Candidate records, Opening-scoped considerations, source-aware briefs and human screening.
[Assessment behavior](02-assessment.md) owns the product rules.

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
boundary; aggregates own mutation invariants. Hiring's `Init` migration creates this model under
the shared [migration lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).

## Access and audit

Candidate profile viewing/maintenance is separate from consideration viewing/maintenance. The
Considerations list and search show a consideration to its creator, to callers with the explicit
`hiring.considerations.view-all` permission and to its current workflow participants: the
coordinator, current-stage approvers and current-stage assessors. Past approvers keep
[pipeline-only access](02-recruiting-workflow-proposal.md#recruiter-queue-and-progression-rules)
and are not listed. The Workflow's application-review stage reads the screening basis through an
internal read that admits the case's coordinator; the public screening and brief reads stay
owner-or-view-all. Maintenance does not imply view-all. Candidate and
Opening viewing remain prerequisites; brief sources and history also retain criterion/type viewing
requirements. Owning or viewing one consideration never reveals another one's context implicitly.

The permission catalogue and Organization grant/role groups expose these capabilities. An existing
local role must be explicitly extended; this increment does not grant new business authority to
technical administrators or existing users. Named participants and per-consideration sharing are
later work, with the existing private boundary retained until that assignment slice.

All business writes stage attributable audit snapshots inside a native EF transaction. Context
history and brief snapshots are read through the same consideration access boundary. A case-history
event whose snapshot belongs to a separately permissioned area, currently
[interview preparation](03-interview-preparation-implementation.md#delivered-flow), keeps its
event, actor and time but carries no snapshot for viewers without that area's viewing grants. Brief writes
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
notes, effective Opening requirements, saved brief, current instruction and, when refining against
an unchanged source fingerprint, the latest pending proposal. Contact details/external references,
other considerations, other authors' private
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
Refinement can explicitly use the new saved inputs. When the source fingerprint changed since the
conversation's latest turn (for example, deselected background), refinement starts a fresh native
session from the currently admitted sources only. Neither earlier working history nor the previous
proposal reaches the provider; the private visible transcript is retained but not replayed
([working-context binding](../architecture/implementation/03-inference-evals-implementation.md#working-context-retention)).
Business adoption, native state and visible history commit together. Failed inference rolls back
advanced native state before recording its
visible failure. Conversations stay private to their author even with view-all consideration access.
Shared Opening scope and locking helpers live with Openings, independently of either assistant.

## Structured source warnings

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
Private conversations and checkpoints are retained indefinitely in v1; candidate erasure and an
operator purge are future work designed together
([retention](../architecture/implementation/03-agent-persistence-implementation.md#retention-and-erasure)).

## Candidate source reuse and Opening-first entry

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

## Explicit background-note context

Shared notes are [Candidate background notes](02-assessment.md#candidates-across-openings),
distinct from screening notes. They may be selected during case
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
`pnpm exec nx run repository:evals-regression:candidate-briefs-background` selects the three cases with a six-call cap. Full regression has
twelve cases and a 24-call cap; calibration has ten controls and a ten-call cap. Native Microsoft
reports and the Gloaming ledger remain mandatory.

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

## Relevant-experience reference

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
creation through the [workspace](03-interview-session-implementation.md#shared-clock).
