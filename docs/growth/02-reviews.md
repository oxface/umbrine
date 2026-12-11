# Performance review behavior

## Requests, preparation and initiation

An employee with an active, linked Personnel profile can request a review in Employee Portal
and track its status there. They may include a private note and can withdraw a request while it
awaits HR. An employee can have one unresolved request at a time.

Growth's **Performance reviews → Requests** lists requests for employees for whom the reader
currently has [assigned HR responsibility](../personnel/02-people-and-relationships.md#hr-responsibility)
and permission to prepare reviews. HR can decline with a reason visible to the employee or open
a linked preparation draft. If the employee already has an open draft, such as one prepared from
the review schedule, HR continues that draft instead of getting a second one. While a review is
already in progress, opening a draft from a request is refused and HR can decline instead. The request note stays in the request. The employee sees preparation
progress, and assigned HR uses the usual **Start review** action when the formal review is ready.

Reviews more frequent than the configured regular interval are exceptions for HR to consider. Reasons include the [focused-review scenarios](#review-scope-and-occasions) and unusually positive or negative events. A request or recurrence indication supplies context for HR's decision rather than starting a review automatically.

Before initiation, HR coordinates the review's scope, participants, availability and expected timing, including any configured self-assessment stage. Assessors need enough time to contribute; review timing is agreed during preparation. Exact preparation checks and how availability/timing are recorded require focused design.

Normally, end the employee's previous performance review through approved closure or [cancellation](#review-cancellation) before starting the next one in the same organization. This applies to full, partial and early reviews. It governs separate review processes; assessors within one review still contribute in parallel according to its configured stages. Detailed handling of exceptions and preparation for a subsequent review remains focused design.

### Profile-based setup and participant suggestions

Personnel owns dated current job-profile assignments; Growth owns the definitions. Preparation selects current and target published profiles with their exact revisions. A single current Personnel assignment is suggested automatically; concurrent assignments require HR's choice. **Use full profile** replaces the draft scope with every profile skill and expected level after explicit confirmation. **Add profile skills** adds missing entries without overwriting existing selections. HR can still prepare a custom or partial scope. Profile selection never proves achievement or changes the person's company assignment.

Existing mentors and assessors on the active roadmap are suggested with current responsibility
readiness. Preparation also shows the employee's direct manager as of the organization's local
date. An active, linked manager appears in the same table with eligibility for each review role.
HR confirms formal review assignments. The recorded selection is independent of later handovers.
The participant table also suggests independent, currently eligible people whose
[self-declared capabilities](02-development.md#classification-and-assessment-capabilities) match the
saved draft skill scope. **Declared assessor coverage** shows which skills have a match among
people selected for an assessment stage. **Shared evidence** on a participant row shows only
the summaries that person attached for matching skills. Source reviews retain their ordinary
admission and feedback visibility. An uncovered skill calls for HR judgment and leaves
the review available for normal initiation. One participant table allows the same independent person to hold compatible assessment, consolidation and approval responsibilities. Ordered stages remain configurable.

The agreed navigation direction gives HR a **Performance reviews** entry in Personnel that opens
the same Growth-owned workspace. The Personnel entry is planned. Current assessment authority
and participation follow the review's existing rules.

### Meeting attendees

Assigned HR with review preparation authority can plan the review meeting from **Meeting attendees**.
The employee is shown as the subject, and HR selects any additional active organization members.
The roster can include an HR facilitator or manager without an assessment assignment. Meeting
attendance is planning information. Formal assessments, approval, and access to review material
require their own authorized assignments. Record attendees while the review is open and read
the saved roster after closure. Schedule the meeting using the organization's usual calendar.

## Review scope and occasions

Performance reviews can cover the full relevant assessment scope or selected skills, rubric points and other career requirements. Full and partial describe coverage within the same review process, including reviews addressing a closed outcome. They follow the same independent contribution, consolidation and final approval/closure rules. Previously assessed requirements can supply inputs under the [assessment reuse rules](02-development.md#assessment-reuse); a partial review does not require repeating every earlier assessment.

Authorized HR staff must be able to adjust a review's assessment scope and participant assignments manually, including selecting fewer participants for a focused review. Growth owns review administration and the assessment lifecycle. Changes follow the [shared contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions) and preserve [closed-result finality](#closure-and-subsequent-assessments).

Supported reasons for a partial or early review include:

- Verify modest progress when a full reassessment would take disproportionate time.
- Reassess the remaining gaps toward a next position, shortly after the previous review if appropriate, to inform a position decision.
- Verify that known gaps have been closed after a position was granted in advance with those gaps acknowledged.
- Reassess affected requirements after a rubric or skill catalogue changes, including skills being added, retired or split.

Scope describes what is being assessed; an early review describes timing relative to the regular cycle. The examples above can justify an early review. Other catch-up development ordinarily continues through the [regular roadmap](02-development.md#roadmap-planning-and-agreement).

Requirements outside a partial review's scope are not newly assessed by that review. The [Personnel confirmation rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels) preserve existing levels for omitted or unassessed skills and distinguish selected-point findings from full-level confirmation. Position decisions remain separately authorized Personnel actions.

Framework changes can prompt targeted reassessment without rewriting earlier reviews or assuming equivalence between old and new skills. The [definition history](../platform/02-data-and-content.md#historical-definitions-and-removal) and [changed-requirement reuse rules](02-development.md#assessment-reuse) continue to apply; adding, retiring or splitting a skill does not itself establish proficiency against the replacement requirements.

## Regular review recurrence

In **Growth → Performance reviews → Schedule**, members with **Configure performance review
recurrence** can set an organization default and career-level rules. Each rule can set a review
interval and preparation lead in calendar months or use tracking-only mode. Match a rule against the
career level on a current dated Personnel job assignment, ignoring case. When concurrent assignments
have different levels, assigned HR chooses the one that governs cadence. An ended assignment stops
governing cadence. Employees without a matching rule use the organization default.

The default starts in tracking-only mode. Assigned HR sees the last approved review or
**No approved review yet**. Tracking-only mode leaves recurrence targets and reminders off.
Dates use the organization's working-calendar time zone. Month arithmetic uses the last valid day
when the destination month lacks the original day.

Anchor the interval to the previous review's final business approval/closure date, as confirmed
on 22 October 2026. Calculate the next target from that date and the preparation indication
backward from the target. For example, approval on 15 March 2026 with an annual interval and
one-month lead gives a 15 March 2027 target and a 15 February 2027 preparation date.

An approved and closed partial or early review counts as the latest completion and starts the next
interval from its closure date. A cancelled review leaves the recurrence anchor in place.

When the employee has an active cadence, assigned HR with preparation permission can optionally
set their first target date before their first approved closure in Umbrine. It can align with probation,
joining date or an existing company review cycle. The Schedule tab shows the target, preparation
date and whether the review is upcoming, due for preparation, overdue, in preparation or in review.

When preparation is due or overdue, the current eligible HR assignees see a reminder in Employee
Inbox and a notification in Employee Notifications. Marking the notification read leaves the Inbox
task actionable. The first eligible email scan sends a single reminder per recipient and target to
the account's verified sign-in email when managed delivery is enabled. The reminder is dated by the
later of the preparation date, when its target was recorded (the first target or the approved
closure it follows) and when the recipient became the employee's assigned HR. The
[email start rule](../platform/02-personal-work.md#notifications-and-reminders) uses that date, so
a target set today with a past preparation date is still emailed. The Inbox, notification and
email links open that employee's schedule in Growth. The Inbox and notification links identify the
employee by slug; the email link carries the employee's opaque person ID instead, so a name-derived
slug never appears in a mailbox. The schedule endpoints accept either form. **Prepare review** creates an ordinary
draft and reuses an existing review when one is already open. The reminder clears when a draft or
active review exists, the employee is no longer available, the HR assignment or permission ends, or
scheduling is disabled. Cancelling a draft or active review makes a still-due reminder eligible
again. Assigned and authorized HR still explicitly starts the formal review.

### Plan review meetings

Assigned HR can select employees in **Schedule**, enter a future date range and a daily meeting
capacity, then preview dates. The proposal fills working days around the coordinator's existing
bookings, skips holidays and observed days off, and prioritizes the earliest review targets.
HR can adjust individual dates before saving. People left blank keep their current plan. Saving
rechecks current assignments, working days, capacity and meeting versions for the whole batch.

The planned meeting date is separate from the recurrence target and is available in tracking-only
mode. The monthly **Review meeting calendar** shows saved dates for the employees currently
assigned to the viewer. A saved date can open normal review preparation. Formal initiation and
approval remain explicit. Approval clears the current meeting plan for the next cycle.

## Assessment stages

Configure assessment contributions as ordered stages. The default is employee self-assessment, then independent parallel assessor contributions, consolidation and final business approval. Self-assessment and additional assessment stages remain configurable. Assessors within the same stage work in parallel.

Authorized assessors in later stages can read and reference the submitted results of completed earlier stages, including employee self-assessment when it comes first. Assessors within the same stage prepare their contributions independently under the [shared contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions). Their current-stage results remain hidden from one another until that stage's contribution collection closes; submitting one's own contribution does not release peers' results early.

Source permissions apply to earlier-stage results as well as [historical review and roadmap inputs](#review-input-assembly). Summaries and AI assistance follow the same stage boundaries.

Once a stage's required contributions are submitted, it closes and activates the next configured assessment stage automatically. After the last assessment stage, the system activates work for the [configured consolidator](#contributions-consolidation-and-approval). Submitted contributions can include unassessed points under the shared rules. Missing required contributions need authorized coordinator handling under the [responsibility-readiness rules](../platform/02-personal-work.md#responsibility-readiness); expiry of a deadline does not supply feedback or fulfill a required responsibility.

When a stage opens, its currently eligible participants see **Performance review assessment
assigned** in Employee Notifications and receive a managed email if their sign-in address is
verified. A return of a submitted contribution produces a distinct revision notification. Each
link opens only that participant's assigned contribution, and saving work in progress leaves the
existing notice in place. Submitting, removing the assignment, or losing eligibility clears it.

The designated consolidator and approver are notified when their respective work opens. A returned
consolidation creates a new notice. A draft save leaves the existing notice in place. Assigned HR
sees new review requests, and the requester is notified when preparation starts, HR declines, or
the linked review is cancelled. The employee receives a result notice only after approval releases
the result. Emails link to the appropriate portal and omit decision reasons and review findings.

Completed-stage contributions are locked for editing. Changing them requires an [authorized return to the relevant stage](#returning-to-an-earlier-stage). Detailed stage configuration and return mechanics remain focused design. The employee's access to others' feedback continues to follow the [final approval/closure boundary](#employee-visibility-and-progress).

### Returning to an earlier stage

Returning an ongoing review to an earlier completed stage requires a separately granted, scoped Growth stage-return permission. It can be granted to a mentor, HR participant or another appropriate review coordinator; HR responsibility is not a prerequisite. A mentoring designation or permission to include roadmap findings does not itself grant stage-return authority. The reviewed employee cannot coordinate or return stages of their own review, even when they hold the permission.

To change a completed self-assessment, the employee requests a return from someone holding that permission for the review. The authorized holder returns the same ongoing review to the stage that needs revision. Preserve the filled data, earlier submissions, source references and process history. Stage-return authority retains the existing source and assessment-visibility boundaries.

Return only the affected assessment work. Record the requested skills or requirements, responsible participants and reason; retain filled data and completed contributions that remain valid. A missing assessment can be requested from a suitable existing participant, or a new participant can be added through authorized participant management. Adding or replacing an assessor or changing the review scope also requires stage-return authority when the change reopens a completed assessment stage. Draft or current-stage changes that do not reopen completed stages do not require that additional permission. Returning one skill does not automatically require every assessor or subsequent stage to resubmit.

Changed contributions require reconsideration of the dependent assessments and consolidated conclusions before approval. Use the ordinary contribution process for requested revisions and preserve the unchanged work. A return to self-assessment may affect later judgments that endorsed it, while unrelated contributions remain complete. Detailed dependency checks and the presentation of pending reconsideration remain focused design.

Preserve previous submissions and distinguish original independent contributions from revisions made after peers' feedback became available. A return cannot make previously disclosed content private again or claim that a revised contribution was prepared independently of content already seen. Existing source permissions and employee feedback-release boundaries still apply.

Returns and subsequent contributions retain their attribution. A stage return does not reopen an approved and closed review; reconsidering a closed result follows the [ordinary new-assessment rules](#closure-and-subsequent-assessments).

## Review input assembly

Automatically assemble the review's permitted source material so participants can work with existing records directly. Ingestion must remove the need to transfer earlier work manually into self-assessment and assessor comments. Relevant sources include:

- Previous review results, confirmed levels, assessed requirements, feedback and remaining gaps.
- Externally sourced [starting baseline ratings](02-development.md#starting-from-previous-assessments), retaining their confirmation status and any unknown requirement-level detail.
- Registered practical experience and supporting evidence, including experience recorded since earlier assessments. [Projects](../projects/02-behavior.md#project-context-and-assignments) supplies factual participation, responsibilities and dated work context; Growth owns the [assessment of practical experience](02-development.md#practical-experience).
- Completed Growth work, accepted completion claims, assessed rubric points and their approval outcomes. Retained partial judgments can remain useful even when the associated objective still has work outstanding.

Organize the material against the review's relevant skills, rubric points and requirements. Keep its source, author, assessment date, requirement revision and approval status available. Each assessor works with the assembled material they are permitted to access under the [stage visibility rules](#assessment-stages), adding observations and judgments through the [common contribution process](#assessing-and-reusing-prior-material). Original records retain their ownership and history.

For material included in the review, accepted roadmap judgments automatically satisfy matching unchanged requirements without fresh assessor sign-off. Preserve the original assessment, approval and requirement context when carrying them forward. Assessors can add observations or identify conflicting newer information; direct assessment effort to those conflicts, changed requirements, new information and remaining gaps.

New full skill-level confirmations are finalized through the review's final business approval, including when carried-forward judgments establish the supporting requirements. The [completion/assessment distinction](02-development.md#completion-claims) and [Personnel confirmation rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels) continue to apply: the earlier judgment is reused without repeating its approval, while the current review retains responsibility for its new full-level conclusions.

### Newly completed roadmap work

Including newly completed roadmap work in an ongoing review requires an explicit decision through a scoped Growth permission. This authority belongs with roadmap participants, typically the mentor and mentee; HR responsibility is not a prerequisite. Manager involvement can support project-priority alignment under the [roadmap coordination rules](02-development.md#roadmap-planning-and-agreement). Exact permission grants and any approval requirements among these participants remain focused design.

Once findings are included, apply the normal evidence and assessment-reuse rules. Including material does not itself edit completed-stage contributions or grant otherwise hidden assessment access. If the new work requires revising a completed contribution, someone with the separate [stage-return permission](#returning-to-an-earlier-stage) returns the relevant stage through the ordinary process.

Detailed source selection, permission grants, handling of changed inputs and presentation remain open. Assembly works with recorded sources directly; [AI-assisted drafting](#ai-and-historical-inputs) uses this material under the shared human-authority rules.

## Carrying forward and reaffirming earlier levels

A participant can carry a retained prior result forward or explicitly reaffirm its unchanged level. Both retain the source reference and exact rubric revision. **Carry forward** preserves its original date and provisional/approved status; it is not a fresh assessment, supplies no new requirement coverage and cannot select confirmation or withdrawal. **Reaffirm level** is the current human's assessment at the same previous level, with their current observations and assessed requirements. A changed rubric requires assessment against the changed expectations rather than implicit equivalence. Bulk actions apply only to selected skills.

Omitted or carried-forward skills keep existing official standing. An explicit approved reaffirmation can establish a new assessment date only when ordinary full-skill evidence and coverage checks pass. Provisional starting ratings are not promoted merely by copying them.

## Assessing and reusing prior material

Use one assessment contribution process for all assessors, including the employee when self-assessment is configured. Within the review's selected scope, each assessor assesses the points they have information to judge. Points they cannot judge can remain unassessed, with an optional comment, under the shared contribution rules.

Assessors work from the [assembled review inputs](#review-input-assembly), reference existing assessments, evidence and roadmap findings, and add their own judgments or comments. Prior material should be usable directly rather than requiring the same narrative to be written again. References to previous assessment lines follow the [stage visibility rules](#assessment-stages). Prior review outcomes and ongoing development work remain attributable inputs under the [assessment reuse rules](02-development.md#assessment-reuse).

Allow comments and observations even when a skill level remains unchanged. Progress may be meaningful without yet meeting the next level's requirements; retain what improved and any remaining gaps alongside the applicable assessment. A level change is not required to record useful feedback.

Retain the required target level separately from each assessor's assessed level and narrative. Each skill result must retain the requirement revision, prior-result references, new evidence/experience, limitations and remaining development needs without collapsing them into one grade. Narratives can describe recurring behavior across work examples; one isolated event need not establish a soft skill. A narrative need not repeat identical prose for every point, but silence about a required point cannot be treated as confirmed coverage.

Historical source wording and skill/level labels remain available even when a newer framework has renamed, merged or split skills. Do not assign an old result to the current rubric solely by a similar name or infer point findings from a full-level rating. Unknown original criteria and ambiguous mappings remain explicit source limitations. The provisional baseline supports planning; it does not fabricate a native historical review or bypass independent confirmation.

The reuse rules preserve requirement context and distinguish unchanged from changed requirements. [Roadmap completion and assessed rubric findings](02-development.md#completion-claims) retain their original scope. AI assistance can help organize sources and draft contributions under the [human-adoption rules](../platform/02-ai-assistance.md#feature-context-and-decisions); the common contribution process also works manually. Detailed source selection and presentation remain focused design.

### Assessed levels and not demonstrated

Distinguish a rating at a defined level, **Not demonstrated**, and **Not assessed**. Not demonstrated
means the assessor judged that no defined level was demonstrated under the retained skill rubric;
it counts as assessed. Not assessed supplies no judgment, even if there is an explanatory comment.
A rating below the profile target remains a rating at that attained level. Do not collapse these
meanings into an empty level selector or interpret a missing answer as failed proficiency.

This applies to one-level abilities as well: an assessor can judge the ability demonstrated,
not demonstrated, or not assessed. There is no need to invent an extra proficiency level in the
organization's rubric. A point-level gap or missing evidence alone is not a full-skill judgment.

An assessor's Not demonstrated contribution does not itself remove a recognized level. The final
consolidated result must explicitly select a supported full-skill Not demonstrated outcome and
the corresponding level withdrawal. Business approval then clears that skill's current recognized
level while preserving the earlier confirmation, the new judgment, its evidence and attribution.
Selected-point findings, omitted skills, unassessed results and deferrals cannot withdraw a level.
Drafts, returns and review cancellation apply neither confirmations nor withdrawals.

## Contributions, consolidation and approval

Assigned participants prepare their own skill assessments and general feedback in the [configured assessment stages](#assessment-stages), under the [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions), including leaving a skill unassessed with an optional comment. Assessors may overlap freely without exclusive skill assignments. Responsibility can vary by skill: a mentor may assess technical skills, while a team lead or project manager assesses other capabilities. Declared [assessment capabilities](02-development.md#classification-and-assessment-capabilities) help anticipate coverage; they neither guarantee a judgment nor restrict what an authorized participant can assess.

An assessor may explicitly agree with an available submitted assessment within their contribution's stated scope instead of rewriting its description; agreement with the employee's self-assessment is one example. This is an attributable assessor judgment. Preserve the source content/version and scope that the agreement refers to, so later edits do not silently change what the assessor endorsed. Consolidation can adopt the endorsed description while retaining the source contribution and the assessor's agreement.

Review configuration designates who performs consolidation. HR coordinates preparation and initiation; the assigned consolidator prepares the combined review result. Consolidation responsibility is configurable rather than implied by an HR role.

After contribution collection across the configured assessment stages is complete, the designated consolidator brings the contributions together and prepares the review result. A sole assessor's contribution can be carried forward; compatible contributions can be combined. Conflicts require resolution with the relevant assessors, and individual contributions can be returned for improvement. Matching ratings do not necessarily establish agreement between the accompanying descriptions. Consolidation preserves the original assessor contributions rather than replacing them with the combined text.

### Coverage and unresolved requirements

Consolidation checks combined coverage across assessor judgments and applicable accepted findings reused from earlier work. Self-assessment supplies input without independently confirming it. If nobody assessed an in-scope requirement and no applicable accepted finding covers it, the default is a focused return for assessment.

When assessment cannot reasonably be obtained, the consolidator may explicitly record the requirement as unassessed/deferred with a reason. Deferral does not imply that the requirement passed and cannot support a new full-level confirmation that depends on it. Removing a requirement from scope remains a separately authorized scope change. A low proficiency finding is completed assessment, not missing coverage.

A PPR can close with below-target skill findings and remaining development gaps. Returns request clarification, evidence or corrected assessment; they do not require the employee to acquire the missing skill before the review can finish. Remaining gaps inform the ongoing roadmap.

### Final result

A business approver approves the consolidated result and closes the review in one [final action](#closure-and-subsequent-assessments). The official outcome contains consolidated descriptions for each assessed skill and aggregated general feedback. Original contributions remain attributable and available to authorized participants. The result may inform a position change and the next roadmap. Compensation and finance are outside the initial scope.

Retain each participant's overall conclusion separately from their per-skill results and the final consolidation. It can include improvement priorities, changes since the previous assessment and a recommended position/project movement. Preserve the reviewed current position and target context as of the review. A positive overall or promotion recommendation can coexist with a below-target skill; it neither erases that gap nor changes Personnel's position automatically. Comparison summaries must distinguish below target from unassessed and keep the comparison's profile/rubric context.

If a result uses classification groups for summaries, retain the classification context used by that review. Later tag renaming, regrouping or deletion must not rewrite a closed result's grouping or counts. Derive comparison totals from the retained findings and scope rather than storing an unexplained summary number as the only record.

By default, the reviewed person cannot formally confirm their own skill levels. Mentor, consolidator and final business approver responsibilities may otherwise be combined, with each applicable assignment and permission retained.

An approved and closed review that explicitly confirms a skill level establishes the [confirmed level used in Personnel](../personnel/02-people-and-relationships.md#confirmed-skill-levels), without a second HR approval. This is distinct from maintaining rubric definitions. Current-profile selection and reassessment rules live with Personnel.

### Review revisions

The final business approver can return the consolidated result to its designated consolidator with comments for revision. The review remains open. The consolidator can revise the combined result and request revisions from selected assessors or all assessors when the affected scope requires it. Where completed assessment work needs changes, the consolidator performs a [stage return](#returning-to-an-earlier-stage) if they hold the scoped permission, or requests it from an authorized holder. Reconsider the affected contributions and dependent conclusions before consolidation and approval; retain valid unaffected work.

Retain existing contributions, return comments and subsequent revisions with their attribution. Distinguish original independently prepared submissions from later revisions. Existing filled data stays available through a stage return, including contributions that need no content changes. Requests and revisions follow the [source and employee visibility rules](#employee-visibility-and-progress). Final business approval closes the review under the [closure rules](#closure-and-subsequent-assessments).

## Employee visibility and progress

The employee can follow the review through its stages and check its current state and pending work while it is underway. Their own self-assessment remains available throughout. Process and progress views respect the separate release boundaries for assessment content.

When final business approval closes the review, the employee can read the finalized consolidated result, original assessor contributions and all submitted review comments, with their attribution and process history. Other assessors' feedback and consolidation content are released to the employee at that point. Assessor access to completed stages follows the [stage visibility rules](#assessment-stages); it does not bring forward release to the employee being reviewed.

## Review cancellation

A person with review-cancellation permission who is also assigned HR responsibility for the employee can cancel an unfinished review with a recorded reason. Preserve its contributions and process history. Cancellation ends the process without an approved assessment result and without applying proposed skill levels to Personnel. The reviewed employee cannot act as HR on their own review, even when assigned as their own responsible HR: another assigned HR person creates, prepares, initiates, reassigns and cancels it, matching the [onboarding](../personnel/02-onboarding-and-offboarding.md#onboarding) and probation independence rule. The employee keeps their ordinary self-service rights. Every account that is or has ever been linked to the employee's Personnel record counts as the employee for this rule and for the consolidator, approver, coordinator and assessor independence rules, so unlinking or relinking an account never restores authority over their own review.

Stop the cancelled review's pending actions and reminders under the [shared personal-work rules](../platform/02-personal-work.md#notifications-and-reminders). Existing [employee feedback-release rules](#employee-visibility-and-progress) continue to apply: cancellation is not final business approval and does not release otherwise hidden assessor feedback. A subsequent review follows the ordinary initiation and assessment process.

## Closure and subsequent assessments

Before business approval, authorized participants edit contributions only while the relevant stage is open for work, including after an [authorized stage return](#returning-to-an-earlier-stage). The consolidator revises the combined result under the [review-revision rules](#review-revisions). Final review closure fixes the approved assessment result. Closing contribution collection governs feedback release under the [stage rules](#assessment-stages); consolidation follows the completed assessment stages.

Once a review is approved and closed, its result and submitted assessment contributions remain intact. Reconsider an earlier judgment through a normal new assessment, which can have a focused scope and reference the earlier review and the reason for reassessment. It follows the same contributions, consolidation and approval/closure process as other reviews. Prior evidence and assessments remain attributable historical inputs under the [reuse rules](02-development.md#assessment-reuse).

Final business approval and review closure occur in the same business action. That action finalizes the result, releases feedback under the [employee visibility rules](#employee-visibility-and-progress) and applies explicitly confirmed skill levels under the [Personnel rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels). There is no separate administrative close step or second HR approval for those levels.

A new assessment uses the same [scope and participant administration](#review-scope-and-occasions) as other performance reviews and establishes its own result. Personnel applies its explicit full-level confirmations under the [confirmed-level rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels). The new assessment does not change an earlier review's content or assessment date.

## AI and historical inputs

AI-assisted assessment contribution drafting is required for the [first deployed release](../release-scope.md#required-ai-workflows), covering employee self-assessment when configured and assessor feedback. Use permitted records, evidence and the participant's current notes to prepare editable per-skill assessment text and their separate overall conclusion. Each participant reviews and adopts their own draft through the ordinary contribution process, under the [stage visibility rules](#assessment-stages). Applied text follows the contribution's readership; private assistant conversations remain private.

AI-assisted consolidation drafting is also required. Prepare the combined review from submitted feedback, highlighting disagreements and referring to contributing sources. The designated consolidator reviews and resolves the result through the ordinary process. Changed inputs must be reflected before approval. Original evidence, model suggestions and human judgments remain distinguishable; model output requires explicit adoption.

AI-assisted review preparation is also required for the first release, including preparation of probation reviews. From organization defaults and permitted records, draft the review setup with suggested scope, participants and timing. Flag missing information and items HR must verify, including participant availability and exceptional timing. Authorized assigned HR reviews and adjusts the setup, confirms the people and timing, and retains the explicit [initiation decision](#requests-preparation-and-initiation). Exact preparation checks remain focused design.

Prior [accepted development assessments](02-development.md#assessment-reuse) can supply attributable inputs to the current review; the current review retains its own consolidation and business approval.

[Definition history](../platform/02-data-and-content.md#historical-definitions-and-removal) pins an underway review's assigned revisions and requires explicit adoption/restart for revision changes. A closed review retains its assigned definitions; further assessment follows the [new-assessment rule](#closure-and-subsequent-assessments). The detailed restart rules for underway work belong to this workflow. Hiring warnings and recommendations do not define performance review business approval; [Hiring/Growth separation](../hiring/adr/0001-separate-hiring-and-growth-assessment.md) preserves their different meanings.

## Probation and subsequent decisions

A probation review can inform confirmation or ending the company relationship. Personnel records the explicit company-relationship decision; the performance review does not apply that change automatically. See [probation behavior and reusable setup](../personnel/02-probation.md).

## Business completion walkthrough

This business acceptance example continues the [shared Alex/Morgan scenario](02-first-use-scope.md#business-acceptance-examples) after the rollback objective is accepted. Casey prepares a review covering the sample rollback skill, with Alex's self-assessment first, Morgan and Riley in the next parallel stage, Jordan consolidating, and Casey holding the separate final business-approval permission. No earlier review is still open. Other configurations retain their own selected participants and scope; the linked rules remain authoritative.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| REV-01: prepare and initiate | Alex has requested a review or a preparation reminder is due. Casey reviews/applies an AI-prepared setup, checks availability, adjusts timing and explicitly starts the review. | The request, reminder and saved draft alone start no review. Assigned, authorized HR retains initiation after checking the people, scope and timing. | [Initiation](#requests-preparation-and-initiation), [AI preparation](#ai-and-historical-inputs) |
| REV-02: assemble and reuse inputs | The review includes the rollback skill with matching unchanged requirements and the accepted T/P judgments. | Alex's earlier Level 1 and the T/P judgments are available with sources, rubric revision, assessor and dates. T/P satisfy the requirements without renewed sign-off or copying their narratives into contributions. | [Input assembly](#review-input-assembly) |
| REV-03: complete self-assessment | Alex reviews/applies a contribution draft from permitted inputs, adds a confidence observation and explicitly submits. | The self-assessment stage closes and activates Morgan/Riley's stage. The observation remains available but does not itself change a confirmed level. | [Stages](#assessment-stages), [Contributions](#assessing-and-reusing-prior-material), [AI drafting](#ai-and-historical-inputs) |
| REV-04: assess independently | Morgan submits first. Riley's required contribution is still missing when its deadline passes, then Riley submits with P unassessed. | Before Riley submits, the stage stays open and Morgan cannot read Riley's current-stage feedback directly or through AI. Completed self-assessment is available subject to permission. Riley's unassessed P is neither a negative rating nor removal of the carried-forward P judgment. | [Stages](#assessment-stages), [Contributions](#assessing-and-reusing-prior-material) |
| REV-05: progress and consolidate | Both required assessor contributions are submitted. Jordan reviews and explicitly applies an AI consolidation proposal. | Consolidation work activates after the required submissions. The combined result cites its sources and preserves Alex's observation, individual assessor feedback and original T/P judgments. Jordan retains responsibility for resolving the result. | [Progression](#assessment-stages), [Consolidation](#contributions-consolidation-and-approval), [AI drafting](#ai-and-historical-inputs) |
| REV-06: revise consolidation | Casey returns the combined narrative for a missing evidence reference; no completed-stage contribution needs changing. Jordan revises it and presents it for approval again. | The review stays open and the revision remains attributable. This uses consolidation revision without changing completed assessor contributions. | [Review revisions](#review-revisions) |
| REV-07: approve and close | Casey approves a consolidated result explicitly confirming full Level 2. Another skill, Incident analysis, already has confirmed Level 2 and was omitted. | One action closes the review, releases its result/submitted feedback to Alex and applies rollback Level 2 in Personnel without another HR approval. Preserve the earlier Level 1 and history. Incident analysis remains at Level 2. | [Closure](#closure-and-subsequent-assessments), [Visibility](#employee-visibility-and-progress), [Personnel levels](../personnel/02-people-and-relationships.md#confirmed-skill-levels) |
| REV-08: reconsider a closed result | Later evidence calls the closed result into question. Casey prepares a normal new full or partial review. | Preserve the earlier result, contributions and assessment date. Further assessment follows the ordinary new-review process; Hiring's correction-review process does not apply. | [Subsequent assessments](#closure-and-subsequent-assessments), [Hiring/Growth separation](../hiring/adr/0001-separate-hiring-and-growth-assessment.md) |
| REV-09: return to self-assessment | Before closure, Alex needs to change a completed self-assessment. Someone holding the separate scoped return permission reopens the affected work. | Retain filled data/history and valid unaffected contributions. Alex revises the requested work; dependent assessor judgments and consolidated conclusions require reconsideration before approval. Preserve attribution and distinguish revised contributions from original independent submissions. | [Stage return](#returning-to-an-earlier-stage) |
| REV-10: include later completed work | New roadmap findings become available after the review starts. A participant with inclusion permission explicitly includes them. | Preserve source/requirement context. Inclusion alone changes no completed contribution; editing one still requires a separately authorized stage return. | [Later-work inclusion](#newly-completed-roadmap-work) |
| REV-11: approve selected-point findings | In a separate partial review, the approved result records selected rubric-point findings but explicitly confirms no new full level for that skill. | Preserve the findings without inferring a new full skill level. Omitted or unassessed skills retain their existing confirmed levels. | [Partial scope](#review-scope-and-occasions), [Personnel confirmations](../personnel/02-people-and-relationships.md#confirmed-skill-levels) |
| REV-12: cancel an unfinished review | In an alternative branch before approval, assigned HR holding cancellation permission cancels with a reason. | Preserve contributions and history, apply no proposed Personnel levels, release no otherwise hidden feedback and end obsolete actions/reminders. Cancellation does not reset regular-review recurrence. | [Cancellation](#review-cancellation), [recurrence](#regular-review-recurrence) |
| REV-13: schedule the next regular cycle | A review is approved and closed on 15 March 2026. Its configured interval is annual with a one-month preparation lead. | The next target is 15 March 2027 and the preparation indication is 15 February 2027. Neither date automatically starts a review; assigned, authorized HR retains initiation. | [Recurrence anchor](#regular-review-recurrence), [initiation](#requests-preparation-and-initiation) |
| REV-14: reset after an early partial review | Following REV-13, an authorized early partial review is approved and closed on 15 June 2026 under the same recurrence configuration. | The new target is 15 June 2027 and preparation indication 15 May 2027, using that partial review's closure date. Cancelling a later unfinished review does not replace this approved-completion anchor. | [Shared full/partial recurrence](#regular-review-recurrence), [cancellation](#review-cancellation) |
| REV-15: resolve missing coverage | An additional in-scope requirement has no assessor judgment or applicable accepted finding when Jordan starts consolidation. | Jordan requests a focused assessment through an authorized return, retaining valid unrelated feedback. If assessment cannot reasonably be obtained, Jordan records an explicit unassessed deferral and reason; no dependent full-level confirmation is inferred. | [Coverage](#coverage-and-unresolved-requirements), [stage return](#returning-to-an-earlier-stage) |
| REV-16: close with development gaps | Assessors judge another skill below its profile target, with sufficient information to reach that conclusion. | The review can close with that finding and roadmap gaps. Acquiring the target skill is not a prerequisite to closing the PPR. | [Coverage](#coverage-and-unresolved-requirements) |

[Business audit](../platform/02-shared-conventions.md#business-audit), [source/stage permissions](#assessment-stages) and [author-private AI conversations](../platform/02-ai-assistance.md#conversation-visibility) apply throughout. Detailed behavior questions below remain open.

## Open questions

[Native PPR](03-performance-reviews-implementation.md) implements configurable stages, live
role/participant admission, focused returns, explicit scope adoption, reassignment, immutable
submitted definitions and source freshness. Independent responsibilities accept active organization
accounts; employee self-service additionally requires a trusted Personnel link. These mechanisms
are current behavior rather than unresolved design.

Employee request handling, broader preparation/availability coordination, sequential-review exceptions,
broader notification delivery and source-ingestion expansion remain open. [Assessment stages](#assessment-stages)
own the configured sequence, [input assembly](#review-input-assembly) owns source inclusion/change
handling and [recurrence](#regular-review-recurrence) owns scheduling policy. Probation preparation
uses this ordinary review workflow; Personnel's case/preset/outcome integration remains separate.
[Release scope](../release-scope.md) retains the agreed baseline and its unexecuted acceptance cases.
