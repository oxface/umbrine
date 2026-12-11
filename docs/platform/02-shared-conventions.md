# Shared interaction and service conventions

## Everyday interaction

Start with desktop-first responsive web applications. Basic viewing, requests and approvals should remain usable on phones; a native mobile application is outside the initial scope. Shared UI should support keyboard navigation, clear labels, visible focus and understandable validation.

## Contextual people selection

People pickers should make relevant business connections visible, rather than require browsing
the entire organization. The owning business flow supplies eligible candidates, relationship labels
and contextual suggestions. Examples include an employee's assigned HR, their mentor and the
responsible managers of projects relevant to a requested absence. Show why a person is connected;
permission-role membership and a personal business relationship are different facts.

Support searching the eligible set and optionally narrowing it by configured authorization roles
or existing connections to the caller. Role labels are editable organization data, not hardcoded
workflow rules. Filtering must not broaden eligibility or grant access. Changing a filter clears a
pending selection so a hidden previous choice cannot be submitted inadvertently.

Relevant suggestions appear first with their reason, while allowed alternatives remain searchable.
Suggestions do not automatically select people or make them required approvers. The owning
module enforces permissions, active membership, scope and its business eligibility rules again
when accepting a save/submit command. Relationship hints and role badges never establish
identity for Personnel/account linking.

[Absence](../personnel/02-absence.md#absence-requests-and-coverage) owns leave approver/cover
eligibility; [Projects](../projects/02-behavior.md#team-and-individual-participation) owns project
responsibilities; [Personnel](../personnel/02-people-and-relationships.md#hr-responsibility) owns
employee-specific HR responsibility. Future workflows reuse this presentation convention without
moving those rules into the shared UI or a universal people-selection policy engine.

## Drafts and validation

Use a draft state for most business objects, allowing incomplete business content to be saved with warnings. Apply hard business validation at explicit transitions such as submit, approve or publish, according to the owning feature's rules. Authorization, organization boundaries and permission to edit the current record still apply to draft saves.

Protect unfinished work with resumable drafts and autosave. Saving a draft, including through autosave, is separate from submission, approval and publication of an official result. Detect concurrent-edit conflicts and preserve the user's input rather than silently overwriting work. Live collaborative editing is deferred. Exceptions to draft support and each object's transition rules belong to its business design; [autosave mechanics](../architecture/03-ui-and-calendar.md#drafts-and-concurrency) are technical direction.

## Independent assessment contributions

When several assessors participate in Growth or Hiring, those whose contributions are collected together prepare their own assessments independently. Each contribution represents its author's judgment, including any explicit adoption of permitted prior findings. An assessor may leave a skill or Hiring assessment criterion unassessed when unable to judge it, with or without a comment. Unassessed is distinct from a low rating or negative judgment.

For workflows using a contribution collection, until that collection closes, another assessor's results within that collection remain hidden, including ratings, comments, assessment narratives and recommendations. Submitting one's own contribution does not reveal peers' results. The identities of assigned assessors may be visible to participants allowed to see the assessment roster.

The owning workflow defines the collection boundary. Growth uses [ordered assessment stages](../growth/02-reviews.md#assessment-stages): results remain hidden within a stage until it closes, and authorized later assessors can use completed earlier-stage results. The planned internal [Hiring collection/approver workflow](../hiring/02-assessment.md#independent-contributions-and-decision-review) retains an assessment-wide collection boundary before the approver reviews the individual results.

The standalone [Hiring publication flow](../hiring/02-assessment.md#publication-and-external-handoff) is an explicit exception: publication immediately shares the adopted result with admitted interview participants, while preparation and working drafts remain private. It does not wait for every participant to publish. This supports handoff to an external recruitment system without changing Growth stage isolation or the planned internal Hiring collection/approver workflow.

Summaries, notifications and AI assistance must respect the same collection/stage visibility boundary. Preserve each original contribution and its author separately from later decision comments or consolidated results. Closing collection does not grant access to someone who otherwise lacks permission to see the results.

[Growth consolidation](../growth/02-reviews.md#contributions-consolidation-and-approval) defines its combined review and business approval. [Hiring decision review](../hiring/02-assessment.md#independent-contributions-and-decision-review) keeps the individual results for an approver to review, comment on and decide from. These common rules do not require a multi-assessor panel for every mentoring objective or establish shared Growth/Hiring definitions or backend packaging.

An authorized coordinator may explicitly excuse a missing contribution, record the reason and close collection if no required assessment responsibility remains unfulfilled. Excusing nonresponse cannot substitute for feedback from a still-required participant. A responsibility that remains required must be reassigned or completed. Record nonresponse separately from an assessor submitting a contribution with items marked unassessed.

The owning workflows define their automatic collection-close triggers and next steps: [Growth stages](../growth/02-reviews.md#assessment-stages) and [Hiring decision review](../hiring/02-assessment.md#independent-contributions-and-decision-review). Detailed coordinator permissions remain workflow-specific design.

## Language

Start with an English UI prepared for later localization. Authored business content retains its own language rather than being automatically translated with the UI. [Technical localization conventions](../architecture/03-ui-and-calendar.md#language-contracts) cover backend codes, labels and email-template exceptions.

## Dates, business time and calendars

Moments such as submissions and approvals are displayed in the user's system time zone by default. Date-only values, such as leave dates and calendar-based assignment boundaries, retain their calendar date for every viewer. Business deadlines use one authoritative named time zone per organization; narrower overrides are deferred.

The personal availability calendar shows recorded absences alongside applicable working days and holidays. Distinguish pending requests from approved absence and restrict visibility of sensitive absence reasons.

Organization administrators maintain a shared working week and can record holidays for everyone or for a work location. The shared working week, holidays and time zone govern organization-wide deadlines. Personal calendars, full-day absence reporting, expected hours and checklist date offsets include location holidays. Use the employee's Personnel location affiliation on each date, including the observed date when a holiday specifies one. The organization calendar applies on dates without a work location. When both scopes mark the same day, the calendar counts it once and displays the shared holiday. Each calendar keeps a [bounded number of holidays](../organization/02-behavior.md#working-calendar).

Outlook/Microsoft 365 calendar integration is separate and deferred. It may later support publishing absence, reading free/busy or interview scheduling, but those are distinct scopes to choose when needed. Federated sign-in does not itself authorize access to customer mailbox calendars. A useful personal calendar in Umbrine must not depend on that integration.

Availability views belong in Employee Portal; [Personnel owns the underlying absence requests and records](../personnel/02-absence.md). [Technical date handling](../architecture/03-ui-and-calendar.md#date-and-time-contracts) covers representation and pending edge cases.

## Operational views

Each application owns the operational views its users need, including review progress, Hiring pipeline status, project participation and absence overviews. Their individual reports, filters and discovery needs belong to the application sweep rather than cross-cutting prioritization. No general report builder or shared cross-application search is selected at this stage. Authorization and source ownership still apply to summaries, counts and discovery results.

## Service expectations

Short planned maintenance interruptions are acceptable initially. Do not assume an organization-wide quiet night for a potentially global customer base. Organizations with hundreds of people are an initial sizing scenario, not a capacity or service-level guarantee. Backups and a tested recovery procedure should cover business data and attachments. Ordinary manual work should remain usable when inference or email delivery is temporarily unavailable, with pending/failed operations visible.

Deployment interruptions should reduce as the product matures. Capability-scoped maintenance is possible where dependencies permit; [operations design](../architecture/03-operations.md) covers shared deployment, migrations and worker compatibility. No zero-downtime guarantee is selected.

Customer-authorized private-content support and operator attribution are specified in [Operator behavior](../operator/02-behavior.md#customer-support). Recovery targets, maintenance scheduling and detailed support/deployment procedures remain open.

## Business audit

Auditability and full business history are cross-cutting priorities for all business objects and processes. Preserve attributable history of their creation, business changes and decisions so authorized readers can understand who did what, when, which record state applied and the reason where applicable. Updating the current record must preserve its prior business history.

History and audit views respect source permissions and any narrower restrictions on sensitive details. Exact event coverage, retained detail, disclosure, retention and removal need explicit module design under the [shared history/removal rules](02-data-and-content.md#historical-definitions-and-removal).

Business audit is independent of diagnostics and of whether an aggregate uses event sourcing. [Audit reuse and open work](../architecture/03-inference-and-data.md#business-audit) records the existing library inspection and implementation-time work; it is not an additional pre-development research gate.
