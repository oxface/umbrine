# Hiring definitions and authoring

## Hiring and Growth meanings

Hiring uses **Assessment criterion**, **Opening requirement** and **Assessment rubric**. Growth uses **Skill** and its internal development framework. The two domains may have different lists and assessment meanings; any reuse or mapping is explicit. Several Openings may reuse Hiring definitions while selecting different expectations and rubrics. Shared terminology or similar names do not imply equivalent outcomes.

The initial technical proficiency default uses **None, Basic, Good, Strong, Expert**, in that order, with
criterion-specific descriptions. None expresses assessed absence of proficiency; it remains
distinct from [Unassessed](01-domain.md#language). These labels do not imply employee seniority
or interchangeable proficiency across criteria. This initial scale was selected on 28 October
2026. Other criteria can select a different rating scale, such as the English-language scale in
the source checklists. The scale is business configuration; agent instructions do not own it.

Organization maintainers can configure the initial scale for new criteria: ordered level labels
with stable keys and 2–10 levels. A criterion copies those defaults when created. Changing the
organization default leaves existing drafts and immutable published revisions unchanged; authors
can still customize a criterion's own scale. Default changes require Hiring definition-maintenance
authority and retain audit history. With no organization override, use the initial proficiency scale.

## Reusable definitions

Reusable Opening types, role profiles/checklists and a questions library support definition authoring. An Opening type primarily describes assessment scope: for example, .NET Developer identifies the assessment areas normally relevant to that kind of hiring need. An Opening type does not carry seniority. Any overall seniority assessment is a separate criterion added directly to the Opening alongside the type's selected criteria; it does not establish uniform target levels for those criteria.

The specific Opening explicitly adopts its assessment criteria, rubric revisions, targets and priorities, tailoring those expectations to the work. A senior .NET Opening for a project without cloud-infrastructure responsibilities may use a less demanding cloud target or lower priority than usual. Seniority does not imply the same required level in every criterion. Adjust the Opening's expectations while preserving the candidate's assessed proficiency against the selected rubric.

An Opening can also explicitly exclude a criterion inherited from its selected type revision,
so that criterion is not assessed for this Opening. Preserve the underlying reference and the
deliberate exclusion without changing the reusable type or criterion. Preparation and assessment
use the Opening's effective scope, including its additions and exclusions. An excluded criterion
is distinct from an included criterion left unassessed or assessed at None. Exact override UI
and lifecycle remain focused design for the Opening increment.

### Opening type revision and changing inputs

"Checklist" describes the selected criteria and rubrics presented for an Opening type or
Opening; it does not introduce an additional business object between them.

An Opening type revision references reusable **criterion revisions**. A criterion is a library
definition with its own history; it is not an owned child copied into each Opening type.
The same criterion revision can participate in several Opening type revisions. Ordering and
type-specific selection belong to that relationship; Opening-specific targets remain explicit.

Draft Opening type revisions may reference draft criterion revisions. The 29 October publication
rule is to require every referenced criterion revision to be published before publishing the
Opening type revision. Publishing the type neither publishes dependencies automatically nor
silently substitutes another criterion revision. A scope selects each criterion once, with an
explicit revision and order. Drafts can be incomplete or empty; publishing requires a name,
description and at least one selected criterion in addition to the dependency rule.
This permits parallel drafting while ensuring
a published definition has stable dependencies. Linking an Opening to a draft type revision
remains allowed under the rule below; it is separate from publishing reusable definitions.

An Opening links to a selected Opening type **revision**, rather than following an unqualified
type or retaining only an untraceable copy. The founder confirmed on 28 October 2026 that the
selected revision may still be a draft under editing. Publication is not a prerequisite for that
connection. Keep Opening-specific targets, priorities and deliberate checklist amendments explicit.

An Opening may explicitly select a different revision for an inherited criterion without changing
its reusable Opening type. Show the effective revision, any newer draft/published revisions and
whether this Opening overrides the type's selection. Switching revisions preserves the Opening's
notes, priorities, targets and exclusions; changed or missing level keys require review. Returning
to the type's revision is an explicit action. Newer revisions are offered rather than adopted
automatically. Additional criterion references can also switch revision in place.

Changing the selected draft revision can invalidate derived plans, briefs and other inference.
Show which content those artifacts used, mark affected proposals as stale and allow regeneration
against the changed checklist. Preserve human edits, reviewed outputs and completed assessments;
regeneration does not silently replace them. A published revision is immutable; adoption of a
different revision remains explicit. Requiring a selected revision before interview readiness is
the working recommendation; whether an initial Opening draft can be unlinked remains open.

The working selection proposal, clarified on 29 October 2026, is to choose an existing Opening
type when creating an Opening and default to its current working revision, including a draft.
Show which revision is selected and allow an explicit switch with a review of changed criteria,
rubrics and Opening-specific amendments. Edits within that selected draft affect its current
content and can stale dependent inference. Creating a different revision should offer an update
rather than silently move every existing Opening to it. Automatic following of newly created
revisions is not selected; this interaction remains proposed for review.

The [Opening type implementation](03-opening-types-implementation.md) records delivered manual and
assisted authoring, revision linking and publication. The [Opening preparation increment](03-openings-implementation.md) now supports those selected revisions and tailored requirements; candidate/pipeline flows remain subsequent work.

### Opening preparation

The [first Opening preparation slice](03-openings-implementation.md) supports an incomplete,
unlinked draft before selecting an Opening type revision. Select the current working revision,
including drafts, or explicitly choose another revision. The selected revision's draft changes
remain live inputs; a newly created revision is offered through explicit selection.

An Opening keeps its own optional target, priority and assessment notes per criterion. Initial
priority labels are Low, Normal and High, expressing assessment emphasis rather than automatic
rejection thresholds. Leaving a target unspecified differs from selecting a rubric's None level.
Inherited criteria can be excluded; additional existing criteria can be selected and removed
explicitly. Changing the type or scale retains unmatched settings and invalidated targets for
human review. These settings never rewrite the reusable definitions.

The assistant tailors selected criteria and can propose assessment scope from the Opening's
description and management notes. Saved Background notes remain human-controlled context.
A source change makes an older proposal stale and requires refinement or regeneration.
Publication, candidate readiness and pipeline/team lifecycle remain later increments.

### Description-driven Opening scope

Added after manual review on 1 November 2026 identified the missing step between drafting a
useful description and selecting assessment coverage. The assistant searches authorized Opening
type and criterion revisions and proposes a suitable existing type with reasons. It uses the
current working revision by default, including a draft; explicit revision selection remains possible.
With no suitable type, the Opening can remain unlinked. Creating or rewriting a reusable type is
outside this flow.

Additional criteria belong to this particular Opening. Equivalent coverage reuses an exact
existing revision, including a draft. Genuinely absent coverage produces a proposed complete
criterion draft using the organization's default scale. **AI Engineering** means developing
AI-powered solutions, distinct from using AI tools to augment development. Names alone establish
neither equivalent coverage nor a need to create a duplicate.

Reuse/create choices, the selected type and Opening-specific expectations remain reviewable and
refinable in conversation. Only Apply creates and links proposed drafts, together with Opening
changes and history. Publication remains separate. Refinement after Apply retains the assigned
identities rather than creating them again. The ordinary editor still supports the complete manual
path. Description-only changes preserve the current scope and human expectations.

This Opening flow reuses the criterion matching and creation behavior from
[Opening type assistance](#opening-type-assistance), but does not revise shared rubrics. Explain
additive or conflicting gaps and direct the author to the criterion editor; do not silently change
shared assessment meanings to fit an individual Opening. A pending-draft reconciliation handoff
can link the existing revision unchanged while making the unresolved work explicit.

### Library publication

The organization owns a reusable library of Hiring criteria, assessment rubrics, interview questions and practical exercises. Designated [Hiring definition maintainers](01-domain.md) prepare drafts and publish revisions directly through explicit publication. This applies to reusable library entries; individual interview preparation and notes remain part of the [interview workspace](02-assessment.md#people-and-interview-workspace).

The [definition-history rules](../platform/02-data-and-content.md#historical-definitions-and-removal) preserve revisions already adopted by Openings, interview plans and assessments. Publishing a revision does not silently update active work; adoption remains explicit. Manual authoring, structured imports and human-adopted assisted proposals follow the same publication rules.

Exact maintainer permissions, reusable defaults and profile-specific variation rules require focused design. Hiring's library remains distinct from Growth's framework; names alone do not establish equivalent definitions.

## Questions, exercises and interviewer guidance

Reusable questions and practical exercises identify the primary Hiring assessment criteria they help examine. Their candidate-facing prompts or instructions remain distinguishable from interviewer-facing assessment guidance.

Guidance can include relevant concepts or keywords, positive signals, red flags and possible follow-up questions. These help the interviewer interpret and probe an answer; criterion judgments and the overall hiring recommendation retain their [human assessment meaning](02-assessment.md#pipeline-and-decisions).

Content uses the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow): complete manual entry, AI drafting, iterative prompts/notes and explicit application, followed by ordinary library publication. During [interview preparation](02-assessment.md#reusable-plans-and-candidate-briefs), interviewers can select reusable content manually or use AI to suggest suitable items for the actual candidate and participants, within the Opening blueprint's assessment areas and time. Suggested selections remain proposals for human review; the reusable blueprint does not fix the questions.

Questions and practical exercises carry an optional estimated active interview duration in
minutes, including the main discussion and likely follow-ups. Unknown remains distinct from zero.
Estimates are not mandatory timers, proof of criterion coverage or elapsed take-home assignment
time. They remain editable and follow the content's revision/publication history. Draft assistance
can suggest an estimate; a narrow edit preserves unrelated metadata, including an unknown estimate.
[Preparation feasibility](02-assessment.md#preparation-feasibility) owns future budget warnings.

Technology context is optional descriptive text for implementation examples, frameworks and limits.
Authors may write .NET / ASP.NET Core, Kubernetes (k8s), or technology-neutral discussion. The
assistant uses this context alongside the rubric and notes, preserving unrelated manual content
during narrow edits. There is no controlled technology catalogue, alias administration or exact-tag
suitability rule. Explicit technology assessment requirements can still be separate criteria.
The [timing and scope implementation](03-interview-content-timing-and-scope.md) records delivered
fields and verification; blueprint/preparation assembly remains later work.

A question can probe several levels through answer depth. Each Criterion link can carry optional
structured guidance per rubric level: observable answer evidence and follow-up probes. General
concepts, positive signals and red flags remain available alongside these cues. A level is not a
question score, an assessment ceiling or the candidate's proficiency; interviewers assess the
linked criteria against the Opening's rubrics using all relevant permitted evidence.

New authoring references default to the latest working revision: a draft when present, otherwise
the latest published revision. Authors can choose another revision. Existing references remain
pinned and never advance automatically; publication still requires published dependencies.

The content increment uses a Question or Practical exercise kind and exact Criterion revision
links. Incomplete drafts can target draft rubrics and retain outdated guidance keys for correction.
Publication requires valid published references, valid guidance keys, a name and candidate-facing
prompt/instructions. Published revisions remain immutable. Maintainers can review and explicitly
publish selected saved question/exercise drafts in the retained batch queue, without opening each
editor. Each selection
identifies the reviewed record and source versions; refreshed content requires selection again.
Publication outcomes are independent and visible per item, including stale or invalid drafts.
Manual and assisted authoring can edit text and level guidance. The assistant cannot change kind or
selected Criterion identities/revisions,
create or revise shared criteria, or change Background notes. A pending proposal must be refined
when its item or selected draft rubrics change. The [implementation record](03-interview-content-implementation.md)
owns the delivered editor, source guards and verification.


### Library usability follow-up

The 3 November increment implements criterion-first browsing: select a criterion to see its
linked questions/exercises, with a secondary flat library search. Content remains independently
owned and can link several criteria. The [library implementation](03-interview-content-library-implementation.md)
records delivery and verification.

Bulk authoring proposes 1–10 distinct questions or practical exercises against one selected rubric
revision, saved Background notes and the permitted existing library. Reviewers can refine the batch
in conversation, select items to apply into individual editable drafts, then finish and publish
them separately. Generation and refinement create no business content. Apply is atomic and never
publishes. Scope, kind, count and Background notes stay fixed for a conversation; start a new one
to change them. Single-item drafting uses the same agent instructions and library context.

Personal content exclusions persist across conversations. “Don't suggest to me”, discarding a
proposal and leaving an item unselected at batch Apply retain private content snapshots with an
optional rejection reason. “Suggest again” reverses an exclusion. Future generation receives
those snapshots to avoid equivalent questions, including close paraphrases. Exact prompt repeats
are rejected deterministically; semantic suppression is model behavior covered by judge evals,
not a guarantee that every paraphrase will be detected. Exclusions are private to the author and
separate from organization publication/archive decisions. Favorites remain later work.

Content removal follows the [shared removal rules](../platform/02-data-and-content.md#historical-definitions-and-removal):
unused drafts can be deleted; published items or items with retained authoring/batch provenance
are archived. Both paths require maintenance authority, an observed version and audit. Archived
items leave normal browsing and suggestions but remain resolvable through retained references;
maintainers can restore them. Personal exclusions do not prevent organizational removal. Future
interview-plan references must join the dependency guard before plans adopt content. Other Hiring
library aggregates do not yet expose this removal lifecycle.


## Source checklist examples

Two founder-supplied checklist PDFs were inspected on 15 October 2026: an Intern .NET Developer checklist (8 pages) and a Senior Full Stack Engineer with AI checklist (12 pages). Both include full five-level scales, including an overall candidate-seniority scale, so their opening titles do not establish per-criterion target levels. They share several assessment subjects with differently worded rubrics, and the full-stack example combines development tools and SDLC that the .NET example separates. Equal bar numbers also represent different meanings across language proficiency, technical rubrics and overall seniority. These are examples to inform later design, not normative Umbrine rules.

Both attached PDFs were inspected again on 28 October 2026. Fullstack's Code Quality repeats the
same None/Basic description; its Development & SDLC Tools combines two .NET subjects and includes
a source-specific averaging instruction. Reconciliation should surface these differences for
review. Source instructions are not automatically Umbrine assessment rules. The originals remain
user attachments, not repository fixtures; the eval cases use adapted, synthetic examples.

## Imports and assisted authoring

Criteria and rubric authoring follow the [one authoring workflow](../platform/02-ai-assistance.md#one-authoring-workflow). Maintainers can enter the content completely manually, ask AI to draft from an existing checklist, or combine edits with further prompts and notes. They review and explicitly apply proposals, then use the ordinary [library publication](#library-publication) action. Manual and AI-assisted content share the same business rules and publication authority.

Distinguish structured data import from AI-assisted definition authoring. Interpreting a source checklist and matching it against Opening requirements produces human-reviewed proposals for assessment criteria, rubrics, targets and priorities; source documents do not determine those decisions automatically. Preserve source-backed statements separately from model suggestions and leave uncertain targets unresolved. Folio's existing reusable, versioned definitions and Skill-centered question library are reference behavior; Umbrine naming and exact shape remain its own design decisions.

[Structured imports](../platform/02-data-and-content.md#import-and-onboarding) use Umbrine-defined CSV templates. Reading a PDF/DOCX as inference context is a different operation, with source-backed statements and proposed interpretation kept distinct.

### File sources, matching and reconciliation

Start with creating a criterion or selecting an existing one, pasting notes into saved
[authoring context](../platform/02-ai-assistance.md#saved-authoring-context), and iteratively
reconciling the rubric with that intent. Maintainers can edit the context and rubric manually
through the same flow. This preference, confirmed on 29 October 2026, supersedes the preceding
file-first recommendation. Company-specific PDF layouts must not prescribe the product journey.

An Opening type can also have its own saved context for later definition and plan authoring.
Optional file sources may be added when retaining originals or avoiding manual text extraction
has demonstrated value. They follow the [source contract](../platform/02-data-and-content.md#inference-sources)
and feed the same authoring flow. Uploading a file does not itself create or update definitions.

For each proposed criterion, the maintainer explicitly chooses to reuse an existing revision,
reconcile into a new draft revision of the shared criterion, or create a separate criterion when
the assessment meaning genuinely differs. Similar names and model-suggested matches are evidence,
not identity. Different Opening targets alone do not justify duplicating a criterion or changing
its rubric. One source section can overlap several existing criteria, as the combined tooling
example demonstrates; do not force every match into a one-to-one merge.

Compatible additional expectations for the same criterion are **Extend existing criterion**:
preserve existing requirements and level meanings and add the missing source detail. A fuller
description pasted against a shorter existing one can establish this need without an explicit
"extend" instruction. Equivalent coverage uses ordinary reuse; conflicts, changed interpretation
of existing thresholds or restructuring use broader reconciliation. Opening-specific targets
remain on the Opening. Adding requirements can raise expectations, so publication and adoption
of the resulting revision remain explicit.

Show proposed changes and unresolved conflicts. Applying a proposal updates an editable draft;
publication and adoption remain normal human actions. Published criteria used elsewhere do not
change implicitly. Once adopted, the structured criterion/rubric and Opening type revisions are
authoritative. Keep source provenance and the text used for reconciliation, but ordinary
interviewing does not depend on reading the original PDF. Replacing a source file alone does not
change those definitions; another reconciliation/adoption is explicit.

### Opening type assistance

Agreed direction, clarified on 30 October 2026 and now [implemented](03-opening-types-implementation.md). The Opening type assistant
prepares its ordinary name, description and assessment scope from notes or checklist context.
Before Apply, show a compact summary identifying proposed reuse, new criterion drafts and new
revisions of published criteria, with short reasons. The author can change those decisions or
wording through chat and inspect another proposal before applying. No per-criterion diff/merge
workbench is required in this view, and generating/refining a proposal creates no criterion
records by itself.

One explicit Apply creates the reviewed criterion drafts/revisions, extends reviewed existing
drafts and links their exact revisions to the Opening type draft. Equivalent assessment coverage
uses Reuse, even when wording differs. A genuinely distinct subject creates a new criterion.
Compatible additional detail uses Extend: preserve existing expectations and level meanings and
show the additions with an expandable before/after preview. Extension updates an observed pending
draft in place; if only a published criterion exists, it creates a new draft revision instead.
Published revisions remain immutable. Explicit Apply is sufficient; no separate criterion-editor
visit is required for these reviewed extensions. Generation/refinement still performs no business writes.

Show when the selected pending draft is shared by other Opening types: extending that same draft
also changes the content those draft types reference. The "before" preview is the server's observed
source content, rather than model-authored claims. Recheck exact source/aggregate versions and
current draft/publication state at Apply. Concurrent changes refuse the whole batch, preserving
human edits and requiring regeneration. All updates, references, audit and workflow state commit
together; maintainers need criterion-maintenance authority for extension.

Conflicting requirements, changed level meanings or restructuring are broader reconciliation.
A pending-draft reconciliation continues to identify an editing-required handoff and links unchanged;
it cannot be disguised as additive extension. Reconcile separately in its editor or explicitly choose
a distinct criterion. Publication remains a separate human action for both criteria and Opening types.

After application, detailed criterion changes and reconciliation happen in the individual
criterion editor through its manual controls and assistant. The Opening type conversation can
continue refining its own fields and references, including replacing a newly created criterion
with an existing one. Preserve identities between turns and never automatically delete an
unlinked criterion draft. Chat refinements do not silently rewrite saved Background notes.

The ordinary scope list remains fully usable manually and displays the exact revision and its
draft/published status, with links to individual criteria. The existing dependency-publication
rule still applies: an Opening type cannot publish until every linked revision is published.
Manual acceptance of this combined flow follows implementation of the assistant.

The [first criterion implementation](03-criterion-authoring-implementation.md) now saves record Context and supports manual/AI-assisted rubric authoring. [Opening type assistance](#opening-type-assistance) is the next selected authoring increment. File ingestion remains optional; pasted notes/checklist text can feed the same flow.

## Open questions

Organization ownership and direct publication by designated maintainers are agreed. Reusable questions/exercises, primary assessment-criterion links, optional structured rubric-level guidance and human-reviewed AI selection into plans are agreed for v1. Assessment remains criterion-based rather than introducing separate question scores. Detailed maintainer permissions, question/exercise link cardinality, reusable default/variation authoring, rubric revision mechanics and precise import formats remain focused design. Opening types primarily supply assessment scope; role/seniority expectations and Opening-specific targets/priorities remain distinct. Stable identities support reuse, but names alone do not establish equivalence. No universal Growth/Hiring catalog is selected.
