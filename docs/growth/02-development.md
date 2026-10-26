# Development, roadmaps and mentoring

## Framework and roadmaps

An organization defines skills, proficiency levels and a rubric for each level. A rubric usually includes theoretical expectations and often practical ones. Its narrative explanations can accompany specific assessable rubric points. Career requirements describe the expected skill levels for a role and seniority. Assessment history helps identify gaps toward a future position or gaps acknowledged when the current position was granted.

### Framework publication

Authorized framework maintainers prepare drafts and publish skills, skill-level rubrics and career requirements directly through explicit publication. A separate approval step is deferred until a concrete need justifies it. Manually authored and imported definitions follow the same publication rules. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) and [definition history](../platform/02-data-and-content.md#historical-definitions-and-removal) preserve the distinction between draft content, published revisions and revisions already assigned to work.

Rubric and catalogue changes can prompt a [targeted performance review](02-reviews.md#review-scope-and-occasions) of affected requirements. Publishing changed definitions preserves historical assessment meanings; it does not automatically establish an employee's proficiency against the changed framework.

### Roadmap planning and agreement

Employees create roadmaps after onboarding or a review. A roadmap selects relevant gaps and can include custom objectives, such as gaining production experience administering Kubernetes. Each objective has planned activities, evidence expectations and the applicable approvals. Mentor approval is typical; other approvers depend on the organization's policy. Roadmaps can be refined during the development period.

Ordinary roadmap work is coordinated by the mentee and mentor through explicit, scoped Growth permissions. It does not require HR coordination. A manager can participate where useful to align development priorities with the person's assigned project, subject to the relevant Growth permissions. This involvement does not automatically grant objective-approval authority or private assessment readership.

Each objective's planned work and evidence expectations require explicit agreement from a designated objective approver, often a mentor. Agreement is recorded independently per objective. Draft additions can continue without holding up agreed goals, and substantial changes to an agreed objective require renewed agreement on that objective. Planning agreement and acceptance of completed work are separate decisions. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) apply while preparing or refining objectives.

## Mentoring and approver assignments

An authorized Growth coordinator creates and changes mentoring assignments directly. Mentoring relationships can continue across project assignments. Each objective still requires its own [agreement on planned work and evidence](#framework-and-roadmaps).

The coordinator can designate a different approver for a particular objective without changing the employee's mentoring assignments. Mentoring support and objective approval are separate responsibilities; changing a mentor does not itself replace an explicitly designated objective approver. Other applicable approvals remain governed by the organization's policy.

A replacement objective approver takes over pending work under the existing agreement. Unchanged work does not need to be agreed again, and an unchanged pending completion claim can be reviewed by the replacement without employee resubmission. An objective still awaiting initial agreement continues to require it. Substantive changes to the work or evidence expectations require renewed agreement; adopting a different rubric revision follows the [revision-change rules](#rubric-revision-changes).

### Objective approver access

By default, a specialist objective approver's resource scope covers only the assigned objective and its permitted supporting material. Access to the rest of the employee's roadmap requires separately granted access. Active membership, approval permission and source-specific evidence restrictions still apply; designation alone does not bypass authorization. This scope does not require a separate manual grant for every assignment; the authorization design may express the permitted relationship.

### Mentor access

An assigned mentor with the relevant Growth read permission can follow the employee's whole roadmap, including objectives and completion claims handled by specialist objective approvers. This readership supports development across objectives; approval authority stays with each objective's designated approver.

Active membership and source-specific evidence permissions still apply. Mentoring access preserves restrictions on private HR information and the [assessment feedback-release boundaries](02-reviews.md#assessment-stages); it does not independently grant access to formal review feedback. Detailed permission configuration remains focused design.

### Coordinator access

Authorized Growth coordinators can see mentor/objective-approver assignments and pending-work status within their permitted coordination scope. This overview supports assignment management and handovers.

Detailed roadmap and evidence access requires a separately granted read permission. Coordination authority does not itself grant that readership. Source-specific permissions and assessment feedback-release boundaries continue to apply.

## Rubric coverage

A roadmap can plan coverage of all or selected points within a skill-level rubric. An objective can target points from one or more rubrics, including different skills. One objective may address several points, and one point may require work across several objectives or activities. Planned activities and evidence expectations explain how the employee intends to address those points.

The mentor/designated approver records which points the evidence demonstrates and which remain gaps. Existing judgments can be reused under the [assessment reuse rules](#assessment-reuse). The [completion rules](#completion-claims) distinguish those judgments from completion of the objective's agreed work.

## Rubric revision changes

The [shared history rules](../platform/02-data-and-content.md#historical-definitions-and-removal) keep an objective on its assigned rubric revisions when newer definitions are published. Explicitly adopting a newer rubric revision restarts agreement and completion review for that objective. Preserve its prior attempts, evidence and judgments. Other objectives retain their existing revisions and state, including completed work.

A roadmap can therefore contain objectives using different rubric revisions. When work spans objectives, retain the requirement context of each contribution and apply the [assessment reuse rules](#assessment-reuse) when considering it against another revision. Updating one objective does not establish equivalence between changed requirements elsewhere.

## Practical experience

Knowledge and practical application are assessed separately where useful. Practical experience records periods, frequency of use, responsibilities, context and evidence. Duration alone does not establish depth: daily use differs from a few isolated tasks over the same period. Experience can come from an internal project, a previous employer or other work. External experience needs a fuller description when no company project reference exists.

Experience should be reusable across skill criteria and proficiency levels so employees work on the remaining gaps. The product should use direct experience descriptions instead of an opaque experience-points conversion.

### Technology knowledge and experience

**Agreed direction; detailed design deferred:** Maintain reusable technology knowledge and experience information visible in the person's professional profile, independently of performance reviews and individual CVs. An entry can describe the technology and activity, such as "Kubernetes cluster maintenance: about four years", with periods of use, frequency, responsibilities, recency and supporting context. Knowledge can also be recorded where hands-on experience is absent. Link to assessed skills where applicable without requiring a rubric for every technology; experience duration remains distinct from confirmed proficiency.

Use existing experience and project sources rather than maintaining a second copy of the same history for each output. Project participation supplies context; the person's actual activities establish the experience described. CVs are employee-curated outputs built from these sources, alongside their use in professional-profile views and review preparation.

Technology profiles and [CV workflows](../product.md#expansion-opportunities) are non-core directions with no selected release scope. Duration calculation, overlapping/approximate periods, familiarity descriptions, maintenance/validation, visibility, technology naming, backend ownership and CV authoring details are deferred. They are not prerequisites for the core Growth design work.

## Completion claims

The employee explicitly submits a completion claim against an agreed roadmap objective, with a description and supporting evidence. The designated objective approver either accepts it or returns it for further work and resubmission. Where several assessors contribute, the [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions) apply; their judgments are brought together after individual assessment. This does not make every objective a formal performance review.

While acceptance is pending, the employee may revise the claim and submit a new revision. Preserve earlier submissions; the objective approver reviews the latest submitted revision. Draft saves remain separate from submission under the [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation). Existing judgments retain the evidence and assessor attribution on which they were based; revising a claim does not rewrite those judgments.

Objective completion is judged against its agreed work and evidence expectations. Judgments about demonstrated rubric points are retained independently. If an objective requires theory and practical application but only the theory is demonstrated, retain that judgment, return the claim for further work and keep the objective open. An objective limited to a course and discussion can be completed when that agreed work is accepted, while a practical rubric point remains a development gap.

Acceptance records completion of the objective. Record the specific rubric points, skills or other requirements assessed, including judgments retained when the objective still needs further work. Completion and assessment meanings are limited to the stated work and assessed requirements. Establishing an official performance review result requires the separate [review consolidation and approval](02-reviews.md#contributions-consolidation-and-approval).

## Objective cancellation

The employee and designated objective approver can agree to cancel an agreed, unfinished objective that is no longer relevant. Record the reason and preserve its prior work, evidence, partial assessments and history.

End the objective's pending inbox actions and reminders under the [shared personal-work rules](../platform/02-personal-work.md#notifications-and-reminders). Cancellation ends the objective without recording completion; returning a claim instead keeps it open for further work. Retained judgments keep their original assessed scope and attribution under the [assessment reuse rules](#assessment-reuse).

## Inbox handoffs

Use the [shared personal-work conventions](../platform/02-personal-work.md) for these Growth handoffs:

| Explicit transition | Personal inbox work |
| --- | --- |
| Employee requests agreement on an objective | The designated objective approver reviews the planned work and evidence expectations. |
| Employee submits a completion claim | The designated objective approver reviews the submitted claim. |
| Objective approver returns a claim | The employee follows up on the returned work and prepares resubmission. |

Notify the recipient through the agreed in-app and email channels. Saving or autosaving a draft does not trigger these handoffs. Growth owns the underlying work and current-state checks; inbox presentation does not grant authorization or complete the action. Detailed presentation, delivery preferences and reminder timing remain focused design under the shared conventions.

## Assessment reuse

An accepted rubric-point or skill assessment can satisfy the same unchanged requirement in a later roadmap, allowing the person to focus on remaining gaps. Retain the assessed requirements, supporting evidence, assessor and assessment date. Changed requirements require deliberate consideration; similar names or level labels do not establish equivalence automatically.

A later performance review [automatically carries accepted judgments into matching unchanged requirements](02-reviews.md#review-input-assembly), while retaining its own consolidation and human approval for new full-level confirmations. Carrying an assessment into another roadmap does not automatically approve a later review.

## AI assistance

AI-assisted roadmap and objective drafting is required for the [first deployed release](../release-scope.md#required-ai-workflows). From the employee's development gaps, prepare editable objectives with suggested activities and evidence expectations. Users review and edit the structured draft before the normal agreement process.

AI support for reviewing completion claims is also required for the first release. Compare submitted evidence with the objective's agreed work and evidence expectations, identify supporting evidence, gaps or contradictions, and suggest verification questions. Project history, previous feedback and mentor interviews can support different parts of a claim within the approver's permitted context. Assistance can also turn unstructured notes into an assessment narrative. The designated objective approver makes the decision to accept or return the claim; explainable AI support and human judgment remain distinguishable.

[Performance reviews](02-reviews.md#ai-and-historical-inputs) also require AI-assisted contribution and consolidation drafting. [Shared AI rules](../platform/02-ai-assistance.md) govern context selection, provenance, changed inputs and human authority across these workflows.

## Open questions

Detailed framework-maintenance permissions, approver/assessor eligibility, detailed submission/return mechanics, reopening accepted work, comparison and carry-forward of changed requirements, detailed mentor/coordinator permissions and module contracts remain focused design. The [specialist objective-approver access scope](#objective-approver-access), [mentor's wider roadmap readership](#mentor-access) and [coordinator overview with separate content readership](#coordinator-access) are agreed. Any special coordination policy for PIP-linked development work requires separate consideration under the [Personnel PIP rules](../personnel/02-performance-improvement.md); PIP case authority remains separate. Roadmap/objective drafting and completion-claim review assistance are required for release. Detailed completion checks remain under review through [release scope](../release-scope.md); additional AI use cases require separate scope decisions.
