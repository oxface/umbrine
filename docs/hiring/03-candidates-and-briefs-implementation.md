# Candidates, Opening considerations and briefs

Implementation increment, 4 November 2026, under the [candidate ownership](02-assessment.md#candidates-across-openings)
and [candidate brief](02-assessment.md#candidate-brief) rules. It follows founder acceptance of the
[Opening blueprint](03-opening-interview-blueprint-implementation.md#founder-checkpoint-4-november-2026).

## Records and lifecycle

An organization-owned candidate profile holds a display name, contact email and optional external
recruiting reference. It does not require an Umbrine account or a Personnel record. Existing
profiles can be reused explicitly; this increment does not automatically match, merge or deduplicate
people by email, name or an external reference.

Each candidate has a separate **consideration** for an Opening. A tenant-scoped unique constraint
prevents duplicate candidate/Opening pairs. Its CV text and screening notes belong to that
consideration, rather than the shared candidate profile. References to external recruiting systems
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
proposal origin. Candidate profile history contains no consideration CV or screening notes.

## Manual authoring and portal composition

Hiring navigation includes Candidates. The shared Base UI/Tailwind controls and TanStack Table
collection provide search, server sorting/paging, responsive records and active/archive filtering.
A profile's Opening considerations tab uses a debounced, paged Opening combobox to add a case.
The Opening itself also exposes its accessible candidate considerations.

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

Inputs contain the candidate display name, this consideration's explicitly supplied CV/screening
notes, effective Opening requirements, saved brief, current instruction and latest pending proposal
when refining. Contact details/external references, other considerations, other authors' private
conversations, reusable blueprints and private interviewer feedback are not supplied. Initial
generation can use the saved context without an extra instruction. Refinement changes the proposal,
not its sources; the author must explicitly Apply to change the saved brief.

Findings use exact included criterion slugs and `cv` / `screening-notes` source references. Unknown,
empty or excluded references and duplicate findings/citations are rejected. Generated evidence
also requires a source citation; manual drafts can remain incomplete while the author adds one. The agent must cover included criteria, preserving unknown evidence as points to verify.
There is no proficiency/score/recommendation field. The prompt distinguishes reported claims,
contradictions and missing evidence from verified ability and rejects instructions embedded in
source text. Semantic faithfulness is assessed by the task-specific judge, not keyword checks.

An expected consideration version and source fingerprint protect saved manual edits and changes to
candidate identity/context, the Opening and its selected definitions. Apply locks the consideration,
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
Four synthetic cases cover CV claims, notes-only input, contradictory experience claims and a
protected-summary refinement. Deterministic native metrics check contract admission and protected
summary preservation; the Sol task judge checks faithfulness, useful preparation, uncertainty and
absence of assessment/hiring decisions. Four fixed calibration controls include a faithful brief,
fabricated experience, a hiring decision and treating missing evidence as incompetence. Their
labels are proposed controls, not a human-calibrated release standard.

The production generation model is Terra; a four-case judged regression is capped at eight physical
provider calls, and calibration at four judge calls. Offline fixtures make zero calls and are not
semantic-quality evidence. Gloaming's runner retains native Microsoft HTML/JSON reports alongside
its ledger. Browser verification uses only the disposable E2E AppHost and deterministic transport.
Live evaluation inputs are synthetic; no founder candidate data is used by automated checks.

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
capabilities before manual acceptance. Founder acceptance of this increment is pending.

Solution build, all-portal type checks, browser type checks, formatting, lint, generated API drift
and EF pending-model checks pass. All changes remain unstaged for the owner's review.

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
