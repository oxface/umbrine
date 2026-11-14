# Development, roadmaps and mentoring

## Framework and roadmaps

An organization defines skills, proficiency levels and a rubric for each level. A rubric usually includes theoretical expectations and often practical ones. Its narrative explanations can accompany specific assessable rubric points. Career requirements describe the expected skill levels for a role and seniority. Assessment history helps identify gaps toward a future position or gaps acknowledged when the current position was granted.

Skills belong to the organization. Named target profiles select skills and required levels, such as Backend Engineer/Senior, without requiring departments. Reuse one skill definition across the profiles that need it. Higher proficiency normally includes lower-level expectations; any exceptions must be explicit in the framework. Retain accepted coverage instead of requiring the same work again.

Level scales belong to individual skills. Basic/Good/Strong/Expert, language-specific proficiency labels and a single demonstrated-ability level can coexist; the portal's initial four levels are editable defaults. A profile can combine technical, interpersonal and language requirements through explicit references. A skill absent from a profile is not required by that profile; it has not failed an assessment. A non-applicable source level is not an attainable level to confirm. Preserve that qualification in the source/context rather than inventing an Expert requirement.

### Classification and assessment capabilities

Framework maintainers manage skill tags, optionally grouped into dimensions such as skill kind, technology and discipline. Hard/Soft are organization vocabulary rather than fixed product categories. Support multidimensional filtering without requiring a category hierarchy. Whether a skill is shared or specialized follows from its use in profiles, not a mandatory flag or a duplicate definition.

Each tag has a stable identity, a name and at most one optional group. Groups are named dimensions rather than nested categories or exclusive choices: a skill can carry several Technology tags as well as its Kind tags. Ungrouped tags share the Other tags filter dimension. Match any selected tag within a group and every selected group. Names within a group are unique irrespective of case; group names are also compared irrespective of case. V1 maintains groups through the optional label on each tag, without separate group records or group-management workflows.

Maintainers can rename, regroup or delete tags. Deletion removes the current tag assignments from skills, while retaining earlier classification history and published skill/profile requirements. It does not remove skills, alter proficiency or change a review's retained scope. Affected skills receive new versions so existing editors must reconsider stale classification changes.

Tag filters help prepare target profiles and review scope. Publication or review initiation retains explicit skill selections and rubric revisions; later tag changes do not silently alter those requirements.

People can declare assessment capabilities for selected skills or tagged areas. Use them to suggest participants and highlight likely coverage gaps during preparation. They express assessment confidence, not confirmed proficiency, authorization or a restriction on what an admitted assessor may assess. Exact maintenance permissions remain focused design.

### Framework publication

Authorized framework maintainers prepare drafts and publish skills, skill-level rubrics and career requirements directly through explicit publication. A separate approval step is deferred until a concrete need justifies it. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) and [definition history](../platform/02-data-and-content.md#historical-definitions-and-removal) preserve the distinction between draft content, published revisions and revisions already assigned to work.

V1 framework setup uses manual entry and copy-paste directly into the skill, rubric and profile fields. There is no separate original-source-text field in the product forms. Growth framework file uploads, spreadsheet/CSV imports and inferred document imports are not required for v1; organization-specific loading can be performed manually or by later migration tooling. Keep substantive pasted wording intact in the structured definition and its retained edit history. Optional AI assistance can propose structure, boundaries, tags and profile selections; it must preserve substantive wording, qualifications and examples. Rewriting requires an explicit user request and review before application. Ambiguous source-to-rubric mappings remain visible for the maintainer to resolve. Manual structuring and publication must work without inference.

Maintainers can delete a skill that has never been published. Its draft and current classifications are removed atomically, with a retained audit snapshot. Published skills use reversible archiving: archived skills leave active lists and new-selection pickers, while published revisions and explicit existing profile/roadmap references remain readable. Restore a skill before changing its draft or classification. All lifecycle writes require maintenance authority and the observed version.

Rubric and catalogue changes can prompt a [targeted performance review](02-reviews.md#review-scope-and-occasions) of affected requirements. Publishing changed definitions preserves historical assessment meanings; it does not automatically establish an employee's proficiency against the changed framework.

### Roadmap planning and agreement

A roadmap belongs to a person and selects relevant gaps and custom objectives, such as gaining production experience administering Kubernetes. A person can retain several roadmaps within an organization, with at most one active. **My roadmap** is a shortcut to that active record, using the same workspace and model as other roadmaps. **Roadmap history** lists active and closed plans; **Change history** retains edits within one plan.

The employee explicitly closes an active roadmap before starting another. Closing makes the plan, objectives and assessments read-only and retains unfinished work, notes, evidence, submissions and decisions in their original context. Pending objective agreement or completion requests must be resolved first. Starting another roadmap does not copy or move objectives, baselines or evidence. Mentoring and reader assignments belong to the person and continue to govern access to their retained plans.

 Optional dated planning periods and per-objective deadlines organize the work without requiring a known PPR date. Reviews use relevant roadmap work without ending the roadmap or requiring unfinished objectives to be recreated. Each objective has planned activities and evidence expectations; active roadmaps can be refined during development.

An employee can plan, record notes and mark work self-completed before an objective approver is assigned. Self-completion remains explicitly self-reported: it does not create accepted rubric coverage or a confirmed skill level. An approver or later review can assess the existing work without requiring it to be recreated.

Ordinary roadmap work is coordinated by the mentee and mentor through explicit, scoped Growth permissions. It does not require HR coordination. A manager can participate where useful to align development priorities with the person's assigned project, subject to the relevant Growth permissions. This involvement does not automatically grant objective-approval authority or private assessment readership.

For the human-accepted objective workflow, planned work and evidence expectations require explicit agreement from one accountable objective approver, often a mentor. Multiple mentors, readers and feedback contributors can support that approver; formal PPR supplies the independent multi-assessor process. Agreement is recorded independently per objective. Draft additions can continue without holding up agreed goals, and substantial changes to an agreed objective require renewed agreement on that objective. Planning agreement and acceptance of completed work are separate decisions. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) apply while preparing or refining objectives.

Shared roadmap records include saved notes, adopted assistant output and submitted evidence according to their assigned participants' scoped read permissions. Applied content follows its business record's readership. An author's assistant conversation remains private under the [shared conversation rules](../platform/02-ai-assistance.md#conversation-visibility); record access does not expose unapplied proposals or private dialogue.

### Starting from previous assessments

People can manually record previous skill ratings, assessment dates, sources and explicit mappings to the relevant skill/rubric revisions. Self-reported values support planning immediately but remain provisional. An authorized person can confirm an externally sourced starting baseline without replaying a historical PPR. By default, people cannot formally confirm their own skill levels or their own starting baseline; other responsibilities may be combined when the actor has each required assignment and permission.

A previous full-level rating establishes only what its source confirms. Do not fabricate individual rubric-point findings or evidence that the prior assessment never recorded. Preserve unknown detail and external provenance separately from native Umbrine review actions. Growth owns the confirmed source assessment; Personnel presents the resulting recognized levels under its [confirmation rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels). Exact baseline-confirmation permissions and contracts remain focused design.

## Mentoring and approver assignments

An authorized Growth coordinator creates and changes mentoring assignments directly. Mentoring relationships can continue across project assignments. Human-accepted objectives require their own [agreement on planned work and evidence](#roadmap-planning-and-agreement); self-tracked work remains distinct.

The coordinator also manages explicit read-only roadmap participants, such as PMs, TLs or HR partners. Several mentors and readers can be assigned to the same employee. Employees can see their roadmap participants but do not add or remove them themselves. Assignment and the applicable Growth read permission are both required; a job title, Personnel HR relationship or technical administrator role does not automatically share a roadmap. Read-only participation does not confer editing, feedback-publication or objective-approval authority.

The coordinator can designate a different approver for a particular objective without changing the employee's mentoring assignments. Mentoring support and objective approval are separate responsibilities; changing a mentor does not itself replace an explicitly designated objective approver. Other participants can contribute feedback; v1 retains one accountable objective approver.

The objective approver must be someone other than the employee, with an active organization account linked to an applied Personnel person. Being a mentor is optional. The approver also needs explicit approval permission to act; designation and account eligibility do not supply that permission. Self-tracking remains available when no eligible, authorized approver is ready.

A replacement objective approver takes over pending work under the existing agreement. Unchanged work does not need to be agreed again, and an unchanged pending completion claim can be reviewed by the replacement without employee resubmission. An objective still awaiting initial agreement continues to require it. Substantive changes to the work or evidence expectations require renewed agreement; adopting a different rubric revision follows the [revision-change rules](#rubric-revision-changes).

### Objective approver access

By default, a specialist objective approver's resource scope covers only the assigned objective and its permitted supporting material. Access to the rest of the employee's roadmap requires separately granted access. Active membership, approval permission and source-specific evidence restrictions still apply; designation alone does not bypass authorization. This scope does not require a separate manual grant for every assignment; the authorization design may express the permitted relationship.

### Mentor access

An assigned mentor with the relevant Growth read permission can follow the employee's whole roadmap, including objectives and completion claims handled by specialist objective approvers. This readership supports development across objectives; approval authority stays with each objective's designated approver.

Active membership and source-specific evidence permissions still apply. Mentoring access preserves restrictions on private HR information and the [assessment feedback-release boundaries](02-reviews.md#assessment-stages); it does not independently grant access to formal review feedback. Detailed permission configuration remains focused design.

### Coordinator access

Authorized Growth coordinators can see mentor/objective-approver assignments and pending-work status within their permitted coordination scope. This overview supports assignment management and handovers.

Detailed roadmap and evidence access requires a separately granted read permission. Coordination authority does not itself grant that readership. Source-specific permissions and assessment feedback-release boundaries continue to apply.

### Roadmap assessor simplification

**Selected next Growth business slice; not implemented.** Replace routine objective-by-objective approver
designation with explicit assessor participation for one identified roadmap. Any one eligible
assessor can agree planned work or accept/return a completion submission for an objective in that
roadmap; approval from every assessor is not required. The preceding assignment rules describe
the delivered model until this change is implemented. Formal PPR contribution/consolidation
remains a separate workflow.

The employee should identify work by its title, with a short readable reference only when useful.
Raw objective slugs and a copy/paste exchange with a coordinator are not the business workflow.
Show objective titles only to actors already admitted to that content. Remove the routine
per-objective coordination table instead of granting objective-title access to every coordinator.

Selected behavior:

- The coordinator adds authorized independent assessors once for a specific roadmap. Every such assessor
  can review its objectives without another objective-specific designation. Mentors can also be
  assessors through an explicit assignment; the person-level mentoring relationship alone does
  not supply it. Readers do not acquire decision authority. Keep skill/tag capability declarations
  advisory rather than introducing a skill-by-skill authorization matrix.
- Assessor admission permits the selected roadmap and the ordinary saved material needed to assess
  its objectives. It does not grant access to other roadmaps, private assistant conversations,
  external historical assessment sources or HR/formal-review feedback. Existing mentor/reader
  relationships continue to govern person-wide active/history readership separately. Closed
  roadmaps remain read-only.
- Retain the two distinct human decisions: agreement on planned work/evidence and acceptance or
  return of the submitted completion. Saving or self-completion does not trigger either decision.
  Consider batch agreement as a UI convenience only after preserving each objective's exact
  submitted scope and attributable decision; it is not a prerequisite for removing repetitive assignment.
- Keep one durable decision for a particular pending request/submission revision, attributed to
  the actual actor. The first valid decision resolves that pending request for all assessors.
  Another assessor may handle a later step or resubmission. Competing decisions must detect the
  changed revision/status and require reload; introducing a separate claim/reservation workflow
  is unnecessary. Removing or replacing an assessor preserves valid agreements, pending submissions
  and earlier decisions rather than forcing unchanged work through agreement again.
- Keep coordinator-managed assignment, live membership/account-link/permission checks and the
  employee's inability to formally approve their own work. An assessor relationship identifies
  permitted scope; the applicable business permission remains necessary.
- Starting a new roadmap requires new explicit assessor assignments; the previous roadmap's
  assignments do not carry over automatically. Granting a broad assessor
  relationship must not silently convert a prior objective-only assignment into authority to read
  or decide unrelated work. Preserve earlier decisions, source snapshots and actual actor attribution.
- Keep objective acceptance, accepted point findings and officially confirmed skill levels distinct.
  This simplification does not introduce formal PPR or update Personnel proficiency automatically.

For example, Alex has Morgan and Taylor participating as assessors on roadmap A. Morgan agrees
an objective by title. Alex then submits completion evidence, and Taylor accepts it. Both decisions
retain their actual actors; Morgan does not need to approve Taylor's acceptance. A competing
decision against that same pending revision fails as stale. Neither assessor automatically
receives assessment authority for Alex's next roadmap B, while Morgan's separate mentoring
relationship can continue to provide history access.

The [dedicated global Help slice](../platform/02-product-help.md) separately owns the shared
reader, catalogue and contextual links across portals. Record the final assignment policy,
agreement/completion steps and coverage meanings there, with question-mark links from the
participant, objective and review workspaces. The guide must explain the implemented policy;
it must not present these proposed changes as available before they ship.

## Rubric coverage

A roadmap can plan coverage of all or selected points within a skill-level rubric. An objective can target points from one or more rubrics, including different skills. One objective may address several points, and one point may require work across several objectives or activities. Planned activities and evidence expectations explain how the employee intends to address those points.

The mentor/designated approver records which points the evidence demonstrates and which remain gaps. Existing judgments can be reused under the [assessment reuse rules](#assessment-reuse). The [completion rules](#completion-claims) distinguish those judgments from completion of the objective's agreed work.

A per-skill progress view gathers linked objectives, notes, evidence, findings and remaining gaps. Record work once and link its findings to each relevant requirement instead of copying it into separate skill boards.

## Rubric revision changes

The [shared history rules](../platform/02-data-and-content.md#historical-definitions-and-removal) keep an objective on its assigned rubric revisions when newer definitions are published. Explicitly adopting a newer rubric revision restarts agreement and completion review for that objective. Preserve its prior attempts, evidence and judgments. Other objectives retain their existing revisions and state, including completed work.

A roadmap can therefore contain objectives using different rubric revisions. When work spans objectives, retain the requirement context of each contribution and apply the [assessment reuse rules](#assessment-reuse) when considering it against another revision. Updating one objective does not establish equivalence between changed requirements elsewhere.

## Practical experience

Knowledge and practical application are assessed separately where useful. Practical experience records periods, frequency of use, responsibilities, context and evidence. Duration alone does not establish depth: daily use differs from a few isolated tasks over the same period. Experience can come from an internal project, a previous employer or other work. External experience needs a fuller description when no company project reference exists.

Experience should be reusable across skill criteria and proficiency levels so employees work on the remaining gaps. An organization may express practical-experience thresholds numerically, including XP, using its own conversion policy. Retain the underlying active-use description and evidence alongside the number. For example, roughly one XP per six months of active use is organization policy, not a product constant.

Practical experience remains a human-assessed claim. Period, frequency, responsibilities and evidence support the judgment; project tenure alone does not establish active use. Time Reporting and precise hour accounting are not prerequisites. Detailed conversion configuration remains focused design; a numeric threshold does not allow AI to confirm that experience occurred.

### Technology knowledge and experience

**Agreed direction; detailed design deferred:** Maintain reusable technology knowledge and experience information visible in the person's professional profile, independently of performance reviews and individual CVs. An entry can describe the technology and activity, such as "Kubernetes cluster maintenance: about four years", with periods of use, frequency, responsibilities, recency and supporting context. Knowledge can also be recorded where hands-on experience is absent. Link to assessed skills where applicable without requiring a rubric for every technology; experience duration remains distinct from confirmed proficiency.

Use existing experience and project sources rather than maintaining a second copy of the same history for each output. Project participation supplies context; the person's actual activities establish the experience described. CVs are employee-curated outputs built from these sources, alongside their use in professional-profile views and review preparation.

Technology profiles and [CV workflows](../product.md#expansion-opportunities) are non-core directions with no selected release scope. Duration calculation, overlapping/approximate periods, familiarity descriptions, maintenance/validation, visibility, technology naming, backend ownership and CV authoring details are deferred. They are not prerequisites for the core Growth design work.

## Completion claims

The employee explicitly submits a completion claim against an agreed roadmap objective, with a description and supporting evidence. The designated objective approver either accepts it or returns it for further work and resubmission. Where several assessors contribute, the [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions) apply; their judgments are brought together after individual assessment. This does not make every objective a formal performance review.

While acceptance is pending, the employee may revise the claim and submit a new revision. Preserve earlier submissions; the objective approver reviews the latest submitted revision. Draft saves remain separate from submission under the [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation). Existing judgments retain the evidence and assessor attribution on which they were based; revising a claim does not rewrite those judgments.

Objective completion is judged against its agreed work and evidence expectations. Judgments about demonstrated rubric points are retained independently. If an objective requires theory and practical application but only the theory is demonstrated, retain that judgment, return the claim for further work and keep the objective open. An objective limited to a course and discussion can be completed when that agreed work is accepted, while a practical rubric point remains a development gap.

Acceptance records completion of the objective. Record the specific rubric points, skills or other requirements assessed, including judgments retained when the objective still needs further work. Completion and assessment meanings are limited to the stated work and assessed requirements. Establishing an official performance review result requires the separate [review consolidation and approval](02-reviews.md#contributions-consolidation-and-approval).

Retain the exact submitted descriptions, supplied evidence versions and requirement context that each judgment used. Later note edits or corrections create attributable revisions rather than silently changing earlier accepted work. Identify external links as references and distinguish supplied or inspected content from sources the system could not inspect. A human may verify evidence through their own permitted access and record that judgment; neither a link nor a fluent description proves the underlying work happened.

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

AI-assisted roadmap and objective drafting is required for the [first deployed release](../release-scope.md#required-ai-workflows). From the employee's development gaps, prepare editable objectives with suggested activities and evidence expectations. Users review and edit the structured draft before the applicable self-tracking or agreement process.

AI support for reviewing completion claims is also required for the first release. Compare submitted evidence with the objective's agreed work and evidence expectations, identify supporting evidence, gaps or contradictions, and suggest verification questions. Project history, previous feedback and mentor interviews can support different parts of a claim within the approver's permitted context. Assistance can also turn unstructured notes into an assessment narrative. The designated objective approver makes the decision to accept or return the claim; explainable AI support and human judgment remain distinguishable.

Run coverage review on explicit request in v1, with a prominent action offered before completion submission. People can request it early and refine their work. Changed notes, evidence or rubric inputs mark the previous AI result outdated. AI coverage findings, employee submission, human objective acceptance and formal skill-level confirmation remain separate meanings. A positive AI finding confirms none of the business outcomes; submission and human decisions remain available without inference. Automatic triggers are deferred until actual use justifies them.

[Performance reviews](02-reviews.md#ai-and-historical-inputs) also require AI-assisted contribution and consolidation drafting. [Shared AI rules](../platform/02-ai-assistance.md) govern context selection, provenance, changed inputs and human authority across these workflows.

## Open questions

Detailed framework/tag-maintenance and baseline-confirmation permissions, assessment-capability maintenance, formal-review assessor eligibility, submission/return mechanics, reopening accepted work, comparison and carry-forward of changed requirements, XP conversion configuration, detailed mentor/coordinator permissions and module contracts remain focused design. Objective-approver independence/account eligibility, [specialist objective-approver access scope](#objective-approver-access), [mentor's wider roadmap readership](#mentor-access) and [coordinator overview with separate content readership](#coordinator-access) are agreed. Any special coordination policy for PIP-linked development work requires separate consideration under the [Personnel PIP rules](../personnel/02-performance-improvement.md); PIP case authority remains separate. Roadmap/objective drafting and explicit-request completion-claim review assistance are required for release. Detailed completion checks remain under review through [release scope](../release-scope.md); additional AI use cases require separate scope decisions.
