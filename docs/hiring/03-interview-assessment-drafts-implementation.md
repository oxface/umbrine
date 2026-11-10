# Private interview assessment drafts

Implemented 10 November 2026 after the [interview workspace](03-interview-session-implementation.md).
This slice supports independent private drafting and explicit publication to interview participants, with manual copy into an external recruitment system. Internal collection, approver decisions and candidate progression remain separate.
The [assessment specification](02-assessment.md) owns the wider process.

## Authoring and sources

**Interview actions → My assessment draft** opens the current human's private report. The editor
uses retained interview criteria and rubrics, rather than current library revisions. Each finding
can contain an assessed rubric level or **Unassessed**, supporting evidence, comments/uncertainty
and references to selected sources. Unassessed differs from the rubric's explicit None level.
Drafts may be incomplete: autosave validates shape and references, not submission readiness.
The interviewer records **Strong No / No / Maybe / Yes / Strong Yes** or leaves their overall
recommendation unset, alongside their own impression notes and editable summary. The rating and
impression notes are separate from criterion proficiency and preserved unchanged by AI Apply.
The editor and proposal preview independently display unassessed areas, below-target findings
and explicit requirement gaps. A positive rating does not dismiss those warnings.

The source panel selects only this author's general notes, individual observations and optional
pasted text transcript. Initial selection includes their current notes; subsequent additions need
explicit selection. The transcript input starts at five visible rows, caps manual resizing and
scrolls longer text internally; this changes presentation without truncating the saved source.
CV/screening, candidate-case data, another interviewer's notes and private
conversations never enter this agent's input. Organization interview-method instructions and
only the current author's personal method guide assessment summary style. An admitted shared
interviewer can use that context without library permissions; another person's method stays private.
Methods cannot authorize invented evidence or suppress relevant risks. No candidate-case or library permission is required
for an explicitly shared, currently linked interviewer to prepare their own report.

The shared Assistant workspace provides Content/Assistant/Split views on desktop and the existing
two-view mobile switch. TanStack Form drives autosave; the shared TanStack collection opens a
criterion's finding alongside its retained rubric. Shared Base UI controls, feedback, Markdown,
unsaved-change protection and history components own presentation.

## Native assistance

The Terra report agent uses the common reviewed-draft MAF workflow and native typed review input.
Draft → Refine → Apply/Discard uses Gloaming checkpoint, working-history and visible-transcript
stores already composed by Hiring. Default generation needs no additional instruction. Refinement
supplies the latest selected source snapshot, current saved report and preceding proposal.
The established context/turn limits and compaction apply; the report has its own workflow identity,
conversation rows and history scope.

The assistant suggests evidence-grounded findings, not a hiring decision. It must distinguish
observations, claims and uncertainty, leave unsupported criteria unassessed, cite selected source
keys and preserve protected human edits during narrow refinement. Deterministic admission checks
known criteria/level keys, finding completeness and citations; semantic fidelity belongs to a
calibrated model judge and human review. The author’s rating/impression are intent, not evidence.
The assistant should express the stated impression accurately while retaining contrary evidence and
explicit gaps in its summary and findings. It cannot reverse the human opinion or downgrade supported
skills to match a negative impression. Methods guide summary structure and tone, with current human
instructions able to override style. Applying a proposal never edits the rating or impression notes.

Apply adopts the suggestion into the current editable report, marks that conversation applied and
records its provenance in private history. It does not complete or submit the author's assessment,
expose it to other participants, progress the candidate or export it to a recruiting system. The
report remains editable until explicit completion; a later AI conversation starts from its current
saved content. The publication increment below adds the shared finished result and manual-copy handoff.

## Persistence, privacy and concurrency

Relational report and finding tables retain the current business draft, selected source IDs and
optional transcript. Only pending native proposals use typed complex JSON. Organization/session/
author uniqueness and optimistic report versions prevent lost updates. Two authors have independent
versions; an organizer cannot inspect another author's draft, audit or conversation. Session sharing,
active membership and account linkage are rechecked for every operation, including after inference.
Revocation removes access to saved reports as well as the workspace.

New sessions retain the Opening description alongside their rubric/target snapshot, so report
inference can check Opening-specific prose requirements without accessing a hidden candidate case
or silently reading a later Opening. Existing sessions retain their existing criteria/targets but
have no description snapshot; no current-Opening backfill is performed.

A source fingerprint covers retained rubrics/Opening description, organization/personal methods,
the author's notes version, selection and selected text. Timing/session versions are deliberately excluded: starting or switching the shared clock
does not invalidate a report. Changes to this author's notes or applicable methods warn on the saved draft and block stale
proposal adoption. UI editing requires acknowledging the updated sources; the existing findings
remain intact. A removed selected note/reference remains visible as unavailable until explicitly
removed; earlier source text remains in private save history.

Save/Apply stabilize session authorization and own notes in a transaction. Apply checks business
and source versions, revalidates the proposal, resumes the native review, and commits report,
checkpoint/history, visible transcript and audit together. Database serialization/unique conflicts
become the ordinary refresh conflict. Discard remains possible after source changes.

Private report audit saves retain content, human rating/impression, methods, selected source text,
Opening description and rubric snapshots and applied conversation provenance. Session-wide history never contains private reports.
A saved report is not submitted feedback and creates no readiness, release or progression effect.

## Publication and immutable versions

Publish assessment validates saved recommendation/summary, retained criterion coverage, reasons
for assessed levels and currently available source references. Unassessed areas and explicit gaps
are allowed and remain visible. The completion request includes the currently reviewed source
fingerprint; changed sources require renewed human review. Completion is separate from AI Apply,
and requires no inference. Drafting remains possible without running an interview clock.

Separate append-only relational completion, finding and source tables freeze the adopted result,
private impression, selected source text and organization/personal method context. The immutable
session retains its rubric/Opening context. Runtime credentials have SELECT/INSERT permissions on
completion tables, without UPDATE/DELETE. Each completion has a stable ID and human revision number;
optimistic report versions remain independent of that revision number. Completion and private audit
commit together under the same source locks/serialization policy as draft adoption.

The ordinary report becomes read-only and shows the completed recommendation, summary, findings,
gap warnings and Copy summary/Copy assessment actions. Both copies retain known concerns and omit
private preparation fields; substantive source details deliberately adopted into findings are still
copied. Formatting/localization stays on the frontend. No external system is contacted. Sources and
method provenance remain available in a bounded, private details panel. Completed versions use the
shared TanStack collection/pagination and open the same read-only result in a Base UI sheet.

Start revision copies the current content into an editable next revision, preserving every earlier
completion. Completed reports refuse ordinary saves and new AI requests; pending AI Apply remains
subject to report state/version checks. Generation finishing after completion cannot persist a new
proposal. Reading/discarding a previously pending conversation remains possible. Author/session admission continues to protect preparation history. `IInterviewPublishedReports`
provides a separate safe read contract for admitted participants: author attribution, publication
revision/time, recommendation and adopted content against retained criteria. It omits private
impression, methods, raw selected sources and fingerprints; finding source-key lists are empty.
Shared queries load findings without auto-including source snapshots. Working revisions remain
private without hiding earlier publications. Sharing revocation and active-membership/link checks
apply to each read, including readers who have not authored an assessment.

The My assessment page has a Published assessments tab; Interview actions also opens that list
without requiring an own assessment. The paginated TanStack table shows interviewer, revision and
publication time, opening a read-only Base UI sheet with gap warnings and copy actions. Only the
author's own result includes the private preparation panel. Publication is immediate and does not
wait for a future collection-close gate.

## Verification

- Rules tests cover exact rubric admission, Unassessed versus None, citation/evidence guards,
  incomplete manual drafts, selected-source filtering and read-only contract collections.
- Integration cases cover independent authors and private history, no candidate-case grants,
  selected input boundaries, native recovery/refinement/adoption, recommendation preservation,
  changed-source refusal/discard, clock independence, sharing revocation and concurrent saves.
- `evals:interview-reports:offline`, `:smoke`, `:regression` and `:calibrate` select this suite.
  Six synthetic cases exercise supported/unsupported findings, absent evidence, protected human
  text, positive impressions with explicit gaps, negative impressions with supported skills and
  method-based summary structure. Six fixed calibration controls include invented production
  evidence, treating an unasked topic as inability, concealing gaps and reversing a human opinion. Native Microsoft reports and
  the provider-call ledger retain results; paid runs require a bounded allowance.
- The isolated preparation Playwright journey includes report autosave/reload, own-source
  isolation, desktop/mobile layouts, native proposal recovery/refinement/Apply and private history.

The completed serialized checks include a warning-free solution build, all 307 integration cases,
285 passing unit cases (the existing explicit checkpoint-capture utility is skipped), three
architecture cases and 21 frontend unit cases. Portal type checks/builds, formatting and lint
passed. The six offline report fixtures pass without provider calls.

The expanded live suite passed all six Terra-generated cases with Sol judgments, including
positive opinion with an explicit stack gap, negative opinion with supported proficiency, and
method-controlled summary structure. Calibration matched all six fixed positive/negative labels.
These runs used exactly 18 approved provider calls, with no retries. Native Microsoft HTML/JSON
reports and Gloaming ledgers are retained under `.artifacts/evals/`: regression
`ff60f453ef14419f9f57ee5b6860446c`, calibration `d8ab20aa8b524979889c45f6a1bfe961`.
This is a small synthetic quality set, not comprehensive assessment-quality evidence.

The earlier private-report desktop/mobile journey passed with deterministic inference, including
autosave/reload, explicit None versus Unassessed, author isolation, native proposal recovery/
refinement/Apply and private history. Its native result and scope success are retained under
`.artifacts/hiring/report-browser-retry-20261110/`. An initial earlier save-request stall is
recorded as failed; its trace showed that the browser retained and sent the evidence correctly.
The rerun passed without production changes, so that stall’s cause remains unconfirmed.

The first follow-up browser attempt was stopped by the VM-pressure guard before it completed;
available memory fell below 5 GiB. It is incomplete, not a pass. The test scope recorded no OOM
or task-limit refusal; stopping ultimately timed out and its remaining processes were terminated.
No test containers remained. Evidence is retained under
`.artifacts/hiring/report-impression-browser-20261110/`. The owner authorized shared compiler/
build-cache shutdown before another attempt; running application hosts were preserved.

The next attempt caught a timer-markup regression: adding the estimate inside the elapsed timer
made the existing synchronization assertion compare different text. The elapsed values matched.
The estimate now sits beside the elapsed timer instead of inside it; the assertion remains intact.
Its failed trace is retained under `.artifacts/hiring/report-impression-browser-retry-20261110/`.

The final isolated preparation journey passed on desktop/mobile with one native success and no
skips. It exercises near/exhausted topic warnings, Finish → own assessment, continuing the clock,
human rating persistence through reload/refinement/Apply, history, author isolation and revocation.
Its scope became inactive successfully, peaked at 5.57 GiB and recorded no OOM/task-limit events;
VM available memory stayed above 9.83 GiB. Evidence is under
`.artifacts/hiring/report-impression-browser-final-20261110/` and updated screenshots under
`.artifacts/hiring/preparation/`. Temporary AppHosts/containers were cleaned up; local developer
data and unrelated applications were preserved. The migrations were exercised on fresh isolated
databases; normal local startup must run the migrator before manual acceptance.

### Completion verification

The completion increment passes all 311 integration cases, 290 unit cases plus the existing explicit
checkpoint-capture skip, three architecture cases and 23 frontend unit cases. Solution/portal builds,
type checks, formatting and lint pass. New integration cases cover immutable source/content versions,
private history, runtime UPDATE refusal, concurrent completion, stale-source acknowledgement and an
in-flight native generation finishing after completion. Export cases cover private-field exclusion,
known-gap retention and Unassessed versus the explicit None rubric level. No paid inference calls
were made for this increment; agent instructions and native workflow definitions are unchanged.

An initial browser attempt completed/copied the first report, then failed to retain the first edit
after Start revision. Its trace showed that no save request was sent: a metadata-only transition
incorrectly used content replacement, whose reset followed asynchronous history invalidation. A
small probe using the real shared editor hook reproduced this deterministically. Acknowledging the
unchanged content preserved and autosaved the edit. The lifecycle now uses that existing operation;
the shared editor implementation is unchanged. Evidence is under
`.artifacts/hiring/editor-replacement-probe/` and `.artifacts/hiring/report-completion-browser-20261110/`.

The full isolated desktop/mobile journey subsequently passed with one native success and no skips.
It deliberately holds the history refresh while typing the first revision edit, then verifies
persistence, a second completion, and the unchanged first completion through the history sheet.
Copy actions, mobile layout, reload recovery and the existing interview/source/privacy flow also
pass. The scope became inactive successfully, peaked at 7.16 GiB and recorded no OOM or task-limit
events; VM available memory stayed above 5.76 GiB. Evidence is retained under
`.artifacts/hiring/report-completion-browser-retry-20261110/`, with screenshots in
`.artifacts/hiring/preparation/`. Temporary verification resources were cleaned up; the new migration
was exercised on isolated databases, without modifying local developer data.

Internal collection/approver flows remain later scope. Explicit publication now releases the adopted assessment to interview participants; it does not progress the candidate.

### Participant publication verification

The publication follow-up passes the affected completion integration cases, including peer reads
before the reader authors a report, private preparation/source-key exclusion, immutable published
versions while a new draft is open, and outsider, organization, session and revocation boundaries.
All 24 frontend cases pass, including author attribution and private-field exclusion in copied
reports. The solution builds without warnings; Hiring type/build checks, E2E type checks, lint and
formatting pass. No new inference calls or workflow/prompt changes were needed.

The isolated desktop/mobile preparation journey passes with one native success and no skips.
It publishes an assessment, reads it from a different participant's Published assessments tab,
verifies that private preparation is absent, copies the adopted report, and retains the earlier
version through a new revision. The scope finished successfully, peaked at 5.29 GiB and recorded
no OOM/task-limit events; monitored VM availability stayed above 9.06 GiB. Evidence is retained
under `.artifacts/hiring/report-publication-browser-20261111/` and
`.artifacts/hiring/report-publication-privacy-integration-20261111/`. Developer data was not changed.
