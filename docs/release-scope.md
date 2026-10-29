# Functional release scope

**Status: v1 feature selection completed on 21 October 2026; bounded normal-path acceptance passes completed on 22 October.** The release-inclusion baseline was agreed on 18 October and priorities revised on 20 October. The selected foundation, Hiring, Growth and supporting operations are recorded below. Focused business design, exhaustive exception criteria and implementation validation remain outstanding. The owning application documents define behavior; this page tracks release coverage and links the [acceptance map](#business-acceptance-map).

Operator-managed organization activation/suspension and **persisted inference allowance policy**
are prerequisites before production deployment. The workforce portal now manages persisted limits with audit; remaining activation/request/support workflows are still required; see [the Operator release prerequisite](operator/02-behavior.md#production-prerequisite-organization-and-inference-administration).

The [first workforce administration increment](operator/03-first-administration-slice.md) now supplies
separate staff identity, safe organization lookup and audited allowance administration before
further Hiring expansion. Activation/suspension remains a later increment; an allowance-request workflow is optional future scope. Current
criterion UI acceptance by the founder remains pending; automated checks are not manual sign-off.

## Existing decisions

- Deployment waits for most real-life administration flows and at least a couple of other useful business flows, under the [product delivery boundary](product.md#delivery-context).
- The [selected Growth immediate-use goals](growth/02-first-use-scope.md) are the employee–mentor loop, an end-to-end performance review and probation. Their required supporting setup and proposed simulation are recorded separately from the full release scope. The current priority sequence below also includes Hiring.
- [Minimal people and projects capabilities](product.md#purpose-and-priorities) should come early; broader staffing and personnel allocation can follow later.
- Shared-template/library work and the [existing research prerequisites](architecture/research/03-research-status.md) continue separately from this functional discussion.

## V1 priorities and scope definition

On 20 October 2026, the founder prioritized workflows they already use or can exercise with their own data. This supersedes Hiring's earlier first-release deferral and Growth's earlier position as the first overall design focus.

| Priority | Area | Required direction | Remaining focused design |
| --- | --- | --- | --- |
| 1 | Platform, Organization and basic Personnel | Provide the [supporting foundation](#foundation-for-the-first-useful-workflows), including self-registration and organization creation. | Detailed admission/account-linking, permissions and workflow setup. |
| 2 | Company-side Hiring | Provide the agreed [AI-assisted interviewer/team loop, reusable library, Opening pipeline, Personnel handoff and targeted Folio content transfer](hiring/02-v1-scope.md). | Detailed content mapping/import tooling, participant/preset, pipeline-change and handoff field/linking rules. |
| 3 | Growth and Employee Portal | Provide the agreed [development/review/probation scope and supporting setup](growth/02-first-use-scope.md#v1-feature-boundary), with AI assistance from the outset. | Detailed configuration, eligibility/permissions, source/change handling and acceptance criteria. |

Each initial foundation is scoped to the support needed by the next workflow. The agreed administration, Time Reporting, Handbook, import and Operator coverage below is also required for the first deployed release. Detailed behavior and sequencing remain focused design.

The founder has an upcoming performance review and, as reported on 20 October, their mentee's review is a little over one month away. Those are concrete opportunities to exercise Growth with real data. Keep the Hiring scope bounded around useful work while preserving these Growth validation opportunities; exact review dates and a delivery timetable have not been established here.

The linked scope pages distinguish required v1 behavior, retained deferrals and remaining focused design. Product behavior remains in the owning slice.

## Foundation for the first useful workflows

Self-registration and self-service creation of regular organizations are required for the first deployed release, confirmed on 21 October 2026. The [admission rules](platform/02-organizations-and-access.md#organizations-and-admission) govern registration, creator membership and invitation acceptance. Organization creation does not itself grant AI allowance; the [independent capability controls](platform/02-organizations-and-access.md#independent-capability-controls) continue to apply.

The supporting foundation for the first Hiring and Growth workflows selects already agreed behavior:

- [Organization administration](organization/02-behavior.md) establishes membership and capability configuration, with explicit grants for the relevant business responsibilities. [Operator](operator/02-behavior.md) supplies the independent availability and AI-funding controls.
- [Personnel records and trusted account linking](personnel/02-people-and-relationships.md#person-records-and-account-linking) support person-specific work. The explicit [successful-hire handoff](hiring/02-assessment.md#successful-hire-personnel-handoff) continues into normal [onboarding](personnel/02-onboarding-and-offboarding.md#onboarding), with HR preparation and account/admission work proceeding independently.
- [Personal assigned work](platform/02-personal-work.md), [drafts and business history](platform/02-shared-conventions.md), [permitted source material](platform/02-data-and-content.md) and the [shared manual/AI authoring workflow](platform/02-ai-assistance.md#one-authoring-workflow) support these business journeys from the outset.

The [working foundation acceptance criteria](platform/02-foundation-acceptance.md) exercise this scope, including the creator's agreed [separate business permission grant authority](platform/02-organizations-and-access.md#initial-business-permission-grants). Detailed permissions, setup and exception criteria require focused design. The broader administration and additional workflows below retain their first-deployed-release inclusion.

## Agreed core workflows

These are required first-release journeys. The linked scope and behavior documents record their selected boundaries and remaining focused design.

| Journey | Complete business outcome |
| --- | --- |
| [Company-side Hiring](hiring/02-v1-scope.md) | Prepare Opening/checklist and candidate context, use AI for interview preparation, capture notes/evidence and draft individual assessments/recommendations. Support multiple interviewers and independent feedback within configurable Opening stages, with explicit approver progression decisions once required feedback is submitted. Successful hires have an explicit create/link handoff to Personnel for normal onboarding. |
| [Employee–mentor development](growth/02-first-internal-journey.md) | Agree objective work and evidence, submit and revise completion claims, and retain the approver's acceptance or return and assessed findings. |
| [Performance review](growth/02-reviews.md) | Run HR preparation/initiation, assessment stages, consolidation and business approval/closure, releasing feedback and applying explicit skill-level confirmations in Personnel. |
| [Probation](personnel/02-probation.md) | Track the probation case and supporting Growth work, then record an authorized Personnel outcome, extension or cancellation. |

## Agreed administration coverage

All five journeys below are required for the first deployed release. This confirms their inclusion; detailed behavior questions remain in the owning documents.

| Area | Complete business journey |
| --- | --- |
| [Organization and access](organization/index.md) | Support self-registration and self-service organization creation, invite/admit members, configure capabilities, grant scoped business responsibilities and maintain [organizational-unit/location definitions](organization/02-behavior.md#organization-structure). |
| [People and structure](personnel/02-people-and-relationships.md) | Maintain Personnel records, trusted account links, company positions, unit affiliations/reporting lines and responsible HR. |
| [Onboarding and offboarding](personnel/02-onboarding-and-offboarding.md) | Prepare and run tailored checklists, track activity results and handovers, coordinate access changes, and close or cancel the process with history. |
| [Projects and customer accounts](projects/index.md) | Maintain accounts, projects, teams and dated participation; handle assignment requests and project/account endings. |
| [Absence](personnel/02-absence.md) | Request/coordinate planned leave, record sickness and maintain permitted absence changes and availability. |

## Agreed additional workflows

| Area | Complete business journey |
| --- | --- |
| [Time Reporting](time-reporting/index.md) | Report project/article work, receive automatically generated absence entries, handle reporting review and overtime decisions, reconcile provisional hours, close each person's ready month manually and apply later corrections with history. |
| [Handbook](employee/02-behavior.md#handbook) | Author and organize content in Organization, explicitly publish it and read the published Handbook in Employee Portal. |
| [Baseline imports](platform/02-data-and-content.md#import-and-onboarding) | Load people and organizational structure, projects/customer accounts and assignments, and Growth definitions including skills, rubrics and position requirements through the supported import formats. [Repeat imports](platform/02-data-and-content.md#repeat-imports-and-corrections) apply supported corrections to matched records while omitted rows leave existing data unchanged. |
| [Operator baseline](operator/02-behavior.md) | Administer organizations/demos, entitlement/rollout controls and AI allowance; inspect usage and operational failures; conduct customer-authorized, audited read-only support sessions. |
| [AI assistance](platform/02-ai-assistance.md#product-role) | Routine AI-assisted drafting of text and [structured business records with related items](platform/02-ai-assistance.md#structured-drafting), plus support for reviewing completion claims. Required workflows are listed below; detailed source handling and acceptance criteria remain focused design. |

## Required AI workflows

The assistance below is required for the first deployed release, under the shared AI context, human-adoption and source-permission rules. Hiring adds definition/content authoring, interview preparation with library selection and assessment drafting to the previously selected workflows. Every selected authoring feature uses [one workflow for manual content and AI-assisted drafting](platform/02-ai-assistance.md#one-authoring-workflow), including iterative prompts/notes, explicit application and the owning feature's normal business decision.

| Workflow | Assistance outcome |
| --- | --- |
| [Hiring definition authoring](hiring/02-v1-scope.md#definition-authoring-and-reuse) | Propose reusable criteria and rubrics from existing checklists in the same authoring workflow as complete manual entry, followed by explicit maintainer publication. |
| [Hiring interview content authoring](hiring/02-v1-scope.md#reusable-interview-content) | Draft and refine reusable questions/exercises with linked assessment criteria and interviewer guidance for review, application and publication. |
| [Hiring interview preparation](hiring/02-v1-scope.md#preparation-outputs) | Draft reusable interview plans and suggest library content based on Opening requirements, interviewer focus and available time; prepare candidate-specific briefs from permitted CV/notes against the Opening. Outputs require human review and adoption. |
| [Hiring assessment drafting](hiring/02-v1-scope.md#assessment-outputs) | Draft each interviewer's overall strengths/gaps/risks and recommendation summary plus rubric-based criterion findings with evidence, from selected notes and optional text transcripts. The interviewer reviews and adopts the draft. |
| [Roadmaps and objectives](growth/02-development.md#ai-assistance) | Propose objectives, activities and evidence expectations from development gaps. |
| [Assessment contributions](growth/02-reviews.md#ai-and-historical-inputs) | Draft employee self-assessments and assessor feedback from permitted records, evidence and current notes. |
| [Review consolidation](growth/02-reviews.md#ai-and-historical-inputs) | Draft the combined review from submitted feedback, with contributing sources and highlighted disagreements. |
| [Completion-claim review](growth/02-development.md#ai-assistance) | Compare submitted evidence with the objective's agreed requirements, highlight gaps or contradictions and suggest verification questions for the human approver. |
| [Review preparation](growth/02-reviews.md#ai-and-historical-inputs) | Help HR prepare performance reviews, including probation reviews: draft scope, participants and timing from organization defaults and permitted records, flag information to verify, and retain explicit HR initiation. |
| [Onboarding/offboarding preparation](personnel/02-onboarding-and-offboarding.md#ai-assisted-checklist-preparation) | Tailor an organization preset into a person's editable checklist for authorized HR review and explicit process start. |
| [Handbook content](organization/02-behavior.md#handbook-content) | Turn supplied policy notes into editable Handbook drafts for authorized review and explicit publication. |
| [Time-entry drafting](time-reporting/02-behavior.md#ai-assisted-time-entry-drafting) | Turn employee notes into editable proposed time entries for the employee to verify and explicitly submit. |

## Completion review and scope changes

A bounded business-path review completed on 18 October 2026 covered every journey included at that time and the eight selected AI workflows. It checked documented starts, responsible actors, successful outcomes and ordinary exception/return/cancellation paths, using shared drafting/refinement and manual fallback where applicable. Fresh-context checks found no material contradiction or missing core business outcome in that baseline.

A focused [Hiring v1 scope](hiring/02-v1-scope.md) and [business-example consistency check](hiring/02-v1-acceptance.md) completed on 21 October covered its selected authoring/library, AI-assisted interview/team loop, pipeline, Personnel handoff and targeted Folio transfer. The [supporting foundation](#foundation-for-the-first-useful-workflows) and [Growth scope](growth/02-first-use-scope.md#v1-feature-boundary) were consolidated from the agreed rules on the same date.

A fresh-context review of the remaining required administration and additional workflows found no further core feature-selection decision after the explicit deferral of exceptional reporting-month reopening. The existing tables and owning rules retain their inclusion and boundaries. The v1 selection pass is complete; focused business design, exhaustive exception criteria and implementation validation remain outstanding.

### Business acceptance map

The bounded normal-path passes below completed with fresh-context consistency checks on 22 October 2026. The remaining supporting cases followed settled rules without requiring another policy decision. These are expected outcomes for human, agent or automated acceptance checks. Selected foundation admission/invitation paths now have [implementation checks](architecture/implementation/03-invitations-implementation.md#verification-boundary); the broader business journeys remain unexecuted. Each owner retains its focused exceptions.

| Journey | Cases and authoritative navigation |
| --- | --- |
| Registration, admission, initial authority and availability | [FND: foundation](platform/02-foundation-acceptance.md) |
| Company-side Hiring | [HIR: library, interview, feedback, decisions and handoff](hiring/02-v1-acceptance.md) |
| Employee–mentor development | [DEV: roadmap and completion claims](growth/02-first-internal-journey.md#business-completion-walkthrough) |
| Performance review | [REV: staged assessment through approval/closure](growth/02-reviews.md#business-completion-walkthrough) |
| Probation | [PRB: Personnel case and supporting Growth review](personnel/02-probation.md#business-completion-walkthrough) |
| Personnel positions, responsible HR and affiliations/reporting | [PER: dated relationships, authority and history](personnel/02-people-and-relationships.md#business-acceptance-cases) |
| Onboarding | [ONB: independent preparation and explicit closure](personnel/02-onboarding-and-offboarding.md#onboarding-acceptance-cases) |
| Offboarding and return | [OFF/RET: handover, dates, access and retained identity](personnel/02-onboarding-and-offboarding.md#offboarding-acceptance-cases) |
| Accounts, projects, teams and assignments | [PRJ: participation and independent lifecycles](projects/02-behavior.md#business-acceptance-cases) |
| Planned leave and sickness | [ABS: approvals, coverage, cancellation and availability](personnel/02-absence.md#business-acceptance-cases) |
| Monthly reporting | [TIM: submission, overtime, closure and source/correction reconciliation](time-reporting/02-v1-acceptance.md) |
| Handbook | [HBK: manual/AI drafting, publication and readership](organization/02-behavior.md#handbook-acceptance-cases) |
| Baseline imports | [IMP: supported datasets, repeat corrections and provenance](platform/02-data-and-content.md#baseline-import-acceptance-cases) |
| Operator | [OPR: operational controls and authorized read-only support](operator/02-behavior.md#business-acceptance-cases) |

The [Organization administration walkthrough](organization/02-behavior.md#business-completion-walkthrough) connects the shared administration journeys. [Growth's shared example context](growth/02-first-use-scope.md#business-acceptance-examples) connects development, review and probation.

This review establishes documented business-path coverage. Focused rules and exception policies, detailed permissions, concrete AI source selection, exhaustive acceptance checks and implementation validation remain open in their owning documents through the [coverage map](coverage.md).

The selected workflows above remain required. Hiring plan/brief outputs and their [v1 context boundary](hiring/02-v1-scope.md#preparation-outputs) are selected; detailed source handling and further content choices remain under definition. Further AI use cases require their own scope decisions; discussing a product direction does not itself add a release requirement.

## Deferred from the first release

| Area | Deferred journey |
| --- | --- |
| [PIPs](personnel/02-performance-improvement.md) | Formal improvement cases, documented concerns/support, check-ins, employee responses and explicit human outcomes. |
| [Exceptional reporting-month reopening](time-reporting/02-behavior.md#closed-periods-and-later-adjustments) | Reopening an already closed reporting month. V1 retains later-open-period adjustments and linked reallocations, with actual work dates, required approvals and history. Deferral confirmed on 21 October 2026. |

Existing [deferred scope](product.md#expansion-opportunities) retains its status.
