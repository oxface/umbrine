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

### During-interview workspace

Hiring provides a practical during-interview workspace with relevant Opening/candidate context, prepared questions or work samples, note-taking and evidence capture. Interviewers can use it to support the conversation without following a mandatory script or timer. Interviews natively support multiple participants. A shared interview may have individual preparation, focus, notes and attributable feedback. Interview plans are optional preparation aids; separate personal plans must not be the mechanism for representing multiple participants.

### Reusable plans and candidate briefs

An interview plan is reusable across candidates. Its primary basis is the Opening's requirements, the interviewer's intended focus and available time, with prepared questions or exercises. Preparing another candidate does not require generating a new plan.

Clarified 3 November 2026: the Opening interview plan is the reusable blueprint for one or more
interviewers. It supports an overall time budget and ordered topic sections, each with assigned
interviewer(s), suggested duration and selected questions or exercises with interviewer guidance.
Several interviewers share the plan while retaining independent assessment contributions. The plan
remains an adaptable guide, not a mandatory script or timer. Reusable content authoring precedes
this plan-building slice; candidate-specific briefs remain separate.


A candidate brief examines the particular candidate's permitted CV and selected notes against the Opening's requirements. It highlights relevant background, claims and apparent gaps or uncertainty to verify during the interview. Distinguish missing or unclear evidence in that background from an assessed lack of ability; a preparation brief does not itself establish proficiency or a hiring recommendation.

Both outputs can be drafted with AI and remain subject to human review and adoption. Their selected v1 depth and the plan-context boundary for briefs live in [Hiring v1 scope](02-v1-scope.md#preparation-outputs).

## Assessment drafting inputs

An interviewer can supply written notes and, when available, paste or upload a text transcript for AI-assisted assessment drafting. They select the permitted material to use. Notes alone are sufficient; a transcript is optional.

These inputs follow the [shared text-source rules](../platform/02-data-and-content.md#inference-sources) and [AI source/visibility boundaries](../platform/02-ai-assistance.md#feature-context-and-decisions). A transcript does not grant access to another assessor's hidden contribution. Supporting source material, generated suggestions and the interviewer's adopted judgments retain their separate meaning and attribution.

## Assessment report

Each interviewer's assessment contains both:

- A concise overall summary of strengths, gaps or risks and the interviewer's human hiring recommendation.
- Criterion-by-criterion findings against the Opening's assessment rubrics, with supporting evidence and clearly marked unassessed areas. A participant who cannot judge a criterion can leave it unassessed under the [shared contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions).

AI drafts editable content for both parts; the interviewer reviews and adopts it through the ordinary contribution process. The report remains that interviewer's individual contribution. The configured Hiring approver's comment and progression decision remain separate under the [decision-review rules](#independent-contributions-and-decision-review).

## Independent contributions and decision review

Each participant prepares their own criterion assessments and overall hiring recommendation under the [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions). A shared interview does not make its participants' judgments one jointly authored assessment.

Contribution collection closes automatically once every currently required assessor has submitted feedback, making the assessment ready for the configured Hiring approver's comment and decision. An assessor may leave individual criteria unassessed under the shared rules. Collection closure still permits authorized [pre-decision feedback edits](#feedback-edits-and-decision-history).

The approver reviews all submitted individual results for that assessment. The review retains who assessed each criterion, which criteria they left unassessed, their comments and their individual hiring recommendations. The approver can [request clarification](#feedback-edits-and-decision-history) before adding their own decision comment and making the [progression decision](#pipeline-and-decisions). Preserve the separate assessor contributions and the approver's comment and decision with their attribution.

Hiring does not consolidate the contributions into a combined criterion assessment or merged assessment narrative. The approver makes a decision from the individual results; Growth's consolidation stage remains specific to its review workflow.

## Pipeline and decisions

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

Use an organization-owned shared candidate profile with separate consideration records for each Opening. The profile holds common candidate information; interviews, assessments and progression decisions retain their Opening-specific context. Access to one consideration does not automatically expose every other one, and reuse of prior material must respect source permissions. Candidates need no application user account. Exact names and matching/deduplication rules await focused design.

Prior interviews and assessments can be used as attributed historical inputs for human candidate shortlisting/prioritization and assessment alongside CVs and screening notes. Keep the source Opening, assessment date and original requirements/rubric context visible wherever that history is used, under the source permissions. The new Opening records its own judgment of fit and progression decision against its requirements; a previous hiring recommendation does not automatically determine the new outcome. This use case does not select an automatic candidate-ranking or matching engine. Detailed history discovery, selection and adoption behavior remain for focused design.

Candidate-facing applications and a cross-company marketplace are separate possible expansions. Folio's Case-per-Opening design remains reference context rather than a mandatory implementation shape.

[The candidate ownership decision](adr/0002-shared-candidates-scoped-considerations.md) records the shared-profile/Opening-specific-history boundary. [Platform action rules](../platform/02-personal-work.md) allow separate individually assigned actions for several interview participants.

## Successful-hire Personnel handoff

For a successful hire, a person with the relevant Personnel authority explicitly creates or links the Personnel record using reviewed candidate information. The [ordinary Personnel identity/account rules](../personnel/02-people-and-relationships.md#person-records-and-account-linking) apply; creating the person record and establishing application access retain their separate lifecycles. Onboarding continues through the [existing Personnel workflow](../personnel/02-onboarding-and-offboarding.md#onboarding).

Hiring retains its notes and history under appropriate permissions; employee status does not automatically expose private interview material. Selected conclusions may inform onboarding or probation without becoming approved Growth assessments. Source access and the authority to maintain the target Personnel record both apply to the handoff.

## Open questions

Detailed coordinator/approver permissions, clarification/resubmission mechanics, pipeline template versioning/change rules, candidate matching/deduplication, final consideration terminology and detailed history discovery/selection/adoption behavior require focused design. Access to a shared profile and access to each consideration must be resolved without exposing unrelated private material. Automatic collection closure, approver clarification requests, mandatory approver review of [material post-decision corrections](#post-decision-corrections) with further progression held in that consideration, attributed cross-Opening context reuse with a separate current-Opening judgment, and explicit successful-hire Personnel handoff are agreed. The correction section retains materiality, reassignment and post-handoff questions. Handoff field selection/linking details, interviewer eligibility, assignment assistance and exact operational views remain focused design.
