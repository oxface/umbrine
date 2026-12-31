# Interview sessions and private evidence

Sessions retain prepared interview context and support flexible capture. The
[assessment editor](03-interview-assessment-drafts-implementation.md) separately owns drafting,
publication and copying. [Assessment behavior](02-assessment.md) owns business semantics.

## Starting and finding an interview

The candidate case's Interviews tab starts from current, explicitly saved preparation. The session
retains candidate/Opening names and description, preparation version, section order/text/budgets,
participant assignments, published material revisions and criterion/target/rubric snapshots.
Later source edits do not rewrite it; archived published material remains referencable. One case
can have several explicitly started standalone sessions. Starting from a candidate workflow
activity attaches its session in the start transaction and shares the saved plan with the
explicitly selected, currently linked assessors. The active slot retains its one attached
session across a retry. See the [workflow progression rules](02-recruiting-workflow-proposal.md#recruiter-queue-and-progression-rules).

The top-level Interviews collection lists sessions created by or explicitly shared with the current
account, newest first, with search, server pagination and shared table/mobile-card presentation.
A shared interviewer needs no candidate-case/library grant. A case link is shown only to the creator
while they can maintain that case.

The preparer can review selected saved brief excerpts and explicitly copy them into Shared interview
context. Starting/sharing retains that reviewed text, not raw CV, screening, background fields or
private conversations. Existing sessions allow the organizer to edit/save the shared reference with
version checks and audit. Missing references are not automatically backfilled. Useful reference text
identifies reported jobs/projects, roles, technologies and concrete responsibilities to probe.

## During-interview workspace

Interview routes opt into the shell's wide workspace layout through route metadata. Two compact
control rows hold identity/actions, note review/save status and organizer clock controls. Plan,
sharing, published assessments and histories open through Base UI menu/panels rather than tabs.
Expand workspace uses the shared full-screen sheet while retaining form/navigation state.

Desktop uses a searchable section/question agenda, current discussion with pinned question notes,
and candidate reference/general notes. Question/reference text scrolls independently from notes;
smaller screens use responsive sheets. Section headings open free-discussion notes directly.
Questions and backup material can be visited in any order, with Previous/Next and Alt+Left/Right
outside text editing. Navigation and timers never imply that a question was asked or assessed.
Follow-ups, interviewer cues and retained rubric/target information use shared collapsibles.

Typing creates evidence linked to the selected section/material. A criterion is attached only for
an unambiguous single-criterion scope. Existing multiple observations remain independently editable.
General, section and question notes use one TanStack Form and shared autosave/recovery, preserving
newer edits while earlier saves finish. Review my notes uses those same private observations and
supports after-the-fact capture without using the clock.

Selected topic and topic scroll positions are preferences scoped by account, organization and
session. Browser preferences contain no notes or candidate text; unavailable storage falls back
to in-memory navigation. Note icons show nonempty evidence for the current author only.

## Shared clock

Only the organizer with current case-maintenance authority controls Start/Pause/Finish/Continue.
Start or Continue times the current topic. Explicit organizer navigation switches a running topic;
participant navigation, polling and opening the page do not. Paused/finished clocks remain stopped
while browsing. Rapid control/navigation operations serialize against the last acknowledged session
version rather than overwriting each other.

Server-backed relational time slices record boundaries. Topic, section and total elapsed values sum
those same slices, excluding pause/finished gaps; section totals include free discussion and material.
Local display interpolates from the server observation, keeping clocks synchronized. Question and
section budget warnings are advisory, including near/exhausted question warnings at 80%/100%.

Finish closes the current interval and opens the organizer's own assessment after notes save;
other participants stay in place. Continue creates another interval without changing earlier slices.
Finish without Start remains valid and invents no elapsed time. Creation time is separate from timed
work. Timing is not persisted in localStorage and never assigns assessed levels.

## Explicit sharing and independent privacy

Admission requires active organization membership and either session ownership or explicit sharing
to the currently linked Personnel account. Relinking does not transfer an old account's grant.
The organizer controls sharing; revocation, suspension and changed linkage remove access.

Sharing admits the curated session/reference and published assessments, not the candidate case,
raw sources, libraries, another author's working notes, draft assessments, history or assistant chat.
Each author has separate note/report versions. Two tabs for the same author receive optimistic
conflicts; clock/reference changes use the separate session version. Published-result visibility
follows the [publication contract](03-interview-assessment-drafts-implementation.md#publication-and-immutable-versions).

## Persistence and transactions

Hiring owns session, section, criterion, participant, private-note/evidence and time-slice tables.
Tenant-scoped relationships and immutable snapshots preserve retained context. Starting an interview
is serializable, because it reads the preparation and its sources without locks. The clock, sharing and
reference read one snapshot at repeatable read, and the session version refuses a second overlapping
control of the same session. Controls of different sessions never refuse each other. Note versions
stay independent.

A notes save reads one snapshot at repeatable read, so authors who save at the same time never refuse
each other. The notes version and the unique index on organization, session and author refuse a second
overlapping save by the same author.

Business mutations and typed audit commit together. Session history and own-note history have
separate read authority. No calendar booking, external ATS update or automatic assessment is implied.

Regression coverage belongs to the real service/HTTP boundaries and the isolated preparation
journey: sharing/relink/revocation, source snapshots, independent notes, autosave races, clock
transitions/concurrency, note-only capture and desktop/mobile usability. Current test commands and
resource limits live in the [testing guide](../architecture/03-testing-and-performance.md).
