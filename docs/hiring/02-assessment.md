# Hiring coordination and assessment

[V1 scope](02-v1-scope.md) records which parts of this behavior are selected for the first usable interviewer loop and the remaining release-depth decisions.

## People and interview workspace

An interviewer pool identifies people who can cover particular technologies or assessment areas. An Opening's hiring team and an individual interview's participants are separate relationships. Future assignment assistance may consider expertise, workload and calendars; this does not commit the initial release to automatic scheduling. Candidate assessment must work without a candidate user account; the eventual Personnel handoff should allow linking an existing record.

### Opening preparation review

Confirmed 3 November 2026: preparation review initially has a visible, attributed status. It
helps the hiring team see whether the Opening's assessment preparation has been reviewed;
it does not block interviewing or other work when review is absent or outstanding. Any later
readiness gate requires a separate decision.

A recruiter/coordinator can prepare the request and use AI assistance to suggest assessment scope.
Human subject expertise remains necessary to judge whether proposed criteria, rubric revisions,
targets and intended coverage express the hiring need. Responsibility depends on the person's
expertise and authority rather than a fixed recruiter/HR/technical job-title distinction.

This review is distinct from reusable definition publication and from the Hiring approver's
candidate progression decision. A preparation review does not approve a candidate or automatically
publish definitions.

An Opening initially has one optional coordinator and one optional preparation reviewer, both
selected from applied Personnel records. The same person can hold both responsibilities.
Assignment grants no permissions. Opening maintainers assign these responsibilities; recording a
review requires a separate review permission and the assigned person's active linked application
account. Reading the Opening and its selected reusable definitions retains their source-view
requirements. Review authority does not grant editing, publication or candidate-decision authority.

The visible states are **Not reviewed**, **Reviewed** and **Changed since review**. A review retains
its author, date, optional comment and the assessment setup reviewed. Changes to the description,
background notes, selected type/criterion revisions, rubric content, targets, priorities, assessment
notes or exclusions cause the status to reflect changed preparation. Changing the assigned reviewer
also requires renewed review. Cosmetic Opening name changes, coordinator changes and publication
without content changes do not. The state compares the current setup with the last reviewed setup;
restoring that exact setup restores Reviewed, while intervening edits remain in history.

Interviewer availability, qualifications and coverage retain their separate live warnings; the
preparation status does not certify those relationships. It is visible beside the Opening title
and in its Team and review tab. A changed setup must be explicitly acknowledged before recording
another review; an unsent review comment survives that acknowledgement. Historical review snapshots
remain available in Opening history after later edits or reassignment.

### Interviewer expertise and coverage

Clarified 1 November 2026: pools provide eligible interviewers for the relevant hiring need;
they do not imply that every pool member participates in every candidate interview. People can
record the technologies and assessment areas they can cover. This expertise is distinct from
the particular coverage assigned for an interview and from approved Growth proficiency ratings.
The Opening's main preparation concern is its eligible interviewer pool. Compare expertise with
the Opening's effective requirements: selected Opening type scope plus Opening-specific additions,
exclusions, targets and priorities. Candidate context is not required to maintain that pool.

The organization-wide interviewer pool is a top-level Hiring registry of qualified personnel,
with their assessment areas and willingness to interview. Personnel owns the person identity;
Hiring owns interviewer registration and qualifications. An Opening selects its own pool from
that registry. Registration and selection grant no application permissions.

For each Hiring criterion, qualification records the highest rubric level the person is qualified
to assess, not their own Growth proficiency. Preserve the rubric context for that qualification;
changed revisions or different scales must not silently become equivalent qualifications.
Technology labels provide additional context without establishing criterion qualification.
Several interviewers can qualify for the same criterion, and PM and technical interviewers can
cover complementary areas. Full Opening coverage remains optional. Uncovered included criteria
are preparation warnings, not a save gate. Excluded criteria do not require coverage. Inactive members remain visible in
saved pools and history but do not count toward coverage or appear for new selection.

Expertise belongs to the organization, rather than one Opening. Its changes affect current
coverage wherever that person is selected. Pool and expertise changes retain attributable history
and have separate versions from Opening authoring. Registry maintenance is separate from Opening selection authority; source visibility follows
the [delivered authority boundaries](03-interviewer-pools-implementation.md#authority-and-persistence).

Later participant selection should also consider the candidate's relevant technologies and areas
to verify, rather than selecting people from the Opening type alone. Reusable pool defaults or
links on Opening types remain focused design.

An interview can be conducted by one person or several. For example, one interviewer who can
assess .NET, React, Angular, AI-augmented development and AI engineering can cover those areas
in a solo interview. Different areas do not automatically require different people. Several
participants can also assess overlapping areas, retaining their independent contributions.

Selection assistance can compare qualifications with the Opening scope and targets to show,
for example, coverage of 14 of 15 criteria and the remaining gap. Show the combined coverage of
the selected people as well as what another eligible interviewer would add. These suggestions
can be deterministic; they do not require inference.

Availability, workload and requested participant counts can extend that assistance later; they
are not prerequisites for manually choosing participants. Intended coverage is a preparation aid,
not proof that a criterion was actually assessed. Unassessed criteria retain their ordinary meaning.

### Technology scope for assessment qualifications

The 4 November simplification retains a common Backend Engineering rubric and records optional
multiline technology/specialism context per qualification, such as "Node.js backend; not
Python/Java/.NET" or "Cloud engineering: Kubernetes (k8s) operations". The selected rubric level
remains the explicit criterion qualification. The text is context for humans and later assistant
suggestions; it does not claim expertise in every implementation of that criterion. Missing text
means unspecified context, not universal stack coverage. Profile-wide specialism notes remain
available for broader context.

Context is retained in profile/history and displayed alongside Opening pool coverage. The current
pool compares criterion, rubric revision/fingerprint and target level; its count is not a
candidate-specific stack suitability check. There is no exact-tag technology matching or alias
catalogue. Future assistance should interpret Opening requirements, candidate narrative evidence
and per-criterion context, explain proposed matches and gaps, and leave participant/content
selection to a human. Accepting .NET or Java/Spring Boot or Python differs from requiring all
three. A separate .NET criterion is useful when it adds distinct assessment meaning rather than
copying the general backend rubric.

The [implementation](03-interview-content-timing-and-scope.md) owns nullable metadata persistence
and verification. Editing context, notes or willingness does not reconfirm a stale rubric;
changing the actual criterion/revision/maximum-level assertion requires current source validation.

### During-interview workspace

Hiring provides a practical during-interview workspace with relevant Opening/candidate context, prepared questions or work samples, note-taking and evidence capture. Interviewers can use it to support the conversation without following a mandatory script or timer. Interviews natively support multiple participants. A shared interview may have individual preparation, focus, notes and attributable feedback. Interview plans are optional preparation aids; separate personal plans must not be the mechanism for representing multiple participants.

The [interview workspace](03-interview-session-implementation.md#during-interview-workspace)
keeps the active question beside private evidence capture, with free section discussion, general
notes and a reviewed shared candidate reference. Navigation between prepared and backup material
is unrestricted; viewing a question does not establish assessment coverage. Notes attach to their
question/section without requiring manual tagging for each observation.

### Reusable plans and candidate briefs

Clarified 3 November 2026: the Opening interview plan is a reusable **blueprint of assessment
areas and time**, prepared independently of the eventual candidate and interview participants.
It describes an explicit overall interview time budget and a time budget for each ordered
section, with intended criterion coverage and participant responsibilities such as PM or technical
interviewer. Section budgets are planned allocations, distinct from estimated question durations. Named participants
and concrete questions/exercises are selected during interview preparation, not fixed by the
blueprint. This supersedes the earlier description of selected questions on the Opening plan.

Section boundaries also define expected handoffs when the active interviewer changes. The
blueprint identifies the responsible role for each section; preparation maps those responsibilities
to actual participants. Show section allocations against the overall budget, including unallocated
or overallocated time, and make the expected handoff points visible. Changing a section's budget
must expose the effect on later handoffs and the total; a conversational method does not silently
borrow another interviewer's allocation. This does not introduce automatic speaker switching,
mandatory timers or calendar scheduling.

**Interview preparation** adapts that blueprint for the actual candidate and participating
interviewers. It selects suitable reusable questions/exercises, optional conversation prompts,
follow-ups and participant responsibilities. Selection considers the Opening's effective scope,
candidate context, interviewer qualifications, technology applicability, personal exclusions,
available time and the [interview method](#interview-method-and-personal-style). The same question
may be unsuitable for one interviewer but available to another; exclusions are personal, not a
blanket exclusion for the whole panel. Manual selection remains fully usable. Preparation does
not implicitly draft new shared library content; authors can explicitly use the ordinary authoring
flow to fill a gap. Both blueprint and prepared material remain adaptable guides rather than a
mandatory question checklist, script or timer. Assessment contributions remain independent.

The [blueprint implementation](03-opening-interview-blueprint-implementation.md) owns
manual/native AI planning, section budgets, handoffs and advisory allocation/coverage warnings.
The [preparation implementation](03-interview-preparation-implementation.md) owns candidate-specific
participant/material selection, saved-source checks and native private Draft/Refine/Apply
assistance. The [interview-session implementation](03-interview-session-implementation.md) owns
explicit sharing of a retained plan and reviewed context, plus independent private notes/history.
[Assessment reports](03-interview-assessment-drafts-implementation.md) and the
[Hiring workflow](02-recruiting-workflow-proposal.md) own publication and approver progression.

### Preparation feasibility

Questions and exercises have [estimated interview duration](02-definitions.md#questions-exercises-and-interviewer-guidance).
Preparation checks the available eligible material against section budgets and intended coverage.
Structural sections such as introductions and candidate questions can reserve time without a
library-content requirement; feasibility checks apply where assessment material is expected.
For example, a 15-minute backend section with only 9 minutes of eligible, distinct material should
show a shortfall and offer explicit selection/authoring or plan adjustment. One item linked to
several criteria must not inflate the available time by counting once per link. Missing duration
estimates are uncertainty, not zero-duration material or proof that preparation fits.

Unused selected time can intentionally reserve follow-ups and transitions; it is not itself a
coverage gap. Preparation can attach a discussion guide to selected material, starting from
reported work with conditional deeper/simpler probes and a neutral fallback. It preserves the
shared question. A shorter use-specific estimate must explain the reduced scope and omitted
depth; it cannot promise full coverage of the original exercise. Navigation/timing alone is
not evidence that a question was asked or answered.

The working recommendation is an advisory warning, consistent with the optional preparation aids;
there is no selected hard gate. Estimated time is a planning aid, not proof of assessment coverage:
conversation depth, follow-ups and overlap affect actual duration. Expose why content is unavailable
without leaking private reasons from another interviewer's exclusions. Unavailability stays visible
per person, so a reader who knows the other conditions can infer that a particular item was
excluded by that person; the reason and the exclusion record stay private
([inference note](03-interview-preparation-implementation.md#selection-and-feasibility)). The [manual preparation increment](03-interview-preparation-implementation.md#selection-and-feasibility) implements advisory distinct-item time, unknown-estimate and qualification/material coverage checks. Native assistance proposes selections with explicit human adoption; globally optimal packing is not claimed.

### Interview method and personal style

Optional **interview method** instructions guide how preparation is structured. Organization
instructions can describe a common flow, for example PM introduction → technical discussion →
PM questions → candidate questions. An interviewer's **personal method** can describe their
preferred delivery, such as exploring each technical area as a conversation rather than a
sequence of isolated questions and answers. A conversational method can still use prepared prompts,
exercises and follow-ups; it does not require scripting or assessing every library item.

Organization structure and personal style can inform the same preparation. Only selected,
permitted instructions enter assistant context; applying personal guidance must preserve the
Opening's assessment scope, authorization, independent-feedback rules and human judgment. A shared
blueprint must not silently publish private personal instructions. Department-specific inheritance
is future scope; no department model is required for initial organization/user instructions.
Organization method is shared with interview-content viewers and maintained by content
maintainers. Personal method belongs to the current author within that organization; other
participants' private methods are not loaded. Both inform question authoring and preparation.
Explicit author requests override style defaults, while blueprint constraints, source fidelity,
authorization and assessment boundaries remain mandatory. Applied material can reflect a method
without publishing the private instructions themselves. Combining several participants' methods
and department inheritance remain later design. See the
[implementation boundary](03-conversational-preparation-implementation.md).

### Candidate brief

A candidate brief examines the particular candidate's permitted CV and selected notes against the
Opening's requirements. It highlights relevant background, claims and apparent gaps or uncertainty
to verify during the interview. Distinguish missing or unclear evidence in that background from
an assessed lack of ability; a preparation brief does not itself establish proficiency or a hiring
recommendation. It is source material for interview preparation, not the prepared question selection.
Use “candidate brief” for this pre-interview summary; “debrief” is not its name.

The brief records advisory source warnings against individual included criteria:

- **Missing evidence:** the supplied sources do not establish a requirement; this means unknown,
  not lack of ability.
- **Reported mismatch:** a source explicitly describes something that conflicts with an actual
  Opening requirement. An accepted technology alternative or an optional requirement is not a
  mismatch merely because it differs from one interviewer's expertise.
- **Conflicting sources:** supplied sources make unresolved, incompatible claims.
  Attribute the conflicting claims and their sources; an explicit correction that supersedes an earlier claim is not itself
  an unresolved conflict.

Warnings retain their source-field references and can be edited, added or removed through the
ordinary brief authoring process. A compact summary shows the associated criterion and Opening
priority. Priority describes the Opening's requirement, not candidate proficiency or a rejection
threshold. No warnings is not proof that all requirements are met. A brief never advances or
rejects a candidate automatically. CV text, selected candidate background and screening notes remain separate, optional inputs;
this does not prescribe when external recruiting or screening must happen.

Blueprints, briefs and interview preparation can receive AI assistance and remain subject to human
review and adoption. Their selected v1 depth and the brief-generator boundary live in
[Hiring v1 scope](02-v1-scope.md#delivered-interviewer-loop).

## Assessment drafting inputs

An interviewer can supply written notes and, when available, paste or upload a text transcript for AI-assisted assessment drafting. They select the permitted material to use. Notes alone are sufficient; a transcript is optional.

These inputs follow the [shared text-source rules](../platform/02-data-and-content.md#inference-sources) and [AI source/visibility boundaries](../platform/02-ai-assistance.md#feature-context-and-decisions). A transcript does not grant access to another assessor's hidden contribution. Supporting source material, generated suggestions and the interviewer's adopted judgments retain their separate meaning and attribution.

## Assessment report

Each interviewer's assessment contains both:

- A concise overall summary of strengths, gaps or risks and the interviewer's human hiring recommendation.
- Criterion-by-criterion findings against the Opening's assessment rubrics, with supporting evidence and clearly marked unassessed areas. A participant who cannot judge a criterion can leave it unassessed under the [shared contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions).

The overall recommendation uses **Strong No, No, Maybe, Yes or Strong Yes**, with the author's
own impression notes. It is separate from criterion proficiency and remains human-owned. The
assistant can help express that impression in the organization/personal interview-method style,
but cannot change the rating, invent support or hide contrary evidence. Unassessed areas,
below-target findings and explicit Opening/type requirement mismatches remain visible, including
in a positive summary. Missing evidence is uncertainty, not a failed requirement.

AI drafts editable content for both parts; the interviewer reviews and adopts it through the ordinary contribution process. The report remains that interviewer's individual contribution. The configured Hiring approver's comment and progression decision remain separate under the [decision-review rules](#independent-contributions-and-decision-review).

### Publication and external handoff

Apply adopts an AI proposal into the editable assessment; it does not publish the assessment.
An explicit **Publish assessment** action works for manual and AI-assisted authoring. It requires
a saved overall recommendation and summary, and a reason/evidence for any assessed rubric level.
Criteria may remain unassessed; explicit gaps and below-target findings remain visible rather than
blocking the author's recommendation. Selected evidence must still be available and acknowledged.

Publication retains an immutable version of the assessment, selected sources and applicable methods.
The adopted recommendation, summary, findings and requirement gaps become immediately readable by
currently admitted interview participants, including the organizer. Readers do not have to publish
their own assessment first. Drafts, raw sources, private impression notes, methods and assistant
conversations remain author-only; source identifiers are omitted from the shared result.
This standalone interview flow supports external recruitment systems without waiting for an
internal feedback-collection or approver workflow.
The author can read and copy the summary or full adopted report into an external recruiting system.
Copied text includes the recommendation and known gaps; private impression notes, raw source fields
and method instructions are excluded. Information deliberately adopted into the report remains part
of the copied report and must be reviewed before sharing.

**Start revision** creates an editable copy with a new revision number. Earlier published versions
remain readable and copyable by admitted participants, including while a new draft is in progress.
Later notes or method changes do not rewrite them. Revoking interview access also revokes access to
published assessments. Publishing does not change candidate progression or contact an external
system. The future collection/approver workflow below remains separate.

## Screening decisions for an Opening

An authorized human can record **Proceed to interview** or **Reject for this Opening** beside
its candidate brief. This is separate from interview assessment and the later Hiring approver's
progression decision. A rejection requires a reason; every subsequent decision also requires
one. Reconsideration records a new decision without erasing the previous decision or evidence.

The decision belongs to one Opening consideration. It does not change the shared Candidate,
other considerations, an external recruiting system or interview assignments. Archiving is a
separate administrative operation. AI can highlight source gaps but cannot take this decision.
A saved brief is optional for manual screening; missing or stale evidence remains visible.

Retain the human actor, time, reviewed brief and source versions and evidence with each decision.
Changes to the brief or its sources flag the previous decision for review without silently
changing its outcome. Explicit decision authority does not grant access to otherwise hidden
candidate cases or their sources.

## Independent contributions and decision review

Each participant prepares their own criterion assessments and overall hiring recommendation under the [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions). A shared interview does not make its participants' judgments one jointly authored assessment.

For the planned internal collection/approver workflow, contribution collection closes automatically once every currently required assessor has submitted feedback, making the assessment ready for the configured Hiring approver's comment and decision. An assessor may leave individual criteria unassessed under the shared rules. Collection closure still permits authorized [pre-decision feedback edits](#feedback-edits-and-decision-history).

The approver reviews all submitted individual results for that assessment. The review retains who assessed each criterion, which criteria they left unassessed, their comments and their individual hiring recommendations. The approver can [request clarification](#feedback-edits-and-decision-history) before adding their own decision comment and making the [progression decision](#pipeline-and-decisions). Preserve the separate assessor contributions and the approver's comment and decision with their attribution.

Hiring does not consolidate the contributions into a combined criterion assessment or merged assessment narrative. The approver makes a decision from the individual results; Growth's consolidation stage remains specific to its review workflow.

## Pipeline and decisions

The [first Hiring workflow slice](02-recruiting-workflow-proposal.md) applies this direction to
the company pilot and defines the scope and acceptance cases.

An Opening can adopt an organization-owned pipeline preset and configure its stages, expected activities, responsible participants and progression decision points. Publication belongs to the Opening lifecycle; candidates progress independently. A stage can contain several interviews or other assessment activities. Template edits must not silently rewrite active candidate history; exact versioning and change rules await detailed design. A general workflow builder is not selected.

Interviewers assess the candidate against individual rubrics and separately provide an overall hiring recommendation. That recommendation is their human judgment, not a mechanically calculated result of rubric scores or target thresholds. The configured Hiring approver determines progression through the [decision review](#independent-contributions-and-decision-review). The same person may perform both responsibilities when the Opening permits it; their own assessment contribution still follows the shared independent-preparation rules. Business decisions and AI suggestions remain distinct, and AI does not automatically advance or decline a candidate.

Assessment-based progression requires submitted feedback from every currently required assessor. An assessor can leave individual criteria unassessed under the shared rules; failing to submit any feedback remains nonresponse. Excusing a missing contribution cannot stand in for required feedback. If a required responsibility is reassigned, the replacement must provide the feedback before progression.

## Feedback edits and decision history

While the progression decision is pending, the Hiring approver can return selected feedback contributions for clarification. Their authors revise and resubmit the feedback for the approver's review; the progression decision remains pending.

Before a progression decision relies on feedback, its authorized author may edit it, including after submission or collection close while the decision is still pending. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) apply to preparing and submitting revisions. Preserve the original independently prepared submission, attributed clarification requests and later authored revisions, including revisions made after peers' results become visible.

### Post-decision corrections

Once a progression decision has used feedback, preserve the contribution versions used together with the approver's comment and decision. Later corrections must be explicit and must not silently rewrite the recorded decision or its basis.

A material correction to feedback used in a Hiring decision requires the configured Hiring approver to review it and explicitly record whether to keep or replace the outcome. Examples include a changed criterion rating or hiring recommendation. This review requirement was confirmed on 22 October 2026.

Keeping the outcome records the review without rewriting the original decision or its evidence versions. Replacing the outcome requires a new authorized decision. Preserve the correction and review with their attribution. Neither route automatically rolls the candidate back or repeats later work.

While that review is pending, further progression decisions for the same candidate's consideration in the same Opening must wait. Keep the recorded stage; permitted preparation and feedback can continue there. This hold does not extend to other considerations or other candidates. The approver's recorded keep-or-replace outcome resolves the review; any subsequent progression still requires its normal feedback and authorization checks. This pending-review rule was confirmed on 22 October 2026.

Detailed materiality handling, review assignment when the original approver is unavailable and follow-up after a successful-hire handoff remain focused design.

## Candidates across Openings

Use an organization-owned shared candidate profile with separate consideration records for each Opening. The profile holds common candidate identity, its reusable CV and candidate background notes; screening, briefs, interviews, assessments and progression decisions retain their Opening-specific context. Access to one consideration does not automatically expose every other one, and reuse of prior material must respect source permissions. Candidates need no application user account. The UI calls these records Candidates within an Opening and Openings within a candidate profile; consideration remains the internal relationship name. Automatic matching/merging and detailed deduplication remain deferred.

A new Opening case selects the current candidate CV automatically. It retains that copy when the
shared CV changes. The case offers an explicit refresh, preserving earlier source/audit snapshots
and leaving its screening notes unchanged; an adopted brief then needs review against the changed
source. Candidate background notes are a separate, optional source: reusable role preferences,
availability or attributed clarifications about the CV. They are not Opening screening, private
interviewer feedback or assessed proficiency. An author explicitly selects them for an Opening,
which saves a separate copy. They are never copied into screening. Selecting or refreshing this
copy and removing it from brief context are attributable changes; each affects only that case.
Shared profile edits do not silently replace the selected copy. Unselected background is visible
as shared candidate information to authorized viewers, but is not supplied as a brief source.
Private Opening screening never flows back into the shared profile or another case automatically.

An Opening can add an existing candidate or register a candidate and their first case together.
Email and a recruiting-system name plus external candidate ID provide advisory match suggestions,
including archived profiles. Email is changeable and not unique identity; keep an internal identity
and require explicit reuse. External IDs are compared within their named system, not across systems.
Neither suggested matches nor identical emails merge records or grant access to private cases.

Prior interviews and assessments can be used as attributed historical inputs for human candidate shortlisting/prioritization and assessment alongside CVs and screening notes. Keep the source Opening, assessment date and original requirements/rubric context visible wherever that history is used, under the source permissions. The new Opening records its own judgment of fit and progression decision against its requirements; a previous hiring recommendation does not automatically determine the new outcome. This use case does not select an automatic candidate-ranking or matching engine. Detailed history discovery, selection and adoption behavior remain for focused design.

Candidate-facing applications and a cross-company marketplace are separate possible expansions.

[The candidate ownership decision](adr/0002-shared-candidates-scoped-considerations.md) records the shared-profile/Opening-specific-history boundary. [Platform action rules](../platform/02-personal-work.md) allow separate individually assigned actions for several interview participants.

## Successful-hire Personnel handoff

For a successful hire, a person with the relevant Personnel authority explicitly creates or links the Personnel record using reviewed candidate information. The [ordinary Personnel identity/account rules](../personnel/02-people-and-relationships.md#person-records-and-account-linking) apply; creating the person record and establishing application access retain their separate lifecycles. Onboarding continues through the [existing Personnel workflow](../personnel/02-onboarding-and-offboarding.md#onboarding).

Hiring retains its notes and history under appropriate permissions; employee status does not automatically expose private interview material. Selected conclusions may inform onboarding or probation without becoming approved Growth assessments. Source access and the authority to maintain the target Personnel record both apply to the handoff.

The [first-slice handoff](02-recruiting-workflow-proposal.md#confirmed-hire-employment-and-probation)
defines the planned confirmation, Personnel employment period, and probation entry.

## Open questions

Detailed coordinator/approver permissions, clarification/resubmission mechanics, pipeline template versioning/change rules, automatic candidate matching/merging, final consideration terminology and detailed history discovery/selection/adoption behavior require focused design. Access to a shared profile and access to each consideration must be resolved without exposing unrelated private material. Automatic collection closure, approver clarification requests, mandatory approver review of [material post-decision corrections](#post-decision-corrections) with further progression held in that consideration, attributed cross-Opening context reuse with a separate current-Opening judgment, and explicit successful-hire Personnel handoff are agreed. The correction section retains materiality, reassignment and post-handoff questions. Handoff field selection/linking details, interviewer eligibility, assignment assistance and exact operational views remain focused design.

## Optional live timing and private debrief preparation

The organizer can run a shared interview clock against the total, section and question budgets.
While running, organizer navigation moves the timed discussion automatically; participant navigation does not. Paused and finished clocks stay stopped until explicitly continued. Pause/resume and returning to a question
retain the actual timed intervals; budget warnings support pacing rather than assessing a candidate.
The current topic warns in the final fifth of its estimate and at the budget boundary.
Each interviewer continues to capture their own private observations. They can instead paste notes
afterward and review them without ever using the clock. Finishing timing does not submit feedback
or reveal private notes. Finish opens the organizer’s own private assessment once their notes
are saved; other participants keep their current workspace. Continuing afterward preserves prior timing and excludes the stopped gap. The [session implementation](03-interview-session-implementation.md#shared-clock)
records the current workspace and its boundary before assessed reports/submission.
