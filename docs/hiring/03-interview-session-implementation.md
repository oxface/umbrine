# Interview sessions and private evidence

Implemented 6 November 2026. This delivers the conduct/capture step after
[interview preparation](03-interview-preparation-implementation.md). The [private assessment draft increment](03-interview-assessment-drafts-implementation.md)
adds AI-assisted individual reports; independent submission and approver progression remain subsequent slices.

## Starting and finding an interview

The candidate case's **Interviews** tab starts a session from current, explicitly saved preparation.
The preparer reviews any source changes and saves preparation before starting. Each session retains
candidate and Opening names, preparation version, section order/text/budgets, participant assignments,
selected material revisions and the Opening's assessable criterion descriptions, targets and rubrics.
Subsequent edits to preparation or draft rubrics do not change this interview. Selected library
material references immutable published revisions, retained even when the item is archived.
Starting another session is an explicit operation; one case can have several interviews.

The preparer can supply **Shared interview context**, for example selected candidate brief excerpts.
Sharing includes this reviewed text and the retained plan. CV text, screening notes, candidate
background sources and private assistant conversations are not automatically copied into sessions.
There is no inference call in this increment.

The top-level **Interviews** collection lists sessions created by the current account or explicitly
shared with it, newest first, with search, server pagination, shared Table/mobile-card presentation
and direct row navigation. A shared interviewer does not need candidate-case or library permissions.
The candidate-case link is shown only to the creator while they can maintain that case.

## During-interview workspace (7 November)

The default session tab is an operational workspace with a searchable section/question agenda,
the current discussion and its notes, and candidate reference/general notes. Desktop side panels remain visible; on 10 November the redundant hide/Focus controls were removed. Smaller screens use the shared Base UI
responsive sheets; closing a sheet or changing viewport keeps the same form values. The full
retained plan, sharing and history remain available from the actions menu.

Every section has a free discussion entry, including sections without prepared material. Questions
and backup items can be opened in any order, with Previous/Next and Alt+Left/Right navigation;
shortcuts leave text editing alone. Opening an item never marks it assessed. A notes icon indicates
nonempty private evidence only. Question text is primary; follow-ups, interviewer cues and rubric
levels use shared collapsibles, with the Opening target identified separately.

Typing automatically creates evidence linked to the current section/material. A criterion is
attached only when that scope identifies exactly one; multi-criterion notes do not select an
arbitrary skill. Existing multiple observations remain independent and editable. Section discussion,
question notes and general notes share one TanStack Form and the established autosave/recovery
mechanism, including newer edits made while an earlier save is in flight. Existing unstructured
observations remain accessible with general notes. Notes remain server-backed and private.

Navigation preferences retain the selected topic and topic scroll positions,
scoped by account, organization and session. Browser preferences contain no note text or candidate
context. Unavailable storage falls back to an ordinary in-memory workspace.

Before starting, an authorized preparer can explicitly load the saved candidate brief, select its
summary and individual findings, review a Markdown preview, and copy the selected excerpts into
Shared interview context. That replaces only the editable context field; starting and explicitly
sharing the session retain their existing meanings. Raw CV/screening text and private chat are not
copied, stale brief sources are flagged, and the preparer can edit the copied text before starting.
Shared interviewers read this retained reference without receiving candidate-case permissions or
fetching private sources. This composition adds no inference call, backend schema or migration.

Focused frontend policy tests cover scoped note attachment/grouping and selective reference copying.
The extended isolated browser journey checks review/copy, question/section navigation, delayed-save
acknowledgement, reload restoration, mobile sheets, desktop Focus view and existing sharing/privacy
and revocation behavior. Verification passed the zero-warning solution build, all portal/shared
frontend type checks, Hiring production build, E2E type checks, 15 frontend policy tests, lint and
formatting. The full extended preparation/session browser journey completed successfully with
one native hosted-test success and no failures; fresh desktop/mobile captures were inspected.
The owned scope was capped at 8 GiB RAM, zero swap, 1000 tasks and two CPUs. Its recorded peak
was 7.68 GiB, monitored VM availability stayed above 8.15 GiB and user tasks peaked at 2048;
no scope OOM or task-limit refusal was observed. The scope stopped successfully and the isolated
host was disposed. No paid inference, schema changes or local business-data writes were needed.
The user's existing review index remains unchanged.

## Workspace refinement and shared clock (10 November)

Interview routes opt into the shared shell's wide workspace layout. Other record forms retain
normal reading width. **Expand workspace** uses the shared Base UI full-screen sheet on desktop
or mobile; switching views retains the same form and navigation state, and Escape exits it.
The working panels fit the remaining viewport below the live toolbar;
question/reference text scrolls independently from the pinned question-note area. General notes
use a wider panel and a bounded textarea. Section headings directly open section notes, without a
second “Section discussion” entry. Agenda icons identify nonempty notes belonging to the current
human; the reference control also indicates private general notes.

The organizer controls one shared, optional interview clock. Start/Continue times the current
section or question. While running, explicit organizer navigation automatically switches the
timed topic; participant navigation has no shared effect. Paused/finished clocks stay stopped
when browsing. Rapid navigation/control operations are serialized against the latest acknowledged
session version; polling or opening a workspace never moves timing.
Pause closes the active interval; resuming/revisiting creates another interval. The server records
all boundaries. Elapsed topic, section and total times sum these intervals, excluding pauses;
section totals include free discussion and material within that section. Running timing is
refreshed for participants, and local display interpolates from the server observation. Budget
warnings are advisory; the shared clock shows pacing warnings without blocking note capture.
The current question/free-discussion timer stays beside navigation and warns at 80% and 100%
of its estimate. It uses the same server-anchored elapsed time as the shared clock.
Finish closes the active interval and opens the organizer’s own assessment draft after notes
are saved, without submitting feedback, marking criteria assessed or exposing private notes.
Other participants remain in their current workspace. Continue can reopen timing with a new interval, preserving earlier
intervals and excluding the gap. An organizer can finish without ever starting a clock; no duration is invented.
The existing session-creation timestamp is independent of actual timed work. The workspace has
two compact control rows: identity/actions, then note review/save status on the left and shared
clock controls on the right. Plan, sharing and histories use the shared Base UI menu/panels,
not record tabs. Mobile agenda/reference controls sit on the question panel. Finish uses a flag
icon, and the extra pane-hiding/Focus controls and always-visible privacy banner are removed.

**Review my notes** is a private debrief preparation view using the same autosaved general,
section and question observations. It can be opened before timing starts or after finishing, and
supports pasting after-the-fact notes. Assessed reports now have a separate [private draft editor](03-interview-assessment-drafts-implementation.md);
this notes view does not submit feedback.
Different authors retain separate note versions; two tabs for the same author still receive
optimistic conflicts instead of silently replacing notes. Clock/reference operations check the
separate shared session version. Sharing and clock control never grant access to another author's
working evidence.

The organizer can now **Edit candidate reference** on existing sessions, including ones with an
empty reference. Importing selected saved brief excerpts still requires review, followed by an
explicit **Save shared reference**. All shared participants can read the saved text; raw CV,
screening and private chat remain outside their access. Reference edits are version checked and
audited. Existing references are not silently populated or refreshed. A useful reference is a
short reported company/project, role, technologies and concrete responsibility/outcome worth
probing. The existing brief assistant now includes this source-grounded experience in a newly
drafted Summary when available; it does not assign general CV technologies to individual jobs
without evidence. Existing briefs require explicit refinement/regeneration or manual editing.

Migration `20261110040527_InterviewConduct` adds the session clock status and relational
`interview_time_slices`. Shared control requires the session organizer with current case maintenance;
read-only shared participants see timing/reference but cannot change them. Session optimistic
versioning and serializable transactions admit only one conflicting control change. Private note
versions remain independent. Clock actions and reference edits commit their audit with business
state; timing is not written to localStorage.

Verification covers clock transitions/invalid actions, pause gaps/revisited topics, finish without
start, scoped elapsed calculations, shared read-only timing/reference, private independent notes,
stale control versions and reference audit. The extended disposable browser journey exercises
organizer clock control, editing a running session reference, participant read-only controls,
notes-only review and finishing, alongside the existing sharing, mobile and delayed-save checks.
No live provider calls or local developer-data edits are part of this verification.

Final verification passed the zero-warning solution build, seven clock-policy cases, all nine
session PostgreSQL integration cases (including concurrent organizer actions), seventeen frontend
policy cases, all frontend/E2E type checks, Hiring production build, lint and formatting. EF reports
no pending model changes. Thirteen brief fixture operations passed with zero provider calls under
`.artifacts/evals/faad4fd3c80047f7a5b26995cb17e400/`; this is not live prompt/judge quality evidence.
Both isolated hosted browser attempts completed successfully with no skipped/failed native tests;
the final run took 2m04s and covers full-screen mobile entry/exit, nested reference sheets, retained
notes and the pinned editor outside the question scroller. Fresh desktop/mobile captures were
inspected. Both owned scopes used an 8 GiB/zero-swap/1000-task/two-CPU budget and reported no OOM
or task-limit events. The final scope was inactive/successful and no AppHosts remained running.
The user's staged review snapshot was preserved; this increment remains unstaged.

## Explicit sharing and independent privacy

Creating a session does not grant any participant access. The creator with maintenance of the
visible case can share with selected participants from the saved plan. Archiving the case does not prevent the creator from revoking session access. A participant
needs an applied Personnel profile linked to an active organization member. Selected unlinked
people remain on the plan; sharing waits until account linking is available. The creator can take
notes without a Personnel/interviewer registration. Adding different participants requires preparing
and starting another session; this increment does not mutate an interview's retained plan.

A grant binds both the selected Personnel identity and its current Umbrine account. Reads and writes
check active organization membership and the current Personnel link. Unlinking, relinking, membership
suspension or explicit revocation removes access. Relinking never transfers a grant to another account;
the creator must share again. Historical notes remain attached to their original author. Grant reads
and evidence writes use the session transaction; the Personnel directory independently checks current
link/membership admission. Assignment or sharing does not grant global candidate, Opening or library
permissions, and no notification email is sent by this increment.

Every author has separate general notes and evidence entries. An entry can reference a retained
section, criterion and/or selected question/exercise; invalid references are rejected. Notes autosave
with shared save feedback, recovery actions and the global unsaved-change guard. The interview workspace stays primary; full plan, participants/sharing, common history and **My note history** open from its actions menu in responsive panels.

Private notes and their full history are available only to that author while they have session access.
Session creators, peers and candidate view-all permissions cannot read someone else's working notes.
Common session history contains creation/sharing metadata and shared context, never working evidence.
Working-note capture does not release feedback. The [assessment publication increment](03-interview-assessment-drafts-implementation.md#publication-and-immutable-versions) separately releases adopted results to admitted participants; internal collection completion remains later scope.

## Persistence and transactions

Migration `20261106181839_InterviewSessions` adds tenant-owned relational tables:
`interview_sessions`, `interview_session_sections`, `interview_session_participants`,
`interview_session_materials`, `interview_session_criteria`, `interview_session_rubric_levels`,
`interview_notes` and `interview_evidence`. Fixed-shape state uses columns and child entities;
section criterion/person identifiers use PostgreSQL primitive collections.

Sessions and each author's notes have independent optimistic versions. Starting, sharing and saving
notes commit their business state and attributed audit together. Serializable/optimistic conflicts
become ordinary record conflicts, preserving accepted values. Audit uses separate session and
private-note subjects; note-history lookup always resolves the current author's note record.
Module provisioning grants only the required runtime operations on these tables.

## Verification and acceptance

Focused integration coverage exercises explicit sharing without business grants, private author
notes/history, denied case/library reads, retained source/material snapshots, account relinking,
revocation, suspension, tenant isolation, invalid references, stale saves and concurrent writers.
The preparation browser journey also starts/shares a real session, captures and reloads independent
notes/evidence, checks desktop/mobile layout and revokes the participant's access. Browser inference
remains deterministic; no paid provider calls are required for this slice.

Verification completed with a zero-warning solution build, all 292 integration tests and three
architecture checks passing. The final six session tests were rechecked after adding archived-case
revocation coverage. Frontend/API-generation checks, lint and formatting passed. The native hosted
preparation/session browser journey completed with one success and zero failures; fresh desktop and
mobile captures were inspected. Its interviewer account had no business grants. A monitored scope
capped resources at 8 GiB, zero swap, 1000 tasks and two CPUs; no OOM, task-limit refusal or pressure
cancellation occurred. No paid inference calls or local developer-data changes were made.

For manual acceptance, use a saved candidate preparation: start a session with selected shared
context, inspect the retained plan, share with a linked interviewer and open Interviews in that
account. Capture general and criterion/material notes, reload and inspect My note history. Verify
the organizer still sees only their own notes. Revoke sharing and confirm the participant loses
session access. Report drafting and submission are intentionally unavailable until the next slice.

### Compact controls follow-up

The later 10 November refinement removes interview record tabs and the global pane-hiding/Focus
controls. A two-row header keeps identity/actions above note review/save status and the shared
clock; secondary views open from the actions menu. Mobile agenda/reference buttons live on the
question panel. A flag represents Finish, and Continue reopens timing without changing earlier
intervals. Organizer navigation automatically follows the running clock, including rapid changes;
paused/finished clocks and participant navigation do not move timing. Native TanStack mutation
scopes serialize these updates against the latest acknowledged/cache session version, without
an effect that could move timing during polling or mounting.

Build, formatting, seven clock-policy cases, nine session integration cases and eighteen frontend
cases pass for this refinement. The updated isolated browser journey passed on 10 November with
no skipped cases. It checks automatic rapid navigation, paused browsing, participant isolation,
finish/continue history and the two-row header on both viewports. Fresh organizer, desktop and
mobile screenshots under `.artifacts/hiring/preparation/` were inspected. The owned test scope
exited successfully with no memory-limit, OOM or task-limit events; the developer AppHost was
stopped for this dedicated run, and unrelated projects were preserved.

### Timer and save-loop correction

The overall clock previously ticked locally while topic elapsed time used only the last server
observation. One server-anchored monotonic tick now supplies both displays and budget calculations.
Polling still refreshes the shared session; it is not the display clock.

New private observations and server responses emitted the same evidence properties in different
orders. JSON-text dirty comparison therefore kept resubmitting an unchanged note after every
acknowledgement. Hiring's affected editors now use TanStack structural comparison: object property
order is irrelevant, while array order and changed values remain meaningful. Save acknowledgement
still preserves newer unsaved edits. A small isolated Playwright reproduction of the actual editor
and timer components failed before these fixes and passes afterward; it requires no AppHost or
developer-account access. The hosted journey also asserts a settled notes version and synchronized
timer displays between server observations. Its first attempt failed on the newly added timer's
incorrect accessible-label selector; after correcting that selector, the full isolated journey
passed in 2m19s with no skipped cases and no memory/task-limit events. The scope shut down cleanly.
Frontend's eighteen cases, Hiring type checks/production build, E2E type checks, formatting and
lint also pass. No live model calls were made.

The [worksheet review](03-interview-worksheet-review.md) records the separate conversational
authoring/preparation gaps; timer fixes do not close those product gaps.

### Declarative workspace layout

The interview route declares `staticData.contentLayout = 'workspace'`. The customer shell selects
that mode from active route metadata, with the deepest explicit declaration taking precedence;
standard routes keep ordinary page scrolling. No portal shell matches interview URL strings.
This follows TanStack Router's [static route data](https://tanstack.com/router/latest/docs/guide/static-route-data)
and keeps feature paths outside shared presentation.

The workspace shell uses a dynamic-viewport CSS grid with natural header/footer rows and a
`minmax(0, 1fr)` content row. Nested flex containers use `min-height: 0` and allocate remaining
space to the panes; reference/agenda/notes retain their own scrollers. Expanded sheets use the
same flex layout within their bounded popup. No `ResizeObserver`, viewport listeners, measured
header offset or minimum pixel-height calculation is needed. Private note review scrolls inside
the workspace. Its component is named `InterviewNotesReview`; assessed debrief/report drafting
and submission remain subsequent work.


The cleanup passed all portal type checks, Hiring's production build and the complete isolated
preparation/interview Playwright journey (2m38s, no failed/skipped cases). New assertions cover
normal desktop/mobile and 390×600 layouts without document overflow, visible footer, contained
private-note review, expanded mode and returning to standard layout on the Interviews list.
Fresh screenshots were inspected. The same monitored 8 GiB/no-swap/1000-task/two-CPU test scope
peaked at 4.98 GiB; VM availability stayed above 6.07 GiB.
No scope OOM or task-limit events occurred. No backend behavior, developer data or live inference
was changed. The existing staged review snapshot remains unchanged; cleanup edits are unstaged.
