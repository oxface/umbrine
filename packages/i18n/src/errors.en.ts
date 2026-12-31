export default {
  'inference.settings.conflict':
    'AI assistance settings changed. Reload the current settings before trying again.',
  'inference.settings.reason-required': 'Enter a reason for changing AI assistance availability.',
  'inference.organization-disabled':
    'AI assistance is disabled for this organization. An administrator can enable it in organization settings.',

  'import.project-dataset-invalid': 'Choose a supported Projects CSV template.',
  'import.project-account-missing': 'Use the source key of an imported customer account.',
  'import.project-account-changed':
    'Keep the original customer account for this project source key.',
  'import.assignment-project-missing': 'Use the source key of an imported project.',
  'import.assignment-person-missing': 'Use the source key of an imported Personnel profile.',
  'import.project-assignment-identity-changed':
    'Keep the original project, person, and start date for this assignment source key.',
  'import.relationship-date-format':
    'Enter dates as YYYY-MM-DD. Leave the end date blank for an open period.',
  'import.relationship-person-missing': 'Use the source key of an imported Personnel profile.',
  'import.employment-date-format': 'Enter a valid first day of employment in YYYY-MM-DD format.',
  'import.employment-source-invalid':
    'Use EmploymentAgreement, PreviousHrSystem, or OtherPersonnelRecord.',
  'import.employment-period-conflict':
    'This person has a conflicting employment period. Review their Employment tab before applying.',
  'import.relationship-definition-missing':
    'Use the source key of an active imported unit or location.',
  'import.relationship-manager-overlap': 'This period overlaps another direct-manager assignment.',
  'import.relationship-manager-missing':
    'Use the source key of an imported manager’s Personnel profile.',
  'import.relationship-identity-changed':
    'Keep the original person, start date, and affiliation kind for this key. Cancelled periods cannot be updated.',
  'import.relationship-handover':
    'This period is part of a recorded handover. Resolve the handover in Personnel first.',
  'import.file-too-large': 'This CSV exceeds the import size limit.',
  'import.malformed-csv': 'Check the CSV quoting and remove invalid characters.',
  'import.header-invalid': 'Use the columns from the provided CSV template.',
  'import.too-many-rows': 'Split the file into imports of up to 250 data rows.',
  'import.column-count': 'This row has a different number of columns from the template.',
  'import.source-key-invalid':
    'Use a source key with 1–80 letters, numbers, dots, dashes, or underscores.',
  'import.source-key-duplicate': 'This source key appears earlier in the file.',
  'import.no-rows': 'Add at least one data row under the header.',
  'import.person-unapplied-draft': 'Review or apply this profile’s draft before importing changes.',
  'import.structure-archived': 'This source key belongs to an archived definition.',
  'import.structure-kind-changed': 'A repeat import must keep the definition’s original kind.',
  'import.structure-parent-missing':
    'Use an active parent’s source key and place new parents before their children.',
  'operator.reason-required': 'Enter a reason of up to 500 characters.',
  'organization.change-limit':
    'You can create or change organizations at most 5 times per day. Try again after midnight UTC.',
  'invitation.daily-limit':
    'This organization has sent 50 invitations today. Try again after midnight UTC.',
  'organization.expert-publishing-unavailable':
    'New expert opportunities are restricted by the current organization, entitlement, or rollout settings.',
  'support.duration-invalid': 'Choose an access duration of 15, 30, or 60 minutes.',
  'support.scope-invalid': 'Choose a published Handbook page and an active organization member.',
  'support.session-not-found':
    'This support session is unavailable. Refresh the list to check its status.',
  'handbook.assistant.notes-invalid':
    'Enter policy notes or refinement instructions of up to 12,000 characters.',
  'handbook.assistant.input-too-large':
    'Shorten the Markdown or instructions before generating a proposal.',
  'handbook.assistant.turn-limit': 'This conversation has reached its drafting limit.',
  'handbook.assistant.unavailable':
    'The drafting assistant could not prepare a proposal. Try again or continue editing.',

  'personnel.technology.invalid':
    'Enter one to eight technologies, an activity and a last-used date up to today.',
  'personnel.technology.profile-required':
    'Link an employee record to your account to manage technology experience.',
  'projects.experts.criteria-invalid':
    'Enter up to eight technologies and keep each search term under 81 characters.',

  'handbook.page.not-found': 'This Handbook page is unavailable.',
  'handbook.page.slug-unavailable': 'This page address is already in use.',
  'handbook.page.slug-invalid': 'Enter a valid page address, such as vacation-policy.',
  'handbook.page.title-invalid': 'Enter a Handbook title of up to 200 characters.',
  'handbook.page.section-invalid': 'Enter a section of up to 100 characters.',
  'handbook.page.position-invalid': 'Enter a valid page position.',
  'handbook.page.markdown-invalid': 'Markdown can contain up to 250,000 characters.',
  'handbook.page.incomplete': 'Save a title, section, and Markdown content before publishing.',
  'handbook.review.publisher-unavailable':
    'Choose another active member who can publish Handbook pages.',
  'handbook.review.unpublished-draft-required':
    'Save an unpublished change before requesting review.',
  'handbook.review.reason-invalid': 'Enter a reason for return of up to 2,000 characters.',

  'growth.experience.invalid':
    'Check the experience dates, active-use estimates and evidence. Active use cannot exceed the stated period or include future work.',
  'growth.experience.policy-invalid': 'Enter a positive conversion rate and a policy explanation.',
  'growth.experience.confirmation-invalid':
    'Select included experience sources for this skill under the review’s XP policy. Only consolidation can propose confirmed XP.',
  'growth.experience.threshold-unmet':
    'This level requires more confirmed practical experience. Confirm sufficient experience in this review or retain the current skill level.',

  'personnel.employment.date-overlap':
    'Choose a date within the latest employment period and after any earlier period.',
  'personnel.employment.end-before-start':
    'The last day must be on or after the first day of employment.',
  'personnel.employment.end-reason-required': 'Select a departure reason.',
  'personnel.employment.end-note-too-long': 'Keep the private HR note within 2,000 characters.',
  'personnel.employment.existing-source-required': 'Select the source used to verify employment.',
  'personnel.employment.correction-details-required':
    'Open Employment again and enter the proposed correction.',
  'personnel.employment.correction-evidence-required':
    'Enter an evidence reference of up to 500 characters and a reason of up to 1,000 characters.',
  'personnel.employment.correction-unchanged': 'Change the first day or verification source.',
  'personnel.employment.correction-verified-only':
    'This workflow applies to verified existing employment. Review confirmed-hire details in Hiring and Onboarding.',
  'personnel.employment.correction-departure':
    'The period has a recorded departure. You can propose a source correction, and HR can review the date with the departure owner.',
  'personnel.employment.correction-case-exists':
    'A checklist or probation record uses this employment period. Ask the case owner to review the discrepancy before proceeding. You can still propose a source correction.',
  'personnel.employment.existing-start-required': 'Enter the first day of employment.',
  'personnel.employment.existing-start-in-future':
    'Enter a first day on or before today in the organization’s time zone.',
  'personnel.checklist.preset-departure-reason-invalid':
    'Select a valid departure reason for the offboarding preset.',

  'personnel.role.invalid': 'Provide valid assignment dates and a reason.',
  'personnel.role.applied-required': 'Apply the person’s profile before assigning a job profile.',
  'personnel.role.overlap': 'This profile already has an assignment covering those dates.',
  'growth.review.reuse-invalid':
    'The previous result cannot be reused for this assessment. Check the rubric revision and source.',

  'growth.planning.selection-invalid': 'Select valid proposal items or published requirements.',
  'growth.planning.target-invalid': 'Choose an eligible roadmap, skill or job profile draft.',
  'growth.profile.proposal-invalid': 'The proposal needs valid published skills and levels.',
  'growth.skill-tags.no-options': 'There are no unused tags to suggest for this skill.',
  'growth.skill-tags.proposal-invalid':
    'Review the current tag catalogue and request fresh suggestions.',
  'growth.planning.instruction-required': 'Describe what you want the assistant to prepare.',

  'growth.assistance.turn-limit': 'Start a fresh conversation to continue.',
  'growth.review.already-active':
    'Finish or cancel the existing active review before starting another.',
  'growth.review.assessment-incomplete':
    'Choose an assessed level where applicable and describe the assessment.',
  'growth.review.assistance-instruction-required': 'Enter instructions for the assistant.',
  'growth.review.assistance-kind-invalid': 'This assistance operation is unavailable.',
  'growth.review.contribution-invalid':
    'Check the assessment fields and add an overall conclusion before submission.',
  'growth.review.coverage-incomplete':
    'Assessment coverage is missing. Request focused feedback or record an explicit deferral.',
  'growth.review.deferral-reason-required': 'Explain why this requirement is deferred.',
  'growth.review.finding-invalid':
    'Check the finding, level and selected requirements against this review\u2019s rubric.',
  'growth.review.full-skill-decision-required':
    'Only a full-skill assessment can confirm or withdraw a current level.',
  'growth.review.independent-reviewers-required':
    'Choose a consolidator and final approver other than the employee, with active accounts and the corresponding permissions.',
  'growth.review.level-coverage-incomplete':
    'This full level still has requirements without assessment coverage.',
  'growth.review.member-unavailable': 'Choose an active organization member.',
  'growth.review.participant-not-ready':
    'Check the participant\u2019s active membership, review permission and stage assignment.',
  'growth.review-recurrence.invalid-levels':
    'Enter each career level once, using a name of up to 100 characters.',
  'growth.review-recurrence.assignment-unavailable':
    'Choose an active Personnel job assignment for this employee.',
  'growth.review-meetings.invalid-selection': 'Select between 1 and 100 different employees.',
  'growth.review-meetings.invalid-window':
    'Choose a range of up to 366 days starting today or later, and a capacity of 1 to 50 meetings per day.',
  'growth.review-meetings.working-day-required':
    'Each meeting date must be a working day in the planning range.',
  'growth.review-meetings.capacity':
    'These dates exceed your daily meeting capacity. Adjust the dates or refresh the preview.',
  'growth.review-recurrence.invalid-timing':
    'Use an interval of 1 to 120 months and a preparation lead between zero and the review interval.',
  'growth.review-recurrence.disabled':
    'Regular review scheduling is turned off for this organization.',
  'growth.review-recurrence.already-closed': 'An approved review now sets the next target.',
  'growth.review-recurrence.first-target-required':
    'Set a review target or plan a meeting date to prepare this review.',
  'growth.review-request.already-open': 'A performance review request is already open.',
  'growth.review-request.note-too-long': 'Enter a note of 2,000 characters or fewer.',
  'growth.review-request.decline-reason': 'Enter a reason of 1 to 2,000 characters.',
  'growth.review.person-unavailable': 'The applied employee record is unavailable.',
  'growth.review.point-outside-scope': 'Choose requirements from the selected published rubric.',
  'growth.review.preparation-incomplete':
    'Add a title, published skills, stage names, required participants, consolidator and final approver.',
  'growth.review.meeting-attendees-invalid':
    'Choose up to 100 active members as additional attendees.',
  'growth.review.preparation-invalid': 'Check the review setup for duplicate or oversized fields.',
  'growth.review.published-rubric-required': 'Select a published rubric revision.',
  'growth.review.reason-required': 'Record a reason for this change.',
  'growth.review.return-scope-invalid':
    'Choose active participants and in-scope skills for the revision request.',
  'growth.review.self-assessment-separate-stage':
    'Keep the employee\u2019s self-assessment in a separate stage from independent assessors.',
  'growth.review.skill-outside-scope': 'This skill is outside the review\u2019s retained scope.',
  'growth.review.skill-unavailable': 'Choose an available published skill.',
  'growth.review.target-level-required': 'Choose a target level defined by the selected rubric.',
  'growth.review.unrelated-work-preserved':
    'Change only the requested skills; unrelated assessment work must remain intact.',
  'growth.review.withdrawal-not-supported':
    'A full-skill Not demonstrated assessment must support a level withdrawal.',

  'growth.assistance.instruction-invalid': 'Enter an instruction of up to 16,000 characters.',
  'growth.assistance.input-too-long': 'These sources are too large for one assistant request.',
  'growth.assistance.selection-invalid': 'Select the changes to apply.',
  'growth.assistance.conversation-full': 'Start a fresh conversation to continue.',
  'growth.assistance.kind-invalid': 'This assistance action is unavailable.',

  'growth.roadmap.title-invalid': 'Use a roadmap title of at most 200 characters.',
  'growth.roadmap.pending-reviews':
    'Resolve pending objective agreement, completion and cancellation reviews before closing this roadmap.',

  'growth.review.assessor-not-ready':
    'Assign at least one independent assessor with an active linked account and objective approval permission.',
  'growth.review.assessor-unavailable':
    'Choose another active linked person as the roadmap assessor.',
  'growth.review.agreement-incomplete':
    'Add a title, planned activities and evidence expectations before requesting agreement.',
  'growth.review.claim-invalid': 'Check the completion description and selected progress entries.',
  'growth.review.claim-incomplete':
    'Describe the completed work and check the selected saved progress before submitting.',
  'growth.review.cancellation-pending':
    'Resolve the cancellation request before continuing this objective.',
  'growth.review.explanation-required': 'Enter an assessment explanation.',
  'growth.review.findings-invalid':
    'Check the findings, their exact requirements and supporting evidence.',
  'growth.review.joint-cancellation-required':
    'Request cancellation from the objective’s Assessment tab so an assigned assessor can confirm it.',
  'growth.mentoring.kind-invalid': 'Choose Mentor or Reader.',
  'growth.mentoring.participant-unavailable': 'Choose another active, linked organization member.',
  'growth.mentoring.reassign-required':
    'The participant account link changed. Remove the old assignment before adding it again.',
  'growth.assessment.invalid':
    'Check the source values, participant references, dates and field limits.',
  'growth.assessment.incomplete':
    'Add a title, source document name and original source text before recording the transcription.',
  'growth.assessment.correction-reason-required':
    'Enter a reason for correcting the historical transcription.',
  'growth.baseline.dated-rating-required':
    'Share a rated skill from a recorded assessment with an assessment date.',
  'growth.baseline.published-rubric-required': 'Choose a valid published skill and level.',
  'growth.assessment.source-duplicate':
    'This source document is already retained for this person. Open the existing record to make a correction.',

  'growth.roadmap.person-link-required':
    'You need an applied Personnel profile linked to your account. Ask someone with account-linking authority to prepare it, then refresh.',
  'growth.roadmap.reference-invalid':
    'Select an available published definition and a valid skill level or rubric point.',
  'growth.roadmap.plan-invalid':
    'Check the planning dates, assessment sources, baseline mappings and text limits.',
  'growth.objective.draft-invalid':
    'Check text limits, distinct requirement mappings, progress entries and HTTP/HTTPS reference links.',
  'growth.objective.completion-incomplete':
    'Give the objective a title, planned activities and a completion description.',
  'growth.objective.reason-required': 'Enter a cancellation reason within 16,000 characters.',

  'growth.record.not-found': 'This Growth record is unavailable.',
  'growth.skill.levels-invalid': 'Check rubric keys, text limits and experience thresholds.',
  'growth.skill.incomplete':
    'Complete each rubric level and explain any exceptions to lower-level expectations.',
  'growth.profile.requirements-invalid':
    'Select distinct skills with published revisions and valid proficiency levels.',
  'growth.profile.incomplete': 'Add at least one skill requirement before publishing.',
  'growth.framework.name-required': 'Enter a name before publishing.',
  'growth.framework.too-long': 'The definition exceeds its text limits.',
  'growth.assessor-evidence.invalid': 'Choose valid evidence from your own available records.',
  'growth.assessor-capability.invalid':
    'Choose up to 50 different active skills and up to 50 different tags.',
  'growth.tag.invalid': 'Enter a tag name and keep its name and group within 100 characters.',
  'growth.tag.duplicate': 'A tag with this name already exists in the group.',
  'growth.tags.invalid': 'Select available tags from this organization.',

  'hiring.report.completed':
    'This assessment is published. Start a revision before editing or requesting a new proposal.',
  'hiring.report.not-completed': 'Publish this assessment before starting another revision.',
  'hiring.report.incomplete':
    'Choose your recommendation, write a summary, and provide evidence or a comment for any assessed levels before completing.',
  'hiring.report.missing-sources':
    'Review unavailable observations and source references before completing this assessment.',
  'hiring.report.completion-not-found': 'This published assessment is unavailable.',

  'hiring.report.invalid':
    'Check the assessment draft, retained criterion levels and selected source references.',
  'hiring.report.layout-conflict':
    'Your saved assessment and pending proposal cannot be combined for a layout-only change. Choose Refine content and layout to reconcile them, or review the conflicting text, judgments and source references manually.',
  'hiring.report-format.invalid': 'Keep each format within 16,000 characters and use plain text.',

  'hiring.methods.invalid': 'Keep interview method instructions within 16,000 characters.',
  'hiring.preparation.usage-guide-required':
    'Explain the reduced scope in the discussion guide before shortening this material’s planned time.',
  'hiring.interview.clock-invalid':
    'The interview clock cannot make that change. Refresh and try again.',
  'hiring.interview.not-found': 'This interview is unavailable or has not been shared with you.',
  'hiring.workflow.kit-question-unavailable':
    'Choose a published question linked to a current rubric revision in this section.',
  'hiring.workflow.linked-assessors-required':
    'Choose enough distinct interviewers with active linked accounts in preparation before starting.',
  'hiring.interview.account-unavailable':
    'Link this interviewer to an active organization account before sharing.',
  'hiring.interview.context-invalid': 'Keep shared interview context within 128,000 characters.',
  'hiring.interview.preparation-required':
    'Save interview preparation with at least one section before starting.',
  'hiring.interview.participant-invalid': 'Select a participant from this saved interview plan.',
  'hiring.interview.notes-invalid': 'Check evidence references and note lengths before saving.',

  'hiring.screening.invalid': 'Check the screening decision and try again.',
  'hiring.screening.reason-required': 'A reason is required for rejection or reconsideration.',

  'hiring.preparation.invalid':
    'Review section assignments and selected material against the current blueprint.',
  'hiring.preparation.participant-unavailable':
    'Choose an available interviewer from this Opening’s pool.',
  'hiring.preparation.material-unavailable':
    'This material is unavailable for the selected person and section. Review qualifications, revisions or choose another item.',

  'text-formatting.input-invalid':
    'Enter text within the formatting input limit. Nothing was truncated.',
  'hiring.candidate.invalid': 'Check candidate profile values and field limits.',
  'hiring.candidate.not-found': 'This candidate is unavailable in the current organization.',
  'hiring.consideration.invalid': 'Check the supplied candidate context and field limits.',
  'hiring.consideration.not-found': 'This consideration is unavailable or you do not have access.',
  'hiring.brief.invalid': 'Check the brief findings, current criteria and source references.',

  'hiring.blueprint.invalid':
    'Check blueprint fields, section identities and positive minute budgets.',
  'hiring.blueprint.criterion-invalid':
    'Select assessment areas from this Opening’s included criteria.',
  'hiring.content.not-found': 'This interview content is unavailable.',
  'hiring.content.duplicate':
    'This repeats existing or excluded content. Refine the proposal to use a distinct assessment angle.',
  'hiring.content.invalid': 'Check the content fields, criterion references and field lengths.',
  'hiring.content.criteria-required': 'Select at least one assessment criterion.',
  'hiring.content.unpublished-source':
    'Publish the selected criterion revisions before publishing this content.',
  'hiring.content.level-invalid': 'Review level guidance against the selected rubric revisions.',

  'hiring.preparation.person-unavailable':
    'Choose an available person from this organization’s applied Personnel records.',
  'hiring.preparation.comment-invalid':
    'Review comments must contain no more than 8,000 characters.',
  'hiring.interviewer.pool-invalid': 'Choose unique organization members for this pool.',
  'hiring.interviewer.expertise-invalid':
    'Check the selected criteria, unique technology labels and expertise notes.',
  'hiring.interviewer.member-unavailable':
    'This member is unavailable or inactive. Refresh the member selection.',
  'hiring.interviewer.criterion-unavailable':
    'A selected criterion is unavailable in this organization. Refresh the selection.',

  'hiring.opening.invalid': 'Check the opening fields and selected requirements.',
  'hiring.opening.not-found': 'This opening could not be found.',

  'hiring.opening-type.not-found': 'This opening type or revision is unavailable.',
  'hiring.opening-type.invalid':
    'Keep the name within 200 characters, description within 8,000, background notes within 16,000 and scope within 100 criteria.',
  'hiring.opening-type.references':
    'Choose each criterion once, using an available revision from this organization.',
  'hiring.opening-type.incomplete':
    'Add a name, description and at least one criterion before publishing.',
  'hiring.opening-type.dependencies':
    'Publish all selected criterion revisions before publishing this opening type.',

  'organization.availability.reason-required': 'Enter a reason of up to 500 characters.',
  'organization.availability.stale':
    'This organization’s availability changed since you opened it. Reload before trying again.',
  'allowance-conflict': 'This allowance changed since you opened it. Reload before trying again.',
  'invalid-allowance': 'Check the allowance values and provide a reason.',
  'hiring.scale.invalid': 'Use 2–10 levels with distinct keys and nonempty labels.',
  'hiring.criterion.too-long': 'Some criterion content exceeds the supported length.',
  'hiring.criterion.incomplete':
    'Add a name, description and a description for every level before publishing.',
  'hiring.criterion.not-found': 'This criterion or conversation is unavailable.',
  'hiring.assistance.instruction-invalid': 'Enter instructions and select a valid change scope.',
  'hiring.assistance.input-too-long':
    'The combined draft, background notes and instructions exceed the 128K estimated-token input limit. Shorten the input and try again; your message has been kept.',
  'hiring.assistance.conversation-full':
    'Start a new conversation to continue drafting with the current saved content.',
  'collection.page.invalid': 'Choose a valid page and a page size between 1 and 100.',
  'collection.sort.invalid': 'This sort is not supported.',
  'collection.filter.invalid': 'This filter is not supported.',
  'collection.search.too-long': 'Search text must be 200 characters or fewer.',
  'inference.unavailable': 'AI assistance is not configured. Manual editing remains available.',
  'inference.failed':
    'The assistant could not complete this request. Your saved draft is unchanged.',
  'inference.allowance-unconfigured':
    'AI allowance is not configured or has been disabled. Contact your administrator.',
  'inference.installation-call-limit':
    'The installation’s monthly AI request allowance has been reached. Contact support.',
  'inference.installation-token-limit':
    'The installation has insufficient AI allowance for this request. Contact support.',
  'inference.organization-call-limit':
    'Your organization’s monthly AI request allowance has been reached. Contact your administrator.',
  'inference.organization-token-limit':
    'Your organization has insufficient AI allowance for this request. Contact your administrator.',
  'inference.input-too-large':
    'The AI working context is too large. Start a new conversation or reduce the source material.',
  'inference.reservation-invalid': 'The AI request could not be admitted. Please try again.',
  'inference.concurrent-request-limit':
    'AI assistance is busy. Try again when another request finishes. This request did not reserve credits.',
  'hiring.opening.code-invalid':
    'Use an Opening code of at most 100 characters without line breaks.',
  'hiring.opening.code-in-use':
    'This code’s URL alias is already reserved for another Opening in this organization.',

  'role.invalid':
    'Enter a role name of up to 100 characters and select known business permissions.',
  'role.assignment-unavailable': 'Only active members can be assigned to an active role.',
  'personnel.hr.member-unavailable': 'Choose an active member of this organization.',

  'personnel.account.already-linked':
    'This account is already linked to another person in this organization.',
  'personnel.account.unlink-first': 'Unlink the current account before linking another one.',
  'personnel.account.member-unavailable': 'Choose a current active member of this organization.',
  'personnel.account.reason-required': 'Enter an unlink reason of 1–500 characters.',
  'access.denied': 'You do not have access to this organization or operation.',
  'identity.unresolved': 'Your account could not be resolved.',
  'organization.structure.kind-invalid': 'Choose a department, business unit, or location.',
  'organization.structure.name-invalid': 'Use a name of 1 to 120 characters.',
  'organization.structure.name-in-use': 'An active definition of this type already uses that name.',
  'organization.structure.parent-invalid': 'Choose an active organizational unit as the parent.',
  'organization.structure.parent-cycle':
    'A unit cannot be its own ancestor. Choose a different parent.',
  'organization.structure.active-definition-required':
    'Choose an active definition in this organization.',
  'organization.structure.has-active-children':
    'Move or archive this unit’s active child units first.',
  'organization.structure.has-unit-leads':
    'End current lead assignments and cancel scheduled ones before archiving this unit.',
  'organization.structure.has-project-ownership':
    'Reassign the customer accounts and projects owned by this department before archiving it.',
  'organization.structure.has-personnel-affiliations':
    'Ask someone with Personnel affiliation permissions to end or reassign current affiliations and resolve scheduled ones before archiving this definition.',
  'personnel.checklist.not-found': 'This checklist record is unavailable.',
  'personnel.checklist.preset-invalid':
    'Enter a name and valid activities with working-day offsets from −90 to 90.',
  'personnel.checklist-assistant.instruction-invalid': 'Enter between 1 and 4,000 characters.',
  'personnel.checklist-assistant.turn-limit': 'Start fresh to continue drafting.',
  'personnel.checklist.activities-invalid':
    'Enter a title, completion type, and due date for each activity.',
  'personnel.checklist.assignees-required': 'Assign every activity before starting the checklist.',
  'personnel.checklist.assignee-unavailable':
    'Choose active organization members for the activities.',
  'personnel.checklist.incomplete': 'Complete all activities before closing the checklist.',
  'personnel.checklist.reason-required': 'Enter a reason for cancelling the checklist.',
  'personnel.checklist.external-required':
    'This activity completes from a recorded manager assignment.',
  'personnel.offboarding.employment-required':
    'Record the last day of employment before preparing offboarding.',
  'personnel.checklist.employment-required': 'Select the current confirmed employment period.',
  'personnel.checklist.deadline-invalid':
    'The calculated deadline is outside the supported date range.',
  'personnel.reporting-line.dates-invalid': 'Enter a valid first day and last day.',
  'personnel.reporting-line.recorded-person-required':
    'Apply the profile before assigning a direct manager.',
  'personnel.reporting-line.manager-required':
    'Choose a recorded Personnel profile in this organization.',
  'personnel.reporting-line.self': 'A person cannot report to themselves.',
  'personnel.reporting-line.overlap': 'Choose dates before the next manager assignment starts.',
  'personnel.reporting-line.same-manager':
    'This manager is already assigned for the selected start date.',
  'personnel.reporting-line.cycle':
    'These dates would create a circular management chain. Choose a different manager or date range.',
  'personnel.reporting-line.period-required':
    'This manager assignment is no longer available for changes.',
  'personnel.reporting-line.end-invalid':
    'Choose a different last day within the current reporting period.',
  'personnel.reporting-line.cancel-invalid':
    'Only a manager assignment starting today or later can be cancelled.',
  'personnel.reporting-line.cancel-dependent': 'Cancel the later handover first.',
  'personnel.affiliation.definition-required':
    'Choose an active unit or work location in this organization.',
  'personnel.affiliation.recorded-person-required':
    'Apply the Personnel profile before recording affiliations.',
  'personnel.affiliation.dates-invalid': 'Choose a first day and a last day on or after it.',
  'personnel.affiliation.overlap': 'This period overlaps another affiliation of the same kind.',
  'personnel.affiliation.same-definition':
    'This person already has this affiliation on the first day.',
  'personnel.affiliation.period-required': 'Choose an existing affiliation period for this person.',
  'personnel.affiliation.end-invalid': 'Choose a new last day within the current affiliation.',
  'personnel.affiliation.cancel-invalid':
    'Only affiliations that start today or later can be cancelled.',
  'personnel.affiliation.cancel-dependent':
    'Cancel the later transfer before cancelling this period.',
  'organization.structure.lead-unit-required': 'Choose an active department or business unit.',
  'organization.structure.lead-person-required': 'Choose an eligible recorded Personnel profile.',
  'organization.structure.lead-assignment-required':
    'Choose an existing lead assignment for this unit.',
  'organization.structure.lead-dates-invalid':
    'Choose a first day on or after today and a last day on or after the first day.',
  'organization.structure.lead-title-invalid': 'Use a lead title of up to 100 characters.',
  'organization.structure.lead-overlap':
    'These dates overlap a lead assignment. Choose a different date range.',
  'organization.structure.lead-end-invalid': 'Choose a new last day within the current assignment.',
  'organization.structure.lead-cancel-invalid':
    'Only assignments that start today or later can be cancelled.',
  'organization.structure.lead-cancel-dependent':
    'Cancel the later handover before cancelling this assignment.',
  'organization.slug.unavailable': 'This organization address is already in use. Choose another.',
  'record.conflict': 'This record changed. Refresh before trying again.',
  'request.invalid': 'The request payload is invalid.',
  'request.csrf': 'Refresh this page before trying again.',
  'operation.failed': 'The operation could not be completed.',
  'personnel.probation.not-found': 'This probation record is unavailable.',
  'personnel.probation.plan-invalid': 'Check the expectations, dates, assessment scope and stages.',
  'personnel.probation.preset-invalid': 'Enter a preset name and a duration from 1 to 730 days.',
  'personnel.probation.date-invalid': 'Enter a valid probation date.',
  'personnel.probation.employment-required':
    'This employee has recorded employment. Use the start date from their open employment period.',
  'personnel.probation.employment-invalid':
    'The employment period changed or is closed. Check the employee’s Employment tab or reopen the current confirmed-hire handoff.',
  'personnel.probation.evidence-invalid': 'Enter a valid HTTP or HTTPS evidence link.',
  'personnel.probation.profile-empty': 'The published profile has no skill requirements.',
  'personnel.probation.employee-link-required':
    'Link the employee’s active account before preparing the self-assessment.',
  'personnel.probation.mentor-required': 'Choose a mentor for the configured assessment stages.',
  'personnel.probation.member-unavailable': 'Choose an active member other than the employee.',
  'personnel.probation.contribution-invalid': 'Enter a comment or an evidence link.',
  'personnel.probation.reason-required': 'Enter a shared reason of up to 2,000 characters.',
  'personnel.probation.extension-invalid': 'Choose a date after the current probation end date.',
  'personnel.probation.outcome-required': 'Choose an outcome and enter your shared decision note.',
  'personnel.probation.approved-review-required':
    'Approve the linked Growth review before recording the Personnel outcome.',
  'personnel.person.not-found': 'This person record is unavailable.',
  'personnel.absence.not-found': 'This absence or action is unavailable.',
  'personnel.absence.description-too-long': 'Enter a description of up to 1,000 characters.',
  'personnel.absence.period-invalid':
    'Enter valid dates. An hourly absence must be on one date and between 0 and 24 hours.',
  'personnel.absence.availability-month-invalid': 'Choose a calendar month.',
  'personnel.absence.approvers-invalid': 'Choose at least one eligible leave approver.',
  'personnel.absence.coverer-invalid': 'Choose another active covering colleague.',
  'personnel.absence.decision-description-too-long':
    'Enter a decision note of up to 1,000 characters.',
  'personnel.absence.rejection-description-required': 'Enter a reason for rejecting this leave.',
  'personnel.absence.decision-invalid': 'Choose a valid decision.',
  'membership.authority-member-inactive':
    'Choose an active member to change administrative authority.',
  'membership.last-technical-administrator':
    'Keep an active technical administrator without a scheduled suspension. Grant technical administration to another member first.',
  'membership.last-business-grant-administrator':
    'Keep an active business grant administrator without a scheduled suspension. Grant business permission grant authority to another member first.',
  'membership.readmission-reason-invalid': 'Enter a reason for readmission, up to 500 characters.',
  'invitation.superseded':
    'This invitation predates a later access decision. Open the organization from your account or contact its administrator.',
  'membership.suspension-in-future': 'Choose a cutoff in the future.',
  'membership.suspension-local-time-invalid':
    'This local time is unavailable or occurs twice because the clocks change. Choose a different time.',
  'membership.suspension-time-zone-changed':
    'The organization time zone changed. Check the time zone and review the cutoff before saving.',
  'organization.name.invalid': 'Enter an organization name of 1–200 characters.',
  'organization.working-calendar.time-zone-invalid':
    'Enter a valid time zone, such as Europe/Kyiv.',
  'organization.working-calendar.working-days-invalid': 'Select at least one working day.',
  'organization.working-calendar.holidays-invalid':
    'Enter each holiday date once for the organization or selected location.',
  'organization.working-calendar.holiday-location-invalid':
    'Choose a work location from this organization for each location holiday.',
  'organization.working-calendar.holiday-name-invalid':
    'Use a holiday name of 200 characters or fewer.',
  'organization.working-calendar.observed-date-invalid':
    'An observed date must be an unused working day after a holiday that falls on a regular day off.',
  'organization.working-calendar.holiday-limit':
    'This calendar has more holidays than the organization can keep across the shared list and all locations. Remove holidays you no longer need, then save again.',
  'organization.working-calendar.list-holiday-limit':
    'The shared holidays or one location have more holidays than a single list can keep. Remove holidays you no longer need from that list, then save again.',
  'organization.slug.invalid':
    'Use 1–63 lowercase letters, numbers and single hyphens for the organization address. New, create and settings are reserved.',
  'identity.unsupported': 'The external identity is not supported.',
  'permission.invalid': 'Choose an available business permission and refresh its current version.',
  'permission.member-inactive': 'New permissions require an active membership.',
  'invitation.email.invalid': 'Enter a valid recipient email address.',
  'invitation.already-open':
    'An open invitation already exists for this address. Revoke it before creating another.',
  'invitation.accepted':
    'An accepted invitation cannot be revoked. Manage the membership separately.',
  'invitation.closed':
    'This invitation is no longer open. Ask an organization administrator for a new invitation.',
  'invitation.member-suspended':
    'Your membership is suspended. An invitation cannot restore it; contact an organization administrator.',
  'personnel.profile.name-required': 'Enter a display name before applying the profile.',
  'personnel.profile.email-invalid': 'Enter a valid contact email or leave it empty.',
  'personnel.profile.too-long':
    'Keep the name within 200 characters and the email within 254 characters.',
  'projects.resource.not-found':
    'This project, customer account or Personnel record could not be found.',
  'projects.customer-account.name-invalid':
    'Enter a customer account name of up to 200 characters.',
  'projects.ownership.department-unavailable': 'Choose an active department or Organization.',
  'projects.ownership.conflict':
    'The owner changed while you were editing. Reopen the editor to view the current owner.',
  'projects.experts.search-invalid': 'Enter at least two characters to search for experts.',
  'projects.experts.title-invalid': 'Enter a request title of up to 200 characters.',
  'projects.experts.description-invalid': 'Describe the work in up to 2,000 characters.',
  'projects.experts.audience-invalid': 'Choose who can see the opportunity.',
  'projects.experts.interest-deadline-invalid':
    'Enter an interest deadline from today through the end date.',
  'projects.experts.interest-note-invalid': 'The interest note can be up to 1,000 characters.',
  'projects.experts.people-required': 'Select at least one expert to invite.',
  'projects.experts.person-unavailable': 'One of the selected experts is no longer available.',
  'projects.experts.effort-invalid':
    'Enter a positive number of hours and choose total or per week.',
  'projects.experts.decision-invalid': 'Choose whether to accept or decline this invitation.',
  'projects.project.name-conflict':
    'Someone changed the project name. Reopen the editor and try again.',
  'projects.project.name-invalid': 'Enter a project name of up to 200 characters.',
  'projects.team.name-invalid': 'Enter a team name of up to 200 characters.',
  'projects.article.name-invalid': 'Enter reporting article names of up to 200 characters.',
  'projects.article.duplicate-name': 'Enter each reporting article name only once.',
  'projects.article.conflict':
    'Reporting articles changed. Reopen the editor to use the latest names.',
  'projects.reviewer.conflict':
    'The reviewer configuration changed. Reopen the editor to use the current settings.',
  'projects.reviewer.primary-required': 'Set a primary reviewer before adding a substitute.',
  'projects.reviewer.duplicate': 'Choose a different person as substitute reviewer.',
  'projects.assignment.responsibility-invalid': 'Enter a responsibility of up to 200 characters.',
  'projects.assignment.date-range-invalid': 'The end date must be on or after the start date.',
  'projects.assignment.already-ended': 'An end date has already been recorded for this assignment.',
  'projects.team.assignment-selection-invalid': 'Select between 1 and 200 distinct team members.',
  'projects.project.ended': 'This project has ended.',
  'projects.project.end-date-invalid': 'Enter a valid project end date.',
  'projects.project.end-before-assignment':
    'Choose a date on or after the start of every affected assignment.',
  'projects.project.cancellation-reason-invalid':
    'Enter a cancellation reason of up to 500 characters.',
  'projects.project.ending-conflict':
    'The project or its assignments changed. Review the assignment endings again.',
  'projects.customer-account.closed': 'This customer account is closed.',
  'projects.customer-account.active-projects':
    'Resolve all active projects before closing this account.',
  'projects.assignment-request.date-invalid': 'Enter a valid work date.',
  'projects.assignment-request.description-invalid': 'Describe the work in up to 500 characters.',
  'projects.assignment-request.reason-invalid': 'Enter a reason of up to 500 characters.',
  'projects.assignment-request.already-pending':
    'You already have a pending assignment request for this work date.',
  'projects.assignment-request.date-out-of-range':
    'Choose a work date in an open reporting month that is not too far ahead.',
  'projects.assignment-request.too-many-pending':
    'You have too many pending assignment requests. Wait for decisions or withdraw one first.',
  'projects.assignment-request.conflict':
    'This request was already decided. Refresh the list to see its current state.',
  'time-reporting.coverage.period-invalid': 'Choose a reporting week or month.',
  'time-reporting.coverage.issue-invalid': 'Choose an approval oversight filter.',
  'time-reporting.assistant.conflict':
    'The conversation or project assignments changed. Review the latest details and try again.',
  'time-reporting.assistant.instruction-invalid':
    'Enter work notes or feedback of up to 12,000 characters.',
  'time-reporting.assistant.turn-limit': 'Start a new conversation to continue drafting.',
  'time-reporting.assistant.selection-invalid': 'Select one or more available suggestions.',
  'time-reporting.overtime.not-found': 'This overtime request is no longer in your approval queue.',
  'time-reporting.overtime.conflict':
    'Overtime changed while you were working. Reload the latest details and try again.',
  'time-reporting.overtime.request-invalid': 'Start a new overtime request.',
  'time-reporting.overtime.planned-date-invalid':
    'Choose today or a future date for planned overtime.',
  'time-reporting.overtime.planned-project-ineligible':
    'Choose a project you are assigned to on the planned date.',
  'time-reporting.overtime.advance-ineligible':
    'Choose an approved advance request for this project and date with enough hours remaining.',
  'time-reporting.overtime.entry-ineligible':
    'Choose a submitted work entry with available actual overtime hours.',
  'time-reporting.overtime.hours-invalid':
    'Enter a valid amount within the available overtime hours.',
  'time-reporting.overtime.approver-required':
    'This project needs an available overtime approver before you can request overtime.',
  'time-reporting.overtime.decision-invalid':
    'Choose an overtime decision and give a reason for refusal.',
  'time-reporting.overtime.note-invalid': 'Use 2,000 characters or fewer.',
  'projects.overtime-approver.conflict':
    'The overtime approver changed. Reload the project and try again.',
  'time-reporting.settings.deadlines-invalid':
    'Enter valid reporting deadline days and cutoff times.',
  'time-reporting.settings.conflict':
    'These settings changed while you were editing. Reload to continue.',
  'time-reporting.settings.targets-invalid':
    'Enter a weekly target between 0 and 168 hours for each selected person.',
  'time-reporting.settings.mappings-invalid':
    'Choose an internal project and one of its reporting articles for each mapped category.',
  'time-reporting.month.invalid': 'Choose a valid reporting month.',
  'time-reporting.month.closed': 'This reporting month is closed. Its entries are read-only.',
  'time-reporting.month.not-ready':
    'Reporting changed before closure. Review the latest totals and decisions.',
  'time-reporting.person.not-found': 'This person is no longer available for reporting.',
  'time-reporting.linked-person-required':
    'Ask your organization administrator to link your account to your Personnel profile.',
  'time-reporting.entry.not-found': 'This time entry is no longer available.',
  'time-reporting.entry.conflict':
    'This time entry has changed. Reopen it to use its latest version.',
  'time-reporting.entry.attribution-ineligible':
    'Choose a project you were assigned to on this work date and one of its reporting articles.',
  'time-reporting.entry.reviewer-required':
    'Ask the project manager to set a time-report reviewer before submitting this entry.',
  'time-reporting.entry.selection-invalid': 'Select one or more available time entries.',
  'time-reporting.entry.work-date-invalid': 'Choose a work date in this reporting month.',
  'time-reporting.entry.return-reason-invalid': 'Enter a return reason of up to 2,000 characters.',
  'time-reporting.entry.clarification-unavailable': 'Add a clarification after work is returned.',
  'time-reporting.entry.clarification-invalid': 'Enter a clarification of up to 2,000 characters.',
  'time-reporting.entry.work-note-unavailable':
    'Add a work note before first submitting the entry. Use a clarification for returned work.',
  'time-reporting.entry.work-note-invalid': 'Enter a work note of up to 500 characters.',
  'time-reporting.entry.future-work-provisional':
    'Mark future work as provisional before submitting it.',
  'time-reporting.entry.hours-invalid':
    'Enter between 0.01 and 24 hours, with up to two decimal places.',
  'time-reporting.adjustment.hours-invalid':
    'Enter a nonzero amount up to 24 hours, with up to two decimal places.',
  'time-reporting.adjustment.corrected-hours-invalid':
    'The original entry plus its adjustments must total between 0 and 24 hours.',
  'time-reporting.adjustment.reason-invalid':
    'Enter a correction reason of up to 2,000 characters.',
  'time-reporting.adjustment.month-invalid':
    'Choose a later open reporting month for work in a closed month.',
  'time-reporting.adjustment.original-invalid': 'Choose an original approved time entry.',
  'time-reporting.adjustment.in-progress':
    'This entry already has an adjustment in progress. Open that adjustment to continue.',
  'time-reporting.adjustment.already-approved':
    'This adjustment has taken effect. Submit another adjustment against the original entry.',
  'time-reporting.reallocation.same-attribution':
    'Choose a different project or reporting article.',
  'time-reporting.reallocation.hours-invalid': 'Enter a positive number of hours to move.',
  'time-reporting.absence-adjustment.mapping-required':
    'Choose a reporting project and article for this absence in Time reporting settings, then try again.',
  'request.failed': 'We could not complete this request. Please try again.',
} as const;
