# Hiring v1 scope

**Status: bounded v1 feature selection and business-example consistency check complete on 21 October 2026; focused design outstanding.** Hiring follows essential organization/people setup in the [overall priority sequence](../release-scope.md#v1-priorities-and-scope-definition).

## First useful interviewer loop

The first Hiring slice supports the founder's complete interviewer workflow, informed by their active Folio use. This is the first acceptance target for Hiring; the existing behavior documents own its business rules.

| Step | Required outcome | Owning rules |
| --- | --- | --- |
| Prepare Opening and candidate context | Prepare or use the Opening's assessment checklist/rubrics and the candidate context needed for the interview. | [Definitions and expectations](02-definitions.md), [candidate/Opening context](02-assessment.md#candidates-across-openings) |
| Prepare a reusable plan | Prepare and adopt ordered assessment/structural sections with overall/section budgets and participant-role handoffs, independently of candidates and named participants. Concrete library content selection belongs to candidate preparation. | [Library content and selection](02-definitions.md#questions-exercises-and-interviewer-guidance), [plans and briefs](02-assessment.md#reusable-plans-and-candidate-briefs), [shared drafting](../platform/02-ai-assistance.md#structured-drafting) |
| Prepare the candidate brief | AI drafts a candidate-specific brief from the CV and selected notes against the Opening, highlighting claims and gaps to verify. The interviewer reviews and adopts it. | [Plans and briefs](02-assessment.md#reusable-plans-and-candidate-briefs), [source permissions](../platform/02-ai-assistance.md#feature-context-and-decisions) |
| Conduct and capture | Record interview notes and supporting evidence in the Opening/candidate context. | [Interview workspace](02-assessment.md#people-and-interview-workspace) |
| Draft and assess | AI uses selected notes and optional text transcripts to draft an overall summary and criterion-by-criterion findings. The interviewer reviews and adopts the content, records their human judgments/recommendation and explicitly submits through the normal feedback process. | [Drafting inputs](02-assessment.md#assessment-drafting-inputs), [report content](02-assessment.md#assessment-report), [independent contributions](02-assessment.md#independent-contributions-and-decision-review) |
| Decide progression | Once all required feedback is submitted, the configured Hiring approver reviews the individual contributions, adds their own comment and records the progression decision. | [Decision review](02-assessment.md#independent-contributions-and-decision-review), [progression](02-assessment.md#pipeline-and-decisions) |
| Hand off a successful hire | An authorized person explicitly creates or links the Personnel record from reviewed candidate information, with onboarding continuing through the normal Personnel process. Hiring material retains its own access restrictions. | [Personnel handoff](02-assessment.md#successful-hire-personnel-handoff) |

Human judgments, supporting evidence and model suggestions retain their separate meaning and attribution. All selected AI-assisted authoring follows the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow): complete manual entry, AI drafting and iterative refinement can be combined on the same content, followed by explicit application and the normal business transition. The [shared AI rules](../platform/02-ai-assistance.md) govern context and conversation visibility.

## Preparation coordination follow-up

The [preparation review increment](03-opening-preparation-review-implementation.md) connects
Opening coordinator/reviewer assignments with the
[advisory review rules](02-assessment.md#opening-preparation-review). On 3 November 2026 the founder
confirmed a visible status rather than an interview-readiness gate. Recruiter/coordinator
preparation with AI and subject-expert review support company-side work alongside an external
recruiting system. This increment adds no candidate-facing UI, candidate progression, automatic
synchronization or new inference workflow. Founder manual acceptance remains pending.

The [human screening decision increment](03-candidates-and-briefs-implementation.md#human-screening-decision)
records proceed/reject outcomes for one Opening consideration beside its brief, with required
reasons and retained evidence. It does not implement the configurable pipeline or the later
assessment approver's decision described below.

## Team interviews and approver decisions

Support for multiple interviewers, independent feedback and the configured approver's commented progression decision is required for v1. A solo interviewer remains valid and may cover several assessment areas under the [expertise and coverage rules](02-assessment.md#interviewer-expertise-and-coverage). Each interviewer can use the required assessment-drafting assistance within their own permitted context; the [independent-feedback boundaries](02-assessment.md#independent-contributions-and-decision-review) also apply to AI.

The team acceptance target includes two interviewers assessing the same candidate. They prepare their contributions independently; the approver decides progression once all required feedback is submitted. Preserve individual contributions and recommendations alongside the approver's comment and decision. The [existing responsibility rules](02-assessment.md#pipeline-and-decisions) allow the same person to assess and approve when the Opening permits it; this scope does not mandate an additional person.

## Opening pipeline

V1 includes a simple configurable pipeline for each Opening, with named stages, assigned participants and explicit approver progression decisions under the [owning pipeline rules](02-assessment.md#pipeline-and-decisions). For example, an Opening can use screening → technical interview → final decision. Candidates progress independently, and assessment-based decisions retain the required-feedback prerequisite.

Interview booking can continue through existing calendar tools. This selects per-Opening configuration; detailed preset authoring, stage-change rules and participant coordination remain focused design.

## Successful-hire handoff

V1 includes the [explicit Personnel handoff](02-assessment.md#successful-hire-personnel-handoff) for successful hires: create or link the Personnel record using reviewed candidate information, then continue onboarding under Personnel's rules. Hiring notes and assessments retain their source permissions.

## Required AI workflows

The following assistance is required in the first usable Hiring slice, within the common authoring workflow:

- **Definition authoring:** propose reusable Hiring criteria and rubrics from existing checklists for maintainer review, editing, application and publication.
- **Interview content authoring:** draft and refine reusable questions/exercises and interviewer guidance within the ordinary authoring/publication workflow.
- **Interview preparation:** draft a reusable Opening-based interview plan, suggest suitable existing library content and prepare a separate candidate-specific brief.
- **Assessment drafting:** draft an evidence-backed individual report containing an overall summary and criterion-by-criterion findings, from selected notes and optional text transcripts.

These two preparation outputs were clarified on 21 October 2026. Detailed source handling remains to be scoped. This selection does not require every assisted-authoring operation found in Folio; its [implementation evidence](03-folio-integration.md#local-source-recheck-on-20-october-2026) informs those choices.

## Definition authoring and reuse

V1 includes manual and AI-assisted creation of reusable Hiring criteria and rubrics under the [definition-authoring rules](02-definitions.md#imports-and-assisted-authoring). A maintainer can start with an existing checklist, iterate with prompts and notes, edit the content and explicitly publish the reviewed definitions. Openings can reuse those definitions with their own explicit expectations.

This selects the common authoring workflow for criteria/rubrics. Existing Folio material enters through the targeted transfer below; detailed mapping and import formats remain focused design.

## Initial Folio transfer

V1 includes a targeted, reviewed transfer of reusable Hiring criteria/rubrics, questions/exercises and interview plans from Folio so the founder's existing content can support new Hiring work. Migration of historical candidate interviews and assessments is deferred beyond this initial transfer.

The transfer follows the [shared import/provenance rules](../platform/02-data-and-content.md#import-and-onboarding) and ordinary Hiring publication/adoption rules. Retain the meaning of the source content and its relevant requirement/revision context; source history is not presented as business actions performed in Umbrine. This selects the content scope rather than a general Folio migration product. Exact mappings, validation and transfer tooling remain focused design.

## Reusable interview content

V1 includes the [questions/exercises library and interviewer guidance](02-definitions.md#questions-exercises-and-interviewer-guidance), with the same manual/AI-assisted authoring workflow as definitions. Content links to its primary Hiring assessment criteria and can include keywords, red flags and follow-up probes for the interviewer.

Manual selection and reviewed AI suggestions based on the Opening are both supported when building a plan. Questions can have optional structured answer evidence and follow-up probes at several rubric levels under the [content rules](02-definitions.md#questions-exercises-and-interviewer-guidance). These guide preparation; candidate proficiency is assessed against the linked criteria using the relevant evidence, without a separate question-score scale.

## Preparation outputs

V1 requires both a reusable interview plan and a candidate brief under the [owning behavior rules](02-assessment.md#reusable-plans-and-candidate-briefs):

- **Plan/blueprint:** editable assessment areas, ordered sections, an overall interview budget, per-section budgets and participant responsibilities/handoffs based on the Opening. It is reusable independently of candidates and named interviewers; concrete content selection belongs to interview preparation.
- **Brief:** editable candidate-specific preparation relating the CV and selected notes to the Opening, including claims and gaps or uncertainty to verify.

The Opening remains the reference for the candidate brief. Using a selected interview plan as context for AI brief generation remains deferred beyond v1. This does not prevent interview preparation from using the blueprint: preparation selects concrete material for the actual candidate and participants, with estimated-duration and suitability warnings. The brief's evidence gaps and the blueprint's intended assessment coverage remain distinct. Estimated duration and descriptive technology context are delivered by the [library metadata increment](03-interview-content-timing-and-scope.md). Manual/AI blueprint assembly is delivered by the [blueprint increment](03-opening-interview-blueprint-implementation.md); candidate briefs and their private source context are delivered by the [candidate increment](03-candidates-and-briefs-implementation.md). The [preparation increment](03-interview-preparation-implementation.md) delivers manual/assisted named participant and published-content selection, advisory feasibility checks and explicit handoff to reusable material authoring. The [interview-session increment](03-interview-session-implementation.md) adds explicit participant sharing and private evidence capture. Personal/organization method libraries remain pending focused slices.

## Assessment inputs

V1 supports interviewer notes and optional pasted or uploaded text transcripts under the [owning input rules](02-assessment.md#assessment-drafting-inputs). The interviewer selects the permitted material to use for generation. Notes alone support the workflow when a transcript is unavailable.

## Assessment outputs

V1 requires both parts of each interviewer's [assessment report](02-assessment.md#assessment-report): a concise strengths/gaps/risks summary with their overall hiring recommendation, and rubric-based criterion findings with supporting evidence and clearly marked unassessed areas. AI drafts editable content for the interviewer to review and adopt. Contributions remain individual rather than becoming a combined panel report.

## Remaining focused design

The [business acceptance examples](02-v1-acceptance.md) exercise the selected scope. Remaining focused design includes:

- Detailed preparation content and source handling, precise supported format variants and limits.
- Detailed content mapping, validation and tooling for the selected Folio transfer remain focused design.
- Detailed participant coordination, preset authoring, pipeline change rules and handoff field/linking details remain focused design.

The selected feature inclusion is agreed; these details do not establish implementation readiness. The [Hiring behavior](02-assessment.md) and [definition boundaries](02-definitions.md) remain authoritative for included features.
