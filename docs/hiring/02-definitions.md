# Hiring definitions and authoring

## Hiring and Growth meanings

Hiring uses **Assessment criterion**, **Opening requirement** and **Assessment rubric**. Growth uses **Skill** and its internal development framework. The two domains may have different lists and assessment meanings; any reuse or mapping is explicit. Several Openings may reuse Hiring definitions while selecting different expectations and rubrics. Shared terminology or similar names do not imply equivalent outcomes.

## Reusable definitions

Reusable Opening types, role profiles/checklists and a questions library support definition authoring. An Opening type primarily describes assessment scope: for example, .NET Developer identifies the assessment areas normally relevant to that kind of hiring need. Hiring role/seniority expectations can suggest different target levels for different criteria.

The specific Opening explicitly adopts its assessment criteria, rubric revisions, targets and priorities, tailoring those expectations to the work. A senior .NET Opening for a project without cloud-infrastructure responsibilities may use a less demanding cloud target or lower priority than usual. Seniority does not imply the same required level in every criterion. Adjust the Opening's expectations while preserving the candidate's assessed proficiency against the selected rubric.

### Library publication

The organization owns a reusable library of Hiring criteria, assessment rubrics, interview questions and practical exercises. Designated [Hiring definition maintainers](01-domain.md) prepare drafts and publish revisions directly through explicit publication. This applies to reusable library entries; individual interview preparation and notes remain part of the [interview workspace](02-assessment.md#people-and-interview-workspace).

The [definition-history rules](../platform/02-data-and-content.md#historical-definitions-and-removal) preserve revisions already adopted by Openings, interview plans and assessments. Publishing a revision does not silently update active work; adoption remains explicit. Manual authoring, structured imports and human-adopted assisted proposals follow the same publication rules.

Exact maintainer permissions, reusable defaults and profile-specific variation rules require focused design. Hiring's library remains distinct from Growth's framework; names alone do not establish equivalent definitions.

## Questions, exercises and interviewer guidance

Reusable questions and practical exercises identify the primary Hiring assessment criteria they help examine. Their candidate-facing prompts or instructions remain distinguishable from interviewer-facing assessment guidance.

Guidance can include relevant concepts or keywords, positive signals, red flags and possible follow-up questions. These help the interviewer interpret and probe an answer; criterion judgments and the overall hiring recommendation retain their [human assessment meaning](02-assessment.md#pipeline-and-decisions).

Content uses the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow): complete manual entry, AI drafting, iterative prompts/notes and explicit application, followed by ordinary library publication. When preparing a plan, interviewers can select reusable content manually or use AI to suggest suitable items based on the Opening's requirements, their focus and available time. Suggested selections remain proposals for human review and application to the plan.

A question can have an optional intended rubric level. Its interviewer guidance can describe answer cues and follow-up probes for different levels of understanding, so one question can reveal evidence at more than one level. Intended levels help preparation and selection; the Opening's targets remain its own explicit expectations.

These level references are guidance rather than a separate question-score scale. The interviewer assesses the linked criteria against the Opening's rubrics using all relevant permitted interview evidence. Evidence from several questions or exercises can inform one criterion judgment; the question's intended level does not establish the candidate's proficiency.

## Source checklist examples

Two founder-supplied checklist PDFs were inspected on 15 October 2026: an Intern .NET Developer checklist (8 pages) and a Senior Full Stack Engineer with AI checklist (12 pages). Both include full five-level scales, including an overall candidate-seniority scale, so their opening titles do not establish per-criterion target levels. They share several assessment subjects with differently worded rubrics, and the full-stack example combines development tools and SDLC that the .NET example separates. Equal bar numbers also represent different meanings across language proficiency, technical rubrics and overall seniority. These are examples to inform later design, not normative Umbrine rules.

These are recorded observations from the earlier inspection; the PDFs are not present in this checkout, and cleanup has not independently rechecked them.

## Imports and assisted authoring

Criteria and rubric authoring follow the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow). Maintainers can enter the content completely manually, ask AI to draft from an existing checklist, or combine edits with further prompts and notes. They review and explicitly apply proposals, then use the ordinary [library publication](#library-publication) action. Manual and AI-assisted content share the same business rules and publication authority.

Distinguish structured data import from AI-assisted definition authoring. Interpreting a source checklist and matching it against Opening requirements produces human-reviewed proposals for assessment criteria, rubrics, targets and priorities; source documents do not determine those decisions automatically. Preserve source-backed statements separately from model suggestions and leave uncertain targets unresolved. Folio's existing reusable, versioned definitions and Skill-centered question library are reference behavior; Umbrine naming and exact shape remain its own design decisions.

[Structured imports](../platform/02-data-and-content.md#import-and-onboarding) use Umbrine-defined CSV templates. Reading a PDF/DOCX as inference context is a different operation, with source-backed statements and proposed interpretation kept distinct.

## Open questions

Organization ownership and direct publication by designated maintainers are agreed. Reusable questions/exercises, primary assessment-criterion links, optional intended rubric levels, level-related guidance and human-reviewed AI selection into plans are agreed for v1. Assessment remains criterion-based rather than introducing separate question scores. Detailed maintainer permissions, link cardinality, reusable default/variation authoring, rubric revision mechanics and precise import formats remain focused design. Opening types primarily supply assessment scope; role/seniority expectations and Opening-specific targets/priorities remain distinct. Stable identities support reuse, but names alone do not establish equivalence. No universal Growth/Hiring catalog is selected.
