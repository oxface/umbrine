# Onboarding and offboarding

Personnel coordinates these business processes; the participating features retain ownership of their records and permissions.

## Onboarding

Onboarding is a coordinated business process whose work can progress independently. Authorized HR/Personnel staff can create and work on a person's record before customer-managed identity provisioning, federation setup or organization invitation/admission is complete. IT/access work can proceed alongside Personnel preparation, and an existing record can be linked to the application user later. An unfinished step must not block unrelated onboarding work. Only an action that actually requires an account, membership or person/account link checks that prerequisite, following the [responsibility-readiness rules](../platform/02-personal-work.md#responsibility-readiness).

Use reusable organization-configured onboarding presets that HR can adapt for each person. A preset supplies a starting set of onboarding activities and responsibilities. Assign one named person to each activity under the [shared personal-work rules](../platform/02-personal-work.md#product-defined-actions), while unrelated activities progress independently.

Use the person's planned joining date as the anchor for preset activity deadlines, with HR able to adjust individual deadlines. For a Monday start, access preparation might be due on the previous working day and introductions on Monday. Working-day offsets use the [organization's working calendar](../platform/02-shared-conventions.md#dates-business-time-and-calendars). These dates schedule independent work; they do not introduce dependencies between activities. Later joining-date changes follow the [explicit review/application rules](#joining-date-changes).

Example activities are preparing Personnel details/documents, IT preparing accounts and access, a manager arranging introductions and mentoring, and HR preparing probation where applicable. These illustrate an onboarding preset rather than a mandatory checklist for every person. Configuration stays within the Personnel onboarding process. [Probation](02-probation.md) retains its own case and decision, and Growth retains any supporting mentoring or review work.

Authorized HR can prepare and save the person's onboarding as a draft, then explicitly start it when ready to send activities to their assignees. Starting can happen during new-hire record creation or later. Merely saving the Personnel record or draft onboarding does not dispatch onboarding work. This follows the [shared draft and transition rules](../platform/02-shared-conventions.md#drafts-and-validation).

The person's [assigned HR people](02-people-and-relationships.md#hr-responsibility) coordinate onboarding when they have permission to manage it. The subject cannot coordinate their own onboarding, even if assigned to their own record with that permission. This does not prevent them from completing activities assigned to them. Several assigned HR people can organize and follow up the same onboarding; a single primary coordinator is not required. Each activity retains its named assignee and the authority required for that work. HR coordination does not itself grant IT/access authority or permission to perform another module's business actions.

Complete an onboarding activity automatically when its defined result is recorded in Umbrine. For example, assigning a mentor completes when the required mentor assignment is recorded. The owning module remains authoritative for that result. Work performed outside Umbrine, such as preparing an external account, requires the activity assignee's explicit confirmation. Tracking completion does not itself perform the underlying work or grant its required permissions. Activities automatically completed from recorded results use the [pre-closure validity rules](#result-changes-before-closure) below.

When all activities in the person's tailored checklist are complete, onboarding is ready for final confirmation. An assigned HR person with permission to manage onboarding explicitly closes it; the final activity does not close it automatically. This confirms completion of the overall onboarding. Probation and ongoing mentoring continue under their own lifecycles; closure does not require their eventual outcomes beyond the preparation work defined in the onboarding checklist.

An assigned HR person with permission to manage onboarding can cancel unfinished onboarding with a recorded reason. Stop its remaining onboarding activities and reminders under the [shared relevance rules](../platform/02-personal-work.md#notifications-and-reminders), preserving completed work and history. For example, if a hire withdraws after an external account was prepared, cancel the remaining introductions while retaining the account-preparation record. Required cleanup remains a separately authorized action under the owning feature's rules; cancelling onboarding does not itself reverse completed work. Detailed cleanup coordination remains open.

Automation of account/person linking is desired where the intended association can be established reliably and with appropriate authority. Explicit linking does not require every association to be completed manually. When automatic linking cannot establish the intended association, leave it pending for an authorized HR/onboarding coordinator to confirm without routine technical-administrator involvement. Unrelated onboarding work continues. Matching email text alone remains insufficient. The trusted matching mechanism, handling of conflicting existing associations, detailed confirmation permissions, onboarding actions and coordination experience require further design; recognizing this process does not select a general workflow engine or directory-provisioning integration.

### Confirmed-hire onboarding

The Hiring handoff offers **Prepare onboarding** after confirmed employment has been recorded. The Personnel profile exposes one onboarding case per confirmed employment period. Use the employment-period selector in **Onboarding** to inspect earlier checklists and their history or finish an earlier active case after a later hire. The hire can remain unlinked to an application account. The organization grants preset maintenance separately from onboarding management. Coordinating a case requires both onboarding management permission and assignment as the hire's responsible HR.

The organization preset supplies activity names, completion types and working-day offsets. Checklist history retains the saved activities before and after each draft revision, including removed work, assignees, completion types and deadlines. Assigned HR drafts the checklist, confirms the named assignees and due dates, then explicitly starts it. Active work appears in Employee Inbox. Named assignees confirm external work there. Manager activities follow the Personnel direct-manager assignment effective on the recorded joining date. Removing the qualifying result before closure reopens that activity and preserves history. Assigned HR closes the completed checklist or cancels unfinished onboarding with a reason. Cancelling retires outstanding Inbox work and preserves completed work.

### Joining-date changes

When the planned joining date changes after onboarding has started, propose recalculated deadlines for unfinished activities that still use their preset offsets. Apply the organization's working calendar to working-day offsets. Preserve HR-adjusted deadlines, completed activities and their history. This rule was confirmed on 22 October 2026.

In the active checklist, assigned HR selects **Change joining date**, saves the new date, and reviews **Proposed deadline changes**. **Apply proposed deadlines** applies the reviewed dates. Existing deadlines remain effective until that application. HR can still deliberately edit an individual unfinished deadline through the ordinary adjustment flow; a date-change proposal does not silently overwrite a manual exception.

A typed joining date, last day of employment or deadline override applies to the checklist HR reviewed when starting the edit. If the checklist changes before HR saves, the typed date is kept but not saved. HR sees the date when the edit started, the current date and the proposed one, and must explicitly continue before saving over the current checklist. A newer date is never replaced without that confirmation. **Apply proposed deadlines** applies the proposal set shown when HR selects it.

This recalculation concerns onboarding activity deadlines. Probation, scheduled access changes and other business records retain their owning workflows and authority. A joining-date change leaves probation dates alone, but while an active probation case still starts on the earlier date, the checklist shows [a warning](02-probation.md#employment-start-changes) to HR who can work probation cases. Preserve the joining-date change, proposed/applied deadline changes and their attribution under the [business-audit rules](../platform/02-shared-conventions.md#business-audit).

### Result changes before closure

Before HR closes an active onboarding, an automatically completed activity needs attention again if its required result is no longer satisfied. Preserve the earlier completion and its source/history. Final onboarding closure must wait until the requirement is satisfied again; unrelated permitted work can continue. This rule was confirmed on 22 October 2026.

Evaluate whether the required result still holds, rather than invalidating completion merely because a source record changed. Removing the required mentor assignment without replacement needs attention; replacing it with another valid assignment still satisfies the activity. When the owning module records a valid result again, the ordinary automatic completion rule applies, retaining the earlier history.

The owning module retains authority over correcting the result. This policy does not roll back its other work or decide corrections to an already closed onboarding, cancelled cases, external completion confirmations or completed offboarding activities; those remain focused design.

## Offboarding

Personnel coordinates offboarding when a person's relationship with the company ends. Record the company-relationship end and track required handovers and relevant access changes. Each action follows the owning feature's business permissions: Personnel coordinates the process, while organization access and project/Growth responsibilities retain their existing authority and ownership.

Use reusable organization-configured offboarding presets, tailored for the person by assigned HR staff with permission to manage offboarding. The departing person cannot coordinate their own case or record their own employment end, even if assigned to their own record with that permission. They can still complete activities assigned to them. Coordinators prepare the case as a draft, explicitly start it and explicitly close it when its individually assigned activities are complete. Multiple assigned HR people can coordinate it without a mandatory primary coordinator. Activities progress independently and use the same [recorded-result or assignee-confirmation completion rules as onboarding](#onboarding).

In either active checklist, assigned HR with the corresponding manage permission can reassign an unfinished activity to another active organization member. The deadline and completion rule stay the same. Reassignment moves outstanding work to the new assignee and records the change in case history; it does not confirm work on the previous assignee’s behalf.

A reassignment applies to the checklist HR reviewed when choosing the activity. If the checklist changes before HR saves, for example because another coordinator reassigned the same activity, the selection is kept but not saved. HR sees the assignee when the activity was chosen, the current assignee and the proposed one, and must explicitly continue before saving over the current checklist. A newer assignment is never replaced without that confirmation.

Example activities cover handover, ending project assignments, removing access and confirming returned equipment. These illustrate a tailored checklist rather than mandatory activities for every departure. Equipment return can be confirmed as external work; this does not select an asset-management application.

The company-relationship period covered by offboarding ends on its recorded effective date independently of offboarding completion. For example, a person can leave on the 31st and return equipment on the 5th of the next month: the relationship ends on the 31st while the offboarding case remains open for cleanup. Unfinished activities do not extend that relationship period; closing the checklist is a separate HR confirmation.

Before starting and while offboarding is active, assigned HR can see **Responsibilities to hand over**. It lists current mentees from Growth and projects where the departing person is the primary or substitute time-report reviewer. These are current assignments and remain visible after membership suspension until the assignment is changed. Authorized coordinators reassign mentors in Growth and reviewers in Projects. Refresh the list to see the latest assignments. Discovery supplies names and reviewer roles only. Roadmaps, assessments and project reports retain their source permissions. Checklist closure continues to follow the assigned activity rules.

Apply the [access-lifecycle rules](../platform/02-organizations-and-access.md#organizations-and-admission) and [responsibility-readiness rules](../platform/02-personal-work.md#responsibility-readiness). Access suspension can proceed before pending responsibilities are reassigned; authorized coordinators resolve the outstanding work. Preserve the Personnel record and business history under the [person/account separation decision](adr/0001-people-independent-of-accounts.md).

The offboarding case shows the current membership status and any cutoff for the linked account. Assigned HR can see this status after cancellation and is prompted to contact an administrator when the cutoff is still scheduled. [Scheduled organization-membership suspension](../platform/02-organizations-and-access.md#membership-suspension) is governed by the authorized organization administrator's access decision. Its cutoff is separate from the company-relationship end and checklist completion.

Assigned HR with permission to manage offboarding can cancel an unfinished case with a recorded reason. Stop its remaining departure activities and reminders, preserving completed work and history. Scheduled or completed access changes require separate administrator review under the [owning access rules](../platform/02-organizations-and-access.md#membership-suspension). Outstanding access follow-up remains visible despite case cancellation. Other related business records retain their owning feature's rules.

### Recording the employment end

When adopting Umbrine for existing staff, a person with **Manage people** can select **Record existing employment** on an applied profile or use the [verified employment CSV template](../platform/02-data-and-content.md#verified-employment-template) for a batch of already-imported profiles. Record the first day of the current period and its verification source from the employment agreement, previous HR system or other Personnel record. The date must be on or before today in the organization's time zone and later than any earlier period's inclusive end. An open period blocks a second one. The operation retains the actor, date and verification source in Personnel history. Confirmed-hire intake retains its own handoff and onboarding eligibility. Access and offboarding retain their separate permissions.

The employment preview marks a recorded period **Unchanged** when the person, first day and verification source match. This includes individually recorded employment and employment with a recorded end date. The preview shows the retained end date. A conflicting period or any invalid row blocks the whole file. Apply requires a fresh preview after the file or reviewed records change. If the Apply response is lost, preview the same file and reconcile the results before applying again.

The Personnel profile's **Employment** tab lists the recorded periods, starting with the latest. An assigned HR member with **Manage assigned offboarding** records the inclusive last day of employment and selects the departure reason after receiving the resignation or confirming the applicable employer decision. HR can add a private note. Personnel history shows the date and attribution to authorized Personnel viewers. Only assigned HR with **Manage assigned offboarding** can see the reason or note in the employment record and its history. A later confirmed hire can record a new period on the same Personnel record after this date. Organization access continues to follow its own authorization and lifecycle.

### Correcting verified employment

On **Personnel → People → Employment**, an active, assigned HR member with **Manage people** can
propose a new first day or verification source for a verified existing employment period. Include
a reference to the authoritative Personnel record, such as an agreement or HR-system record
identifier, and explain the discrepancy. A different active member with **Approve employment
corrections** and people access reviews the evidence and explicitly confirms the change. The person
whose employment is being corrected cannot act on their own record. Every account that is or has
ever been linked to the record counts as that person, so unlinking or relinking an account never
makes them an independent proposer or reviewer. A reviewer who was never linked to the record can
still review an eligible correction while the record has no linked account.

Personnel retains who recorded the original date and source, who proposed the correction, and who
applied it. Personnel viewers can see the dates, sources and attribution in History. Evidence and
reason are restricted to assigned HR with **Manage people** and members with the approval
permission and people access. A proposal leaves the recorded period as it was until confirmation.
The proposer or an authorized approver can withdraw a pending proposal and retain its history.

| Situation | Correction behavior |
| --- | --- |
| Open period with no related lifecycle record | The corrected start must be on or before the organization's current date and later than any preceding period's inclusive end. |
| Recorded departure, checklist or probation history | The verification source can be corrected. A start-date correction requires a separate resolution with the case owner. |
| Checklist, probation or supporting review in progress, cancelled, or with a published outcome | The existing dates, decisions and deadlines are preserved. A pending start-date correction cannot be confirmed while that record exists. |
| Confirmed-hire period | Hiring retains its confirmation and handoff provenance. Review the discrepancy with the Hiring and Onboarding owners. |
| Employment facts changed while awaiting confirmation | Confirmation returns a conflict. Withdraw the stale proposal, refresh Employment and propose again if the new facts allow it. |

For a blocked timing correction, keep the disputed import row out of Apply and have assigned HR and
the case owner review the authoritative record before making the affected decision. If the case owner
cannot reconcile it using the owning workflow, keep the existing dates and decisions in place and
resolve the discrepancy through the organization's personnel records process. Cancelling a checklist
or probation case preserves its history and does not make a date correction eligible.

Exact retries of a submitted proposal or its confirmation retain a single audit entry for each
accepted action. Replaying the initially accepted employment CSV after a correction is **Unchanged**
and displays the current period. If a genuinely new period happens to match the original import
facts of a corrected period, verify its dates and use **Record existing employment** on the profile.

### Manual departure checklist

From **Employment**, assigned HR opens offboarding for a recorded end date and drafts a checklist from an organization preset. Preset maintainers can tag an offboarding preset with a departure reason. Matching presets appear first as suggestions, and HR can choose any available preset. The draft supports named assignees and date overrides. Explicit start publishes the outstanding activities to each assignee's Employee Inbox. Assignees confirm their work there. HR can close the checklist when every activity is complete or cancel unfinished work with a recorded reason. Each employment period retains its own case and audit history across later hires. Personnel tracks the manual confirmations while the owning feature handles the underlying access or responsibility change.

### Offboarding activity deadlines

Offboarding presets anchor activity deadlines to the recorded end date of the person's company relationship. Define offsets before, on or after that date, with assigned, authorized HR able to override individual deadlines. Working-day offsets use the [organization's working calendar](../platform/02-shared-conventions.md#dates-business-time-and-calendars). This rule was confirmed on 22 October 2026.

For example, handover can be due before departure, assignment-ending work on the end date and equipment receipt afterward. These deadlines schedule independent activities; they do not extend the company relationship or set the access-suspension cutoff. The authorized organization administrator retains that separate access decision.

### Relationship-end date changes

When the recorded relationship end changes during active offboarding, propose recalculated deadlines for unfinished activities that still use their preset offsets. Use the organization's working calendar for working-day offsets. Preserve HR-adjusted deadlines, completed work and history. Assigned HR with permission to manage offboarding reviews and explicitly applies the proposal; existing deadlines remain effective until then. This rule was confirmed on 22 October 2026.

In active offboarding, **Change last day of employment** creates the proposal. The access panel flags an existing scheduled cutoff for separate review by an authorized organization administrator while the flagged cutoff remains scheduled. The existing cutoff remains effective until a separately authorized access change is applied. HR can continue permitted offboarding work without waiting for that review. Changing the relationship end or applying activity deadlines does not itself reschedule suspension or restore access. A date edit open while the checklist changes follows the same [explicit re-confirmation](#joining-date-changes) as onboarding.

Retain the relationship-end change, deadline proposal/application and access follow-up under the [business-audit rules](../platform/02-shared-conventions.md#business-audit). This rule covers scheduling during active offboarding; corrections to historical relationship periods or closed cases remain focused design.

Detailed cancellation cleanup, changes to completed activity results, configuration and automation also require focused design. Finance, payroll and accounting retain their existing deferred scope.

## Assigned activity notifications

Starting onboarding or offboarding gives each assignee an in-app notice and an email for their
pending activities. Each notice opens the exact activity in **Employee → Inbox**. Open notices
also appear in the unified **Employee → Notifications** list. Marking a notice read leaves the
activity pending. Assignment emails link to Umbrine, where the assignee can read the activity
title, person and due date.

Finishing an activity, cancelling the checklist or losing access clears its pending notice.
Reopening an automatic onboarding activity creates a fresh assignment notice. Applying a revised
deadline updates the existing notice.

## Returning to the organization

When the same person rejoins the same organization, reuse their existing Personnel record. Authorized Personnel staff record a new dated company relationship, preserving the earlier relationship's end and business history. For example, someone who left in March and returned in October retains the March departure; October starts a new period rather than extending the old one across the gap.

Assigned HR prepares new onboarding where needed under the ordinary [onboarding rules](#onboarding). Preserve earlier onboarding/offboarding history. Organization-access restoration remains a separate authorized decision under the [readmission rules](../platform/02-organizations-and-access.md#membership-readmission). Once the member is readmitted, assigned HR can start a new case with activities assigned to the retained account. The employee can open and complete those activities through Employee. Related assignments and responsibilities retain their owning features' lifecycle rules.

## AI-assisted checklist preparation

AI-assisted preparation of onboarding and offboarding checklists is required for the [first deployed release](../release-scope.md#required-ai-workflows). Tailor an organization preset into a person's editable draft checklist using permitted context. Authorized assigned HR reviews and adjusts the draft, then explicitly starts the process under the [onboarding](#onboarding) or [offboarding](#offboarding) rules. The [shared AI rules](../platform/02-ai-assistance.md) govern context, source permissions and human adoption.

After creating a checklist from a preset, assigned HR can open **Draft with AI** in **Edit checklist**. The assistant uses the saved activity titles and HR's drafting instructions. It suggests additional titles and keeps the conversation private to its author. HR can return to the conversation, refine a proposal or start fresh when the saved draft changes. Adding suggestions places unassigned activities in the editor, where HR can edit their dates, titles and assignees. Saving the checklist and explicitly starting it remain separate actions.

## Onboarding acceptance cases

These working cases apply the owning rules above and complement the [foundation admission/linking criteria](../platform/02-foundation-acceptance.md#business-authority-and-personnel-preparation). They describe expected outcomes for later human, agent or automated checks, rather than executed tests or an exhaustive exception specification.

Casey is Riley's assigned HR with permission to manage onboarding. Morgan handles external account preparation; Jordan has the relevant Growth authority to record the mentor assignment. Participants have the applicable memberships, assignments and scoped permissions; Riley's Personnel record can precede Riley's account. Each example activity has one named assignee.

The illustrative organization works Monday–Friday and has no holidays on the relevant dates. Riley's initial joining date is Monday 16 November 2026. Access preparation uses a preset deadline of the previous working day; a paperwork follow-up has an HR-adjusted deadline of 23 November. These activities and dates are example content.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| ONB-01: prepare before account admission | Casey prepares Riley's record and onboarding from a preset, manually or with reviewed/applied AI assistance, while account/admission work remains unfinished. Casey saves the draft. | Personnel preparation can continue without Riley's account or membership. Saving dispatches no onboarding activities. AI proposals require explicit application and do not start the process. | [Onboarding](#onboarding), [AI preparation](#ai-assisted-checklist-preparation) |
| ONB-02: explicitly start independent work | Casey verifies the tailored activities/assignees and explicitly starts onboarding. | Named assignees receive their work through the normal personal-work experience. Access preparation is due Friday 13 November from the preset offset. Unrelated activities can progress independently; each action checks only the prerequisites it actually needs. | [Start/independence](#onboarding), [readiness](../platform/02-personal-work.md#responsibility-readiness) |
| ONB-03: observe an owned result | Jordan records the required mentor assignment in Growth with the relevant authority. | The corresponding onboarding activity completes from that defined result. Growth retains ownership; onboarding tracking grants no extra Growth authority. | [Activity completion](#onboarding) |
| ONB-04: propose changed deadlines | Access preparation is unfinished and the mentor activity is complete. Casey changes joining to Thursday 19 November. | Propose Wednesday 18 November for access preparation. Its effective deadline stays 13 November until HR applies the proposal. Preserve the manual paperwork deadline of 23 November and the completed mentor activity/history. | [Joining-date changes](#joining-date-changes) |
| ONB-05: apply a reviewed proposal | Casey reviews and applies the proposed access-preparation deadline from ONB-04. | The applied deadline becomes 18 November. Preserve the earlier deadline, joining-date change and attributable application history. Other workflow-owned dates are not changed by this activity recalculation. | [Explicit application](#joining-date-changes) |
| ONB-06: confirm external work | Morgan prepares the external account and explicitly confirms the assigned activity's completion. | External completion requires the assignee's confirmation. Recording it does not itself provision the external account, admit Riley or establish a Personnel/account link. | [External completion](#onboarding), [Personnel identity](02-people-and-relationships.md#person-records-and-account-linking) |
| ONB-07: close explicitly | All activities in Riley's tailored checklist are complete. Casey explicitly closes onboarding. | The final activity makes the process ready, without closing it automatically. HR's confirmation closes onboarding; ongoing probation/mentoring retain their independent lifecycles. | [Closure](#onboarding) |
| ONB-08: cancel unfinished onboarding | In an alternative branch before closure, Riley withdraws after the external account was prepared. Casey cancels with a reason. | Stop remaining onboarding actions/reminders and preserve completed work/history. Cancellation does not reverse external preparation or other completed results. Necessary cleanup remains separately authorized through the owning features. | [Cancellation](#onboarding) |
| ONB-09: flag a lost required result | Before Casey closes the active onboarding, Riley's required mentor assignment is removed without a valid replacement. | The automatically completed mentor activity needs attention again. Final closure waits until resolved; unrelated permitted work can continue. Preserve the earlier completion and source history without rolling back Growth work. | [Result changes before closure](#result-changes-before-closure) |
| ONB-10: preserve a still-valid result | Before closure, the mentor assignment changes to another valid assignment and the required result remains satisfied. | The activity remains satisfied. A source-record change alone does not require the activity to be completed again. | [Result validity](#result-changes-before-closure) |
| ONB-11: satisfy the requirement again | Following ONB-09, an authorized Growth participant records a valid replacement mentor assignment. | The activity completes through the ordinary recorded-result rule. Preserve the earlier completion, intervening need for attention and replacement history. Final closure still requires all other activities and Casey's explicit confirmation. | [Result recovery](#result-changes-before-closure), [HR closure](#onboarding) |

Repeat assisted authoring with complete manual content while inference is available and unavailable under the [shared authoring rules](../platform/02-ai-assistance.md#one-authoring-workflow). Closed-case and external-confirmation corrections, cancellation cleanup and linking exceptions remain open below.

## Offboarding acceptance cases

These working cases use the agreed rules above; they are not executed checks or an exhaustive exception specification. In a separate departure scenario, Riley's company relationship ends on Friday 20 November 2026. Casey is assigned HR with offboarding-management permission; Morgan has the relevant organization-access authority and receives equipment; Jordan has the relevant Growth handover authority. Participants have the required memberships, assignments and scoped permissions. The organization works Monday–Friday with no relevant holidays.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| OFF-01: prepare and explicitly start | Casey tailors the offboarding preset manually or with reviewed/applied AI assistance, saves the draft and later explicitly starts it. | Saving or AI generation alone dispatches no activities. Explicit start creates the individually assigned work. HR coordination grants no authority to perform another module's actions. | [Offboarding](#offboarding), [AI preparation](#ai-assisted-checklist-preparation) |
| OFF-02: schedule around the end date | The preset places handover one working day before 20 November, assignment-ending work on that date and equipment receipt one working day after. Casey overrides equipment receipt to 26 November. | Initial preset dates are 19, 20 and 23 November. Casey's explicit override sets equipment receipt to 26 November. Preserve the deadline changes/history; these dates do not change the relationship end or access cutoff. | [Deadline anchor/overrides](#offboarding-activity-deadlines) |
| OFF-03: coordinate authorized handover | Riley has ongoing mentoring or reporting-review responsibilities. Offboarding highlights their permitted status, and authorized coordinators reassign through the owning features. | HR can follow handover status without gaining private source content or authority to make those assignments. Responsibility changes retain their owning feature's rules. | [Handover](#offboarding), [readiness](../platform/02-personal-work.md#responsibility-readiness) |
| OFF-04: suspend access independently | Morgan schedules membership suspension for 18 November at 18:00 in the organization's time zone. The cutoff arrives while handover is unfinished. | Membership suspension proceeds. New protected operations by Riley in that organization are denied, while authorized coordinators can continue resolving outstanding work. Riley's relationship still ends on its separate 20 November date. | [Access independence](#offboarding), [scheduled suspension](../platform/02-organizations-and-access.md#membership-suspension) |
| OFF-05: retain the actual relationship end | The 20 November end date passes while equipment receipt is still pending. Morgan records receipt on 26 November through the assigned external-work confirmation. | The relationship ends on 20 November. The open cleanup activity does not extend it to 26 November; Personnel and offboarding history remain distinct. | [Relationship/checklist separation](#offboarding), [activity confirmation](#onboarding) |
| OFF-06: cancel with access follow-up | In an alternative branch before suspension takes effect, Casey cancels unfinished offboarding with a reason while Morgan's scheduled cutoff exists. | Stop obsolete departure activities/reminders and retain completed work/history. The access schedule is not cancelled automatically; separate administrator review and outstanding access follow-up remain visible. | [Cancellation](#offboarding), [access schedule authority](../platform/02-organizations-and-access.md#membership-suspension) |
| OFF-07: close explicitly | All tailored activities are complete. Casey performs final HR confirmation. | The final activity does not close the case automatically. HR explicitly closes offboarding without rewriting the relationship-end date, access decision or earlier work history. | [HR closure](#offboarding) |
| OFF-08: propose revised departure deadlines | In an alternative branch on 17 November, authorized Personnel staff change the relationship end from 20 to Friday 27 November. Handover and assignment-ending work remain unfinished and use their preset offsets; equipment receipt retains Casey's manual 26 November deadline. | Propose 26 November for handover and 27 November for assignment-ending work. Their existing 19/20 November deadlines remain effective pending HR application. Preserve the manual equipment deadline and any completed activities/history. | [Relationship-end date changes](#relationship-end-date-changes) |
| OFF-09: apply revised departure deadlines | Casey reviews and explicitly applies the proposal from OFF-08. | Handover and assignment-ending deadlines become 26 and 27 November. Preserve the original deadlines and attributable change/application history. Applying the proposal does not change the access cutoff. | [HR application](#relationship-end-date-changes) |
| OFF-10: review access separately | The end-date change in OFF-08 occurs while Morgan's 18 November, 18:00 suspension is still scheduled. No separate authorized access change has been applied. | Flag the schedule for Morgan's review. The original cutoff remains effective, independently of the revised 27 November relationship end and HR's deadline application. HR can continue permitted work; the date change does not itself reschedule suspension or restore access. | [Access follow-up](#relationship-end-date-changes), [administrator authority](../platform/02-organizations-and-access.md#membership-suspension) |
| RET-01: return under a new relationship | Riley later rejoins the same organization. Authorized Personnel staff record the new dated relationship, and assigned HR prepares onboarding where needed. | Reuse Riley's Personnel identity and preserve the earlier relationship's end and onboarding/offboarding history. The intervening gap is not filled by extending the old period. Record reuse does not restore access; admission and related responsibilities follow their owning rules. | [Returning people](#returning-to-the-organization) |

Repeat selected AI-assisted authoring with complete manual input while inference is available and unavailable. Corrections to historical relationship periods or closed cases and changes to completed activity results remain focused design; these cases establish only the currently agreed scheduling and lifecycle rules.

## Open questions

Cleanup beyond retiring pending onboarding activities, corrections to closed cases or external completion confirmations, and additional completion sources remain open. Activities automatically completed from recorded results follow the agreed [pre-closure validity rules](#result-changes-before-closure) while onboarding is active. Joining-date changes use the agreed [reviewed deadline proposal](#joining-date-changes), and an open date edit needs explicit re-confirmation after the checklist changes; precise recalculation/presentation remains focused design. Trusted linking automation, conflicting existing associations and detailed confirmation permissions also require design; [identity design](../architecture/03-identity-and-isolation.md#identity-and-admission) owns the technical trust and linking mechanisms.

Offboarding uses the agreed [relationship-end deadline anchor and HR overrides](#offboarding-activity-deadlines), with [reviewed proposals and separate access follow-up for later end-date changes](#relationship-end-date-changes) while active. Detailed cancellation cleanup, changes to completed activity results, corrections to historical relationship periods or closed cases, configuration and automation remain focused design. Access rescheduling and readmission remain with the [owning access rules](../platform/02-organizations-and-access.md#membership-suspension).

The [returning-person identity/history rule](#returning-to-the-organization) is agreed. Detailed return preparation and decisions about earlier assignments, responsibilities and assessment context remain focused design; readmission stays with its owning access rules.
