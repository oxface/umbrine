# People, relationships and probation

## Person records and account linking

Personnel represents employees, contractors, interns and external collaborators, including people without user accounts. A Personnel record belongs to an organization and can be explicitly linked to an application user. A global application user may have memberships and separate Personnel records in several organizations. Pre-registration and invitations must work before the person's first login; matching email text alone does not establish an account link.

Access admission has an independent lifecycle; see [identity design](../architecture/03-identity-and-isolation.md). The [person/account separation decision](adr/0001-people-independent-of-accounts.md) explains the boundary.

Successful hires can enter through [Hiring's explicit Personnel handoff](../hiring/02-assessment.md#successful-hire-personnel-handoff), subject to the ordinary Personnel record/account-linking and onboarding rules.

Someone returning to the same organization retains this Personnel identity under the [returning-person rules](02-onboarding-and-offboarding.md#returning-to-the-organization), with a new dated company relationship and preserved earlier history.

### Explicit account association

The initial manual workflow uses a separate **Link Personnel accounts** permission together
with permission to view the person. Ordinary profile editing, technical administration and
grant authority do not confer account-linking authority. An authorized person selects an
active member of the same organization and explicitly confirms their identity; a matching
name or email does not create the association.

A Personnel record has at most one current account link. Within one organization an account
can link to at most one Personnel record; the same global account can have separate records
in different organizations. Link corrections require explicitly unlinking with a reason before
linking another account. Keep the earlier association and correction in business history.

Linking can accompany a draft or recorded profile. It does not create or change memberships,
business permissions, employment status or profile approval. Suspending a member retains the
association and its history; access continues to follow current membership and permission
checks. Automated or invitation-bound linking and broader recovery remain focused design.
See the [implementation boundary](03-people-implementation.md#explicit-personnelaccount-linking).

## Onboarding

See [onboarding behavior](02-onboarding-and-offboarding.md#onboarding) for reusable presets, independent work, assigned-HR coordination and the process lifecycle.

## Offboarding

See [offboarding behavior](02-onboarding-and-offboarding.md#offboarding) for departure coordination, handover, access follow-up and the process lifecycle.

## HR information and peer-owned views

Personnel is the HR/people-management application and includes restricted HR administration information and employment-related documents where needed, rather than requiring a third application solely because some fields are sensitive. Its professional profile views and restricted HR details use the same authoritative person identity with appropriately scoped access. The Employee application exposes permitted self-service views. Exact fields, document types, editing rights and approvals require focused design; finance, payroll and the previously deferred medical-evidence workflow remain outside the initial scope.

The Personnel application may display permitted project participation and Growth history, but the Projects and Growth modules retain authoritative ownership. Personnel presents their permitted results without becoming their authoritative writer. [Module contracts](../architecture/03-structure-and-stack.md#modules-contracts-and-hosts) define technical access boundaries. Management views must preserve both person/resource access and any narrower field/document restrictions in backend results, including lists and exports.

### Technology experience

Personnel owns each person's technology experience. Employees with a linked profile can add,
edit or remove their own entries from the Employee portal. Each entry describes one activity,
its technologies, optional deployment context and provider, and the date it was last used.
Coordinators with [expert discovery access](../projects/02-behavior.md#subject-matter-expert-engagement)
can see matching entries as self-reported experience. Removing an entry withdraws it from
discovery. Creation, edits and removal retain the complete entry snapshot with its actor, time
and version in Personnel's transactional audit. These snapshots remain separate from the
general person timeline and public expert discovery. Growth continues to own the outcomes of
formal skill assessment and experience approval.
Broader [professional-profile and CV uses](../growth/02-development.md#technology-knowledge-and-experience)
retain their deferred scope.

## HR responsibility

Personnel records which HR people are assigned responsibility for an employee. An employee can have several responsible HR people at the same time, each acting within their granted business permissions. Primary/secondary roles are not required. HR responsibility is distinct from the person's manager, mentoring relationships and technical organization administration.

A separate Personnel permission authorizes assigning or changing an employee's responsible HR. Each organization can grant it to appropriate coordinators or HR leads. Assignees are active organization members; the employee can still be a pre-account draft, and the assignee need not have a linked Personnel record. Neither an HR assignment nor a role named HR grants business access. An assigned HR person never acts through that assignment on their own linked record: HR coordination of onboarding, offboarding, employment end and correction, and probation refuses the subject even when they are assigned to themselves. For these Personnel rules, every account that is or has ever been linked to the record is the subject, so an unlink or relink does not restore that authority. The HR responsibility check that other modules consume applies the same rule, and so does [leave approval](02-absence.md#absence-requests-and-coverage). [Growth](../growth/02-reviews.md) owns the corresponding review-process rules. Suspension preserves the recorded responsibility and history while withdrawing organization access; a coordinator can remove an unavailable assignment.

[Performance review initiation](../growth/02-reviews.md#requests-preparation-and-initiation) and [PIP initiation](02-performance-improvement.md#preparation-and-initiation) use both the employee-specific HR assignment and the corresponding start permission. [PIP outcome decisions](02-performance-improvement.md#progress-review-and-outcome) also use HR assignment with their own permission. [Onboarding](02-onboarding-and-offboarding.md#onboarding) and [offboarding](02-onboarding-and-offboarding.md#offboarding) coordination reuse these HR assignments with permission to manage the respective process. Growth continues to own the review process; Personnel owns PIP cases. Cover/handover details and further HR-process uses require focused design.

## Job and job-profile assignments

Personnel records dated assignments to published [Growth job profiles](../growth/01-domain.md#language), with optional company job title and career level. Several assignments can coexist. Record effective start/end dates and reasons, and preserve earlier assignments when ending one. Profiles remain organization-owned definitions in Growth; Personnel retains the selected profile name, public reference and exact published revision.

**Assign employee job profiles** is separate from ordinary profile editing, HR responsibility and technical administration. It also requires Personnel viewing authority. An applied person is required; no application account is required. The same profile cannot be assigned twice over overlapping dates. Different profiles can coexist. Ending one assignment does not end the others, change confirmed proficiency or grant/revoke application permissions.

A newly published profile does not silently change a person's assigned expectations. End the earlier assignment and record the intended revision with its effective period. PPR captures the chosen current/target profiles separately; a positive PPR does not automatically change a company job assignment. Broader job catalogues, organizational positions/headcount and separate job-change workflows remain future scope.

These distinctions do not impose a universal title hierarchy. [SFIA job profiles](https://sfia-online.org/en/tools-and-resources/using-sfia/practical-guidance/building-sfia-based-skills-profiles) provide terminology guidance. Architect can be a job title; Team Lead can be a company job or a scoped working responsibility.

## Baseline working hours

To support the future [staffing/allocation direction](../projects/02-staffing-and-allocation.md), Personnel maintains each person's baseline working hours with dated changes. Staffing uses the hours applicable to the period as its capacity baseline. For example, Alex has 40 hours a week through 31 October and 32 hours a week from 1 November. Preserve earlier values and their effective periods under the [shared business-audit rules](../platform/02-shared-conventions.md#business-audit).

These planning hours are distinct from [Time Reporting's reporting targets](../time-reporting/02-behavior.md#weekly-expectation-and-overtime). A baseline-hours change does not itself change the reporting target. Recording a weekly total does not specify individual working days or a daily schedule.

Maintenance authority, defaults, detailed date validation and the treatment of planning periods crossing a change date remain focused design. This supporting direction retains staffing's future-scope status.

## Confirmed skill levels

Personnel's people-management views include the employee's current confirmed skill levels, connected to the [approved performance review assessments](../growth/02-reviews.md#contributions-consolidation-and-approval) that inform them. Framework maintainers control the [skill-level rubrics](../growth/02-development.md#framework-publication); the rubric definition, a review's assessment and the employee's currently recognized proficiency are distinct concepts.

An independently confirmed, externally sourced [starting baseline](../growth/02-development.md#starting-from-previous-assessments) can also establish recognized levels without recreating a historical PPR. Growth retains the source rating, assessment date, explicit rubric mapping, confirming actor and confirmation history. **Confirmed skills** on the employee’s Personnel record shows the recognized skill level, original source name, assessment date, original rating and confirming reviewer. An explicit native review confirmation or withdrawal takes precedence for the same skill. When multiple historical baselines map to the same skill, the latest original assessment date governs the starting level. Self-reported provisional ratings do not establish confirmed Personnel levels, and a coarse prior rating does not fabricate detailed rubric-point findings.

When Growth's final business approval [closes the performance review](../growth/02-reviews.md#closure-and-subsequent-assessments), Personnel applies its explicitly confirmed full skill levels without a separate HR approval. Retain the source review, rubric revision and assessment date, respecting the source access rules. Growth's finalized assessment remains authoritative for the level that review confirmed; Personnel does not independently edit a copy of that judgment. Employment decisions remain separately authorized Personnel actions.

A later approved and closed review that deliberately reassesses a skill against unchanged requirements may confirm a higher or lower current level. Preserve the earlier confirmations, evidence, rubric context and attribution in assessment history.

A review that omits a skill or leaves it unassessed does not replace that skill's existing confirmed level. A finding about selected rubric points or completion of a roadmap objective does not itself imply that a full skill level has been confirmed.

An approved review can explicitly withdraw a recognized level when its supported full-skill result
is [Not demonstrated](../growth/02-reviews.md#assessed-levels-and-not-demonstrated). This also covers
a previously confirmed one-level ability. Show that no level is currently confirmed, with the
withdrawal's source and date where permitted; retain the earlier confirmation in history rather
than restoring it as the current value. An unassessed or omitted skill never has this effect.

### Reassessment and current proficiency

Reconsider an earlier judgment through Growth's [ordinary new assessment process](../growth/02-reviews.md#closure-and-subsequent-assessments), normally after the previous review is closed. The new assessment can focus on the relevant requirements and establish a new confirmation of current proficiency. Preserve prior closed reviews and their assessment context.

After starting-baseline setup, reassessed skill-level changes come from explicit approved full-level confirmations in the new assessment. Reusing earlier evidence or explaining why it needs reconsideration does not rewrite the source review or external baseline source.

## Organization structure

[Organization Structure](../organization/02-behavior.md#organization-structure) owns organizational-unit and location definitions and their structural relationships. Personnel owns each person's dated affiliations with those units/locations and reporting relationships. [Team definitions and membership belong to Projects](../projects/02-behavior.md#team-and-individual-participation), separately from the person's relationship with the company.

Personnel-authorized people end or reassign current affiliations before a referenced department/location is retired, following the [Organization retirement rules](../organization/02-behavior.md#retiring-departments-and-locations). Preserve the person's dated affiliation history.

The **Affiliations** tab on a recorded Personnel profile shows the unit and work location
timeline. People with Personnel viewing authority can read it. The **Manage Personnel
affiliations** permission allows direct changes. A person can have one organizational unit and
one work location on a given day. Either affiliation can be vacant. Choose definitions already
maintained in Organization. A unit may be a department or a business unit.

The organization calendar supplies today's date. First and last days are inclusive, and the last
day can be left open. Record historical, current or future periods. A transfer closes a previous
overlapping period of the same kind on the day before the new one starts. A transfer preserves
the other kind of affiliation and must fit before any already scheduled successor. End a current
affiliation to record its last day, or cancel a period starting today or later. Cancelling a planned
transfer restores the previous end date when the prior definition is active and the remaining
schedule permits it. Cancel dependent later transfers first.

Keep ended and cancelled periods visible and record changes in the person's history. Archived
definitions remain visible on historical affiliations and are excluded from new selections.

Personnel supplies eligible recorded identities to [Organization's unit lead schedule](../organization/02-behavior.md#unit-leads). A unit lead is a dated responsibility for a unit. Personnel owns each individual's [reporting line](#dated-reporting-lines).

### Dated reporting lines

On an applied Personnel profile, **Managers** shows one direct manager on any given day,
including past and scheduled periods. A person can have gaps or no manager. The same tab shows the
person's current direct reports. Reads and timeline changes use the organization's
[local business date](../platform/02-shared-conventions.md#dates-business-time-and-calendars),
independent of the unit lead schedule. Manager and direct-report names link to their Personnel profiles.

People with Personnel viewing authority can read these relationships. Editing also requires
**Assign direct managers**. Managers must be recorded people in the same organization.
A linked application account is optional. Unit leadership, affiliations, HR responsibility,
mentoring, job assignments and business authority are maintained separately.

Dates are inclusive. Starting a new line during the previous manager's period ends the previous
period on the preceding day. The new period must finish before any scheduled successor starts.
A person cannot report to themself or be part of a circular chain on any day in the proposed period.
The system checks shared effective dates across all links in the chain, including future lines.

End a current line to record its last day, or cancel a line starting today or later. When cancelling,
resolve any dependent later handover first. The earlier manager's period resumes until its prior
end or the next recorded manager, whichever comes first, when that extension is safe. An extension
that would create a cycle leaves the earlier end date in place. The timeline retains ended and
cancelled lines. Person History records the actor, affected managers and dates.

Changes to a person's timeline and their audit event commit together. Personnel serializes graph
changes within an organization so concurrent updates to separate profiles cannot create a cycle.

## Probation

See [probation behavior](02-probation.md) for Personnel ownership, reusable organization-configured setup using ordinary Growth reviews.

## Performance improvement plans

See [PIP behavior](02-performance-improvement.md) for the Personnel-owned improvement case and its remaining questions.

## Business acceptance cases

These cases apply the agreed job/profile assignment, HR responsibility and organizational-relationship rules to observable outcomes for later human, agent or automated checks. They are not executed tests or an exhaustive exception specification. [Foundation criteria](../platform/02-foundation-acceptance.md#business-authority-and-personnel-preparation) already cover pre-account preparation, trusted linking and the combination of HR assignment with workflow-specific permission. [Growth cases](../growth/02-reviews.md#business-completion-walkthrough) cover review closure and confirmed skill levels; [onboarding/offboarding cases](02-onboarding-and-offboarding.md#onboarding-acceptance-cases) cover joining, departure and return.

Riley has a Personnel record in Aster. Casey holds job-profile-assignment and HR-assignment-management permissions within Riley's people scope and the relevant Personnel authority for the affiliation/reporting examples. Jordan is another HR colleague. Morgan holds technical organization-administration permissions only. Taylor holds separate structure-management authority. Participants have the memberships and other prerequisites required for their actions. Job/profile labels, units, locations and dates are illustrative; the referenced definitions already exist and the example dates are valid.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| PER-01: record an initial job/profile assignment | Casey records Riley's Senior Developer job profile and job assignment, effective 1 September 2026. | The authorized job-profile-assignment action applies directly, without another proposal/approval step. Retain the effective period, actor and change history. It does not itself grant an authorization role or project responsibility. | [Job/profile assignment management](#job-and-job-profile-assignments), [job/profile meaning](01-domain.md#language), [audit](../platform/02-shared-conventions.md#business-audit) |
| PER-02: hold concurrent assignments | Riley already has the Developer assignment. Casey adds an Engineering Manager assignment effective 1 October, with its own seniority and period. | Both company assignments coexist on Riley's Personnel record with independent periods and history. Adding the manager assignment does not replace the Developer assignment or grant management access to private records. | [Concurrent assignments](#job-and-job-profile-assignments), [structure/authority separation](../organization/02-behavior.md#organization-structure) |
| PER-03: change one seniority | Continuing PER-02, Casey changes the Developer seniority from Senior to Principal effective 1 November. | The dated record shows Senior before the change and Principal from the new effective date. Preserve the earlier assignment and attributable change. The Engineering Manager assignment and project responsibilities remain independent. | [Dated job changes](#job-and-job-profile-assignments), [audit](../platform/02-shared-conventions.md#business-audit) |
| PER-04: end one concurrent assignment | Riley still holds Developer and Engineering Manager assignments. Casey records that the manager assignment has ended while the Developer assignment continues. | Preserve the manager assignment's effective period and history. Ending that assignment does not itself end the Developer assignment, company relationship or project participation. | [Independent assignments](#job-and-job-profile-assignments), [relationship distinctions](01-domain.md#language) |
| PER-05: enforce assignment authority and scope | Morgan, or an assigned HR colleague without job-profile-assignment permission, attempts a job/profile assignment change. Separately, Casey attempts a change for someone outside Casey's permitted people scope. | Each attempt is denied. Technical administration, HR responsibility and a manager title do not substitute for the scoped job-profile-assignment permission. | [Assignment authority](#job-and-job-profile-assignments), [separate business authority](../platform/02-foundation-acceptance.md#business-authority-and-personnel-preparation) |
| PER-06: assign several responsible HR people | Casey uses the HR-assignment-management permission to assign both Casey and Jordan responsibility for Riley. | Both HR assignments can coexist without a mandatory primary coordinator. Each person still needs the relevant business permission for an HR process; the assignments do not change Riley's manager or mentoring relationships. | [HR responsibility](#hr-responsibility), [workflow authority criteria](../platform/02-foundation-acceptance.md#business-authority-and-personnel-preparation) |
| PER-07: distinguish HR coordination from assignment management | Jordan is assigned HR responsibility for Riley but lacks HR-assignment-management permission. Jordan attempts to change Riley's responsible HR assignments. | The change is denied. Casey can make an authorized change within the granted scope, retaining the actor and history. Being responsible HR does not itself grant authority to maintain those assignments. | [Separate assignment permission](#hr-responsibility), [audit](../platform/02-shared-conventions.md#business-audit) |
| PER-08: retain dated unit and location affiliations | Riley belongs to Delivery and the North office through October. Through the permitted Personnel change process, Casey records Platform and the South office from 1 November. | Current and historical affiliations retain their effective periods and reference the existing Organization definitions. This changes Personnel relationships rather than moving the definitions or changing Projects team membership. It does not prescribe an approval policy for affiliation changes. | [Affiliation ownership](#organization-structure), [affiliation meaning](01-domain.md#language), [audit](../platform/02-shared-conventions.md#business-audit) |
| PER-09: retain reporting history | Through the permitted Personnel change process, Casey records Taylor as Riley's manager from 1 November, following Jordan's earlier reporting period. | Preserve the earlier manager and dates. The reporting change does not itself replace Riley's company job assignments, assigned HR, mentor or project leadership relationships, or grant private business access. | [Dated reporting relationships](#dated-reporting-lines), [reporting meaning](01-domain.md#language), [structure boundaries](../organization/02-behavior.md#organization-structure) |
| PER-10: coordinate current affiliations before retirement | In an alternative branch, Delivery still has current Personnel affiliations when Taylor attempts to retire it. Taylor has no Personnel authority to change those affiliations. | Retirement waits for authorized Personnel staff to end or reassign the current affiliations. Taylor's structure-management permission does not authorize those Personnel changes. Resolving affiliations alone does not resolve any separate Projects ownership prerequisite. | [Personnel affiliation changes](#organization-structure), [retirement prerequisites](../organization/02-behavior.md#retiring-departments-and-locations) |
| PER-11: preserve references after retirement | Delivery owns no internal projects. Authorized Personnel staff have resolved all its current affiliations, and Projects-authorized people have resolved its active customer-account relationship ownership and customer-project delivery ownership. Taylor retires Delivery. | Earlier Personnel affiliations still resolve to the archived department. Exclude it from new selections rather than deleting its referenced history. Preserve the separate Personnel, Projects and structure changes with their attribution. | [Retirement](../organization/02-behavior.md#retiring-departments-and-locations), [historical definitions](../platform/02-data-and-content.md#historical-definitions-and-removal) |

Person and narrower field/document restrictions apply to the cases and their history. Reading a permitted professional profile does not itself authorize restricted HR documents or private Growth/Hiring content, including through lists or exports, under the [source-access rules](#hr-information-and-peer-owned-views). Historical corrections, HR cover/handover and active-work reassignment remain focused design below. These cases do not promote future staffing's baseline working hours or deferred PIPs into v1.

## Open questions

[PIP open questions](02-performance-improvement.md#open-questions) remain in the dedicated behavior document.

Dated job-profile assignments are implemented. Broader [job history, concurrent assignments and direct job management](#job-and-job-profile-assignments) are agreed. Detailed forms, effective-date validation/corrections, definition links, permission implementation and contracts require focused design.

[Baseline working hours](#baseline-working-hours) and their dated Personnel ownership are agreed for future staffing. Their maintenance authority and detailed period handling remain open in that section.

Exact person/HR fields, document types, editing permissions and approval rules require design. [Organization design](../organization/02-behavior.md#open-questions) tracks structure packaging and change authority; business management authority remains separate from technical organization administration.

[HR responsibility](#hr-responsibility) allows several concurrent assignments managed through a separate Personnel permission. Cover/handover and further HR-process uses remain open; detailed permission scoping belongs to focused design.

The [reassessment rules](#reassessment-and-current-proficiency) use ordinary new assessments while preserving closed history. The Growth/Personnel contract remains focused design.

Remaining [onboarding and offboarding questions](02-onboarding-and-offboarding.md#open-questions) live with their owning behavior.

Probation's remaining [configuration and coordination questions](02-probation.md#evidence-and-open-questions) live with its behavior rules; internal development and assessment stay with Growth.
