# Private interview assessment drafts

Independent private drafting and explicit publication to interview participants, with manual copy
into an external recruitment system. Internal collection, approver decisions and progression
remain separate deferred scope. [Assessment rules](02-assessment.md) own behavior.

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
Methods cannot authorize invented evidence or suppress relevant risks. No candidate-case or library
permission is required for an explicitly shared, currently linked interviewer to prepare their own report.

The shared Assistant workspace provides Content/Assistant/Split views on desktop and the existing
two-view mobile switch. TanStack Form drives autosave; the shared TanStack collection opens a
criterion's finding alongside its retained rubric. Shared Base UI controls, feedback, Markdown,
unsaved-change protection and history components own presentation.

## Native assistance

The Terra report agent uses the common reviewed-draft MAF workflow and native typed review input.
Draft → Refine → Apply/Discard uses Gloaming checkpoint, working-history and visible-transcript
stores already composed by Hiring. Default generation needs no additional instruction. Refinement
supplies the latest selected source snapshot and current saved report. If the source fingerprint
is unchanged it also supplies the preceding proposal and resumes the current working history.
If the fingerprint changed, general refinement starts a fresh native session without the prior
proposal; the private visible transcript is retained and is not replayed to the model. The
established context/turn limits and compaction apply across this workflow and conversation.

The assistant suggests evidence-grounded findings, not a hiring decision. It must distinguish
observations, claims and uncertainty, leave unsupported criteria unassessed, cite selected source
keys and preserve protected human edits during narrow refinement. Deterministic admission checks
known criteria/level keys, finding completeness and citations; semantic fidelity belongs to a
calibrated model judge and human review. The author’s rating/impression are intent, not evidence.
The assistant should express the stated impression accurately while retaining contrary evidence and
explicit gaps in its summary and findings. It cannot reverse the human opinion or downgrade supported
skills to match a negative impression. Applying a proposal never edits the rating or impression notes.

**Interview assessment format** is an organization setting for this assistant only. The selected
organization's `hiring.interview-report-format.configure` grant authorizes reading and saving it;
interview participation and publish or approval authority do not. The versioned settings record
stores optional plain-text instructions for the overall summary and per-criterion finding separately.
Explicit Save replaces both values; a blank value clears only its target's default.

Generate and Refine read the current defaults into the existing typed workflow input. The current
author instruction can override layout; otherwise the dedicated default takes precedence over
conflicting Interview Methods. Compatible method guidance still applies. Without a finding default,
Methods guide only the summary, as before. Format settings are not part of the report or its source
fingerprint, so changing them does not rewrite reports or make pending proposals stale.

Refine's existing composer offers a layout-only scope for the summary, findings, or both. These
scopes require a current pending proposal and acknowledged saved sources. The baseline preserves
both versions where they agree or fill empty fields. Only a finding with no level, evidence,
comment, source references or requirement gap is a placeholder; a comment-only Unassessed finding
still has a judgment. When both findings have evidence, gaps or source references, their ordered
references must match so that one version's prose cannot inherit the other's citations. Different
nonblank evidence, comments or requirement gaps, and different levels in substantive findings,
require reconciliation. Findings-only refinement also refuses competing nonblank summaries rather
than replacing one with the other; when Summary is in scope the assistant receives both versions
and must retain their material content. The baseline must pass ordinary proposal validation,
which can reject incomplete saved content such as an uncited gap. Refine refuses an incompatible
or invalid baseline before inference, leaving the saved draft, pending proposal and transcript
intact for manual review or **Refine content and layout**. The workflow restores out-of-scope
content and rejects changes to in-scope rubric levels, citations, or the presence of evidence,
comments and requirement gaps. The scope applies to one turn; General refinement can still
make substantive suggestions or reconcile stale inputs.
If the proposal becomes stale while composing, the assistant keeps the selected layout scope
and typed instruction. It blocks a layout-only submission and offers an explicit switch to
**Refine content and layout** without changing the instruction or the saved report.
The model and author still review prose meaning and attribution. The typed response and Apply
evidence checks are unchanged; no separate formatting action or additional model call is involved.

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

A draft save finds the visible session's ID, locks the session, own notes and methods against changes,
and only then reads them at read committed. A source change that commits before the locks therefore
refuses the save; a later change of existing notes or an existing method waits for it. First notes or a
first method have no row to lock: when they arrive after the save has read its sources, both are stored
and the draft shows changed sources. A save that waits for a clock change continues with the new
clock, and one that waits for a withdrawal of sharing finds no interview. Drafts of different authors
never refuse each other. The report version and the unique index refuse a second overlapping save by
the same author.

Apply takes the same locks in a serializable transaction. It checks business and source versions,
revalidates the proposal, resumes the native review, and commits report, checkpoint/history, visible
transcript and audit together. For Save and Apply, database serialization/unique conflicts become the
ordinary refresh conflict. Discard remains possible after source changes.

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
commit together under the same source locks/serialization policy as Apply.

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
