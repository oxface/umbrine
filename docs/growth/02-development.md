# Development, roadmaps and mentoring

## Framework and roadmaps

An organization defines skills, proficiency levels and a rubric for each level. A rubric usually includes theoretical expectations and often practical ones. Its narrative explanations can accompany specific assessable rubric points. Career requirements describe the expected skill levels for a role and seniority. Assessment history helps identify gaps toward a future position or gaps acknowledged when the current position was granted.

Skills belong to the organization. Named target profiles select skills and required levels, such as Backend Engineer/Senior, without requiring departments. Reuse one skill definition across the profiles that need it. Higher proficiency normally includes lower-level expectations; any exceptions must be explicit in the framework. Retain accepted coverage instead of requiring the same work again.

Level scales belong to individual skills. Basic/Good/Strong/Expert, language-specific proficiency labels and a single demonstrated-ability level can coexist; the portal's initial four levels are editable defaults. A profile can combine technical, interpersonal and language requirements through explicit references. A skill absent from a profile is not required by that profile; it has not failed an assessment. A non-applicable source level is not an attainable level to confirm. Preserve that qualification in the source/context rather than inventing an Expert requirement.

### Classification and assessment capabilities

Framework maintainers manage skill tags, optionally grouped into dimensions such as skill kind, technology and discipline. Hard/Soft are organization vocabulary rather than fixed product categories. Support multidimensional filtering without requiring a category hierarchy. Whether a skill is shared or specialized follows from its use in profiles, not a mandatory flag or a duplicate definition.

Each tag has a stable identity, a name and at most one optional group. Groups are named dimensions rather than nested categories or exclusive choices: a skill can carry several Technology tags as well as its Kind tags. Ungrouped tags share the Other tags filter dimension. Match any selected tag within a group and every selected group. Names within a group are unique irrespective of case; group names are also compared irrespective of case. V1 maintains groups through the optional label on each tag, without separate group records or group-management workflows.

Maintainers can rename, regroup or delete tags. Deletion removes the current tag assignments from skills, while retaining earlier classification history and published skill/profile requirements. It does not remove skills, alter proficiency or change a review's retained scope. Affected skills receive new versions so existing editors must reconsider stale classification changes.

In the skill editor, framework maintainers can request suggestions from the organization’s existing
tag catalogue. They review the explanation for each match and select the tags to add. Applying adds
those classifications immediately and retains current tags and the skill’s rubric. Maintainers can
also edit tags directly.

Tag filters help prepare target profiles and review scope. Publication or review initiation retains explicit skill selections and rubric revisions; later tag changes do not silently alter those requirements.

A linked person with **Manage own Growth roadmap** can maintain their own declarations in
**My assessment capabilities**. They can select published skills and existing tags. A tagged
area matches published skills with that current classification. Deleted tags and archived
skills are left out of current matches. These declarations express confidence in assessing an
area and give HR [advisory coverage during review setup](02-reviews.md#profile-based-setup-and-participant-suggestions).
Existing permissions and assignments govern who can assess. Personnel skill standing comes
from confirmed assessments.

The person can optionally attach their confirmed skill outcomes, confirmed practical experience or
their own assessor contributions from closed performance reviews. An attachment records the source
type, skill, rubric revision and date. Assigned HR sees the summary when its exact skill matches
a declaration in the review scope. Reading the underlying review still requires its existing access.
The person can remove a reference at any time. Project stack history and formal validation of the
declaration remain later work.

### Framework publication

Authorized framework maintainers prepare drafts and publish skills, skill-level rubrics and career requirements directly through explicit publication. A separate approval step is deferred until a concrete need justifies it. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) and [definition history](../platform/02-data-and-content.md#historical-definitions-and-removal) preserve the distinction between draft content, published revisions and revisions already assigned to work.

V1 framework setup uses manual entry and copy-paste directly into the skill, rubric and profile fields. There is no separate original-source-text field in the product forms. Growth framework file uploads, spreadsheet/CSV imports and inferred document imports are not required for v1; organization-specific loading can be performed manually or by later migration tooling. Keep substantive pasted wording intact in the structured definition and its retained edit history. Optional AI assistance can propose structure, boundaries, tags and profile selections; it must preserve substantive wording, qualifications and examples. Rewriting requires an explicit user request and review before application. Ambiguous source-to-rubric mappings remain visible for the maintainer to resolve. Manual structuring and publication must work without inference.

Maintainers can delete a skill that has never been published. Its draft and current classifications are removed atomically, with a retained audit snapshot. Published skills use reversible archiving: archived skills leave active lists and new-selection pickers, while published revisions and explicit existing profile/roadmap references remain readable. Restore a skill before changing its draft or classification. All lifecycle writes require maintenance authority and the observed version.

Rubric and catalogue changes can prompt a [targeted performance review](02-reviews.md#review-scope-and-occasions) of affected requirements. Publishing changed definitions preserves historical assessment meanings; it does not automatically establish an employee's proficiency against the changed framework.

### Roadmap planning and agreement

A roadmap belongs to a person and selects relevant gaps and custom objectives, such as gaining production experience administering Kubernetes. A person can retain several roadmaps within an organization, with at most one active. **My roadmap** is a shortcut to that active record, using the same workspace and model as other roadmaps. **Roadmap history** lists active and closed plans; **Change history** retains edits within one plan.

The employee explicitly closes an active roadmap before starting another. Closing makes the plan, objectives and assessments read-only and retains unfinished work, notes, evidence, submissions and decisions in their original context. Pending objective agreement or completion requests must be resolved first. Starting another roadmap does not copy or move the earlier plan’s objectives, provisional baselines or evidence. It seeds starting levels from the latest approved skill standing, retaining the exact rubric revision, approval date and review provenance; withdrawn levels are omitted. Later approval does not rewrite an existing plan. Mentoring and reader assignments belong to the person and continue to govern access to their retained plans.

 Optional dated planning periods and per-objective deadlines organize the work without requiring a known PPR date. Reviews use relevant roadmap work without ending the roadmap or requiring unfinished objectives to be recreated. Each objective has planned activities and evidence expectations; active roadmaps can be refined during development.

An employee can plan, record notes and mark work self-completed before an objective approver is assigned. Self-completion remains explicitly self-reported: it does not create accepted rubric coverage or a confirmed skill level. An approver or later review can assess the existing work without requiring it to be recreated.

Ordinary roadmap work is coordinated by the mentee and mentor through explicit, scoped Growth permissions. It does not require HR coordination. A manager can participate where useful to align development priorities with the person's assigned project, subject to the relevant Growth permissions. This involvement does not automatically grant objective-approval authority or private assessment readership.

For the human-accepted objective workflow, planned work and evidence expectations require explicit agreement from any one eligible roadmap assessor, often a mentor. Other assessors need not approve the same request; formal PPR supplies the separate independent contribution and consolidation process. Agreement is recorded independently per objective. Draft additions can continue without holding up agreed goals, and substantial changes to an agreed objective require renewed agreement on that objective. Planning agreement and acceptance of completed work are separate decisions. The [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation) apply while preparing or refining objectives.

Shared roadmap records include saved notes, adopted assistant output and submitted evidence according to their assigned participants' scoped read permissions. Applied content follows its business record's readership. An author's assistant conversation remains private under the [shared conversation rules](../platform/02-ai-assistance.md#conversation-visibility); record access does not expose unapplied proposals or private dialogue.

### Starting from previous assessments

Employees can record earlier skill ratings, dates and sources in **Previous assessments** and use them as provisional inputs for planning. From a dated, recorded assessment the employee can share one rated skill and its evidence for independent confirmation. The rest of the assessment stays private. In **Baseline confirmations**, the employee’s currently assigned HR reviewer needs the **Confirm assigned historical skill baselines** permission and selects the specific published skill revision and level supported by the source. An employee cannot confirm their own baseline.

A previous full-level rating establishes only what its source confirms. Do not fabricate individual rubric-point findings or evidence that the prior assessment never recorded. Preserve unknown detail and external provenance separately from native Umbrine review actions. Growth retains the decision, original source rating and supporting skill evidence. Personnel presents the resulting level under its [confirmation rules](../personnel/02-people-and-relationships.md#confirmed-skill-levels). An unconfirmed share expires when its source is opened for correction. A confirmation already made retains the shared snapshot and its attribution.

## Mentoring and approver assignments

An authorized Growth coordinator creates and changes mentoring assignments directly. Mentoring relationships can continue across project assignments. Human-accepted objectives require their own [agreement on planned work and evidence](#roadmap-planning-and-agreement); self-tracked work remains distinct.

The coordinator also manages explicit read-only roadmap participants, such as PMs, TLs or HR partners. Several mentors and readers can be assigned to the same employee. Employees can see their roadmap participants but do not add or remove them themselves. Assignment and the applicable Growth read permission are both required; a job title, Personnel HR relationship or technical administrator role does not automatically share a roadmap. Read-only participation does not confer editing, feedback-publication or objective-approval authority.

The coordinator assigns independent assessors once for a particular roadmap. Each assigned assessor can agree planned work or accept/return a submitted completion for any objective within that plan. Mentoring support, readership and objective decisions remain separate responsibilities. Being a mentor is optional; a mentoring relationship alone supplies no decision authority.

The assessor must be someone other than the employee, with an active organization account linked to an applied Personnel person and the objective approval permission. The coordinator can add only eligible, authorized assessors. Live eligibility and permissions are checked again on reads and decisions; assignment does not grant permission. Self-tracking remains available when no assessor is ready.

Removing or replacing an assessor preserves valid agreements, pending submissions and earlier decisions. Unchanged work does not need to be agreed or submitted again. Another eligible assessor can handle the next step or resubmission. Substantive changes to planned work or rubric references still require renewed agreement.

### Objective approver access

Assessor access covers the explicitly assigned roadmap and its ordinary saved objectives, notes, evidence, review records and referenced definitions. It does not extend to another roadmap, private assistant conversations, unapplied proposals, external historical assessment source documents or private HR/formal-review feedback. Closed roadmaps remain read-only. New roadmaps need new explicit assignments; prior objective-specific designations are not converted into broader authority.

An assessor sees only the participants of their own assigned roadmap: the employee and that roadmap's assessors. The employee's person-wide mentor and reader roster is not part of a plan's participants, so a plan-only assessor does not see it. Mentors and readers with the Growth read permission see that roster through their own person-wide relationship; a person who is both an assessor and such a mentor or reader keeps it.

### Mentor access

An assigned mentor or reader with the Growth read permission can follow the employee's active and retained roadmaps. This person-wide relationship continues across roadmap changes. Decision authority additionally requires an assessor assignment for the particular roadmap and approval permission.

Active membership and source-specific evidence permissions still apply. Mentoring access preserves restrictions on private HR information and the [assessment feedback-release boundaries](02-reviews.md#assessment-stages); it does not independently grant access to formal review feedback.

### Coordinator access

Authorized Growth coordinators manage mentoring, reader and roadmap-assessor assignments. Their assignment overview contains roadmap dates/status, pending-review counts, assignment versions, assessor identities and readiness. It does not expose roadmap titles, objectives, notes, claims or evidence. Detailed content requires separate readership or assessor admission. Technical administration alone confers neither coordination nor content access.

### Roadmap assessor simplification

The employee and assessors identify objectives by their titles. Coordinators select the employee's roadmap by creation date and status, without an objective-by-objective technical-reference exchange. Skill/tag capability declarations remain advisory; they do not form a skill-by-skill authorization matrix.

Any one assigned eligible assessor may decide. The first valid decision resolves the exact pending request/submission revision for all assessors. Retain the actual actor, source snapshots and explanation. Competing or stale decisions must reload rather than overwrite an existing decision. There is no separate claim/reservation step or requirement for unanimous approval.

For example, Alex has Morgan and Taylor assigned to roadmap A. Morgan agrees an objective. Alex submits completion evidence, and Taylor accepts it. Both decisions retain their actual actors; Morgan need not approve Taylor's acceptance. Neither assessor automatically receives authority for Alex's next roadmap B, while Morgan's separate mentoring relationship can continue to provide history access.

Objective acceptance, accepted point findings and officially confirmed skill levels remain distinct. This assignment model does not introduce formal PPR or update Personnel proficiency. The [global Help guides](../platform/02-product-help.md) explain assignment, agreement, submission, return and coverage, with contextual links from the workspaces.

## Rubric coverage

All consumers use the published inheritance choice consistently. Opting out of lower-level
requirements excludes both lower-level rubric points and their numeric XP gates from that level;
planning, coverage, level confirmation and XP views must agree on the applicable requirements.
Written lower-level exceptions require human interpretation; they do not automatically include
every lower-level point or its XP threshold. A selected point applies only to its own level.

A roadmap can plan coverage of all or selected points within a skill-level rubric. An objective can target points from one or more rubrics, including different skills. One objective may address several points, and one point may require work across several objectives or activities. Planned activities and evidence expectations explain how the employee intends to address those points.

An eligible roadmap assessor records which points the evidence demonstrates and which remain gaps. Existing judgments can be reused under the [assessment reuse rules](#assessment-reuse). The [completion rules](#completion-claims) distinguish those judgments from completion of the objective's agreed work.

A per-skill progress view gathers linked objectives, notes, evidence, findings and remaining gaps. Record work once and link its findings to each relevant requirement instead of copying it into separate skill boards.

## Rubric revision changes

The [shared history rules](../platform/02-data-and-content.md#historical-definitions-and-removal) keep an objective on its assigned rubric revisions when newer definitions are published. Explicitly adopting a newer rubric revision restarts agreement and completion review for that objective. Preserve its prior attempts, evidence and judgments. Other objectives retain their existing revisions and state, including completed work.

A roadmap can therefore contain objectives using different rubric revisions. When work spans objectives, retain the requirement context of each contribution and apply the [assessment reuse rules](#assessment-reuse) when considering it against another revision. Updating one objective does not establish equivalence between changed requirements elsewhere.

## Practical experience

Knowledge and practical application are assessed separately where useful. Practical experience records periods, frequency of use, responsibilities, context and evidence. Duration alone does not establish depth: daily use differs from a few isolated tasks over the same period. Experience can come from an internal project, a previous employer or other work. External experience needs a fuller description when no company project reference exists.

Experience should be reusable across skill criteria and proficiency levels so employees work on the remaining gaps. An organization may express practical-experience thresholds numerically, including XP, using its own conversion policy. Retain the underlying active-use description and evidence alongside the number. For example, roughly one XP per six months of active use is organization policy, not a product constant.

Practical experience remains a human-assessed claim. Period, frequency, responsibilities and evidence support the judgment; project tenure alone does not establish active use. Time Reporting and precise hour accounting are not prerequisites. The applied policy configures conversion; a numeric threshold does not allow AI to confirm that experience occurred.

### Active-use estimates and XP confirmation

Practical experience uses employee-maintained records independently of a
roadmap. A record describes the work context, dates, frequency, responsibilities and evidence, with
an estimated number of active-use months for each selected skill. One work context can support
several skills; the estimates can differ. Recording work or completing an objective confirms no XP.

An explicitly applied organization policy defines active-use months per XP. Six months per XP is
an initial form suggestion, not a product-wide conversion rule. Policy revisions are retained;
later changes do not recalculate an already approved review's XP.

An estimated active-use amount is treated as evenly distributed over its stated inclusive dates.
Calendar months use their actual lengths. For the same skill, overlapping records use the highest
active-use rate on each day rather than adding rates. Separate skills accumulate independently.
Split records into distinct periods when frequency changes or work stops. Totals are estimates,
not proof that activity occurred, and do not accrue automatically merely because time passes.

PPR includes explicit experience snapshots and their source versions. Assessors discuss the
claims through ordinary contributions; the consolidator explicitly selects which sources support
the proposed confirmed XP. Final PPR approval confirms that exact calculation and policy revision.
Consolidators can review previous and proposed totals with supporting records and explicitly apply selected XP proposals in bulk. Preparation preserves assessment text; later source changes require a deliberate refresh. There is no separate mentor XP-approval workflow. Retaining earlier XP remains distinct from
confirming a new total. Updated or archived experience records cannot rewrite closed results.

Roadmaps distinguish estimated claimed experience from approved XP when displaying numeric
requirements. Meeting an XP threshold does not automatically satisfy a rubric point or confirm a
skill level. Human assessment still considers the required scope, practical depth and evidence.

### Technology knowledge and experience

The [Personnel technology entries](../personnel/02-people-and-relationships.md#technology-experience) support reusable professional experience for expert discovery independently of performance reviews. Broader technology knowledge, review integration and employee-curated CVs remain design work. An entry can describe the technology and activity, such as "Kubernetes cluster maintenance: about four years", with periods of use, frequency, responsibilities, recency and supporting context. Knowledge can also be recorded where hands-on experience is absent. Link to assessed skills where applicable without requiring a rubric for every technology; experience duration remains distinct from confirmed proficiency.

Use existing experience and project sources rather than maintaining a second copy of the same history for each output. Project participation supplies context; the person's actual activities establish the experience described. CVs are employee-curated outputs built from these sources, alongside their use in professional-profile views and review preparation.

Broader technology profiles and [CV workflows](../product.md#expansion-opportunities) are non-core directions. Duration calculation, overlapping or approximate periods, differentiated familiarity levels, broader visibility and CV authoring are deferred.

## Completion claims

The employee explicitly submits a completion claim against an agreed roadmap objective, with a description and supporting evidence. Any one assigned eligible assessor either accepts it or returns it for further work and resubmission. Another assessor may handle a later resubmission. The [independent contribution rules](../platform/02-shared-conventions.md#independent-assessment-contributions) apply separately to formal performance review; ordinary objective decisions do not require consolidation or unanimous approval.

While acceptance is pending, the employee may revise the claim and submit a new revision. An unsent completion draft is private to the employee: assigned assessors and shared-roadmap readers see only submitted claims, never the autosaved draft text, and assessor assistance excludes it too. The one exception is a coverage report the employee explicitly attaches: it shows the draft description it analyzed and is marked outdated when that draft changes. Preserve earlier submissions; the objective approver reviews the latest submitted revision. Draft saves remain separate from submission under the [shared draft rules](../platform/02-shared-conventions.md#drafts-and-validation). Existing judgments retain the evidence and assessor attribution on which they were based; revising a claim does not rewrite those judgments.

Objective completion is judged against its agreed work and evidence expectations. Judgments about demonstrated rubric points are retained independently. If an objective requires theory and practical application but only the theory is demonstrated, retain that judgment, return the claim for further work and keep the objective open. An objective limited to a course and discussion can be completed when that agreed work is accepted, while a practical rubric point remains a development gap.

Acceptance records completion of the objective. Record the specific rubric points, skills or other requirements assessed, including judgments retained when the objective still needs further work. Completion and assessment meanings are limited to the stated work and assessed requirements. Establishing an official performance review result requires the separate [review consolidation and approval](02-reviews.md#contributions-consolidation-and-approval).

Retain the exact submitted descriptions, supplied evidence versions and requirement context that each judgment used. Later note edits or corrections create attributable revisions rather than silently changing earlier accepted work. Identify external links as references and distinguish supplied or inspected content from sources the system could not inspect. A human may verify evidence through their own permitted access and record that judgment; neither a link nor a fluent description proves the underlying work happened.

## Objective cancellation

The employee requests cancellation of an unfinished objective that was previously agreed and
gives a reason. Any currently assigned assessor with objective approval permission can confirm it
or keep the objective open with a decision note. The employee can withdraw the request. While it
is pending, changes to the objective and other review decisions pause. Declining or withdrawing
restores the same prior agreement or completion work.

Confirmation records both actors and the original request reason. It preserves prior work,
evidence, partial assessments and history. End the objective's pending inbox actions and reminders under the [shared personal-work rules](../platform/02-personal-work.md#notifications-and-reminders). Cancellation ends the objective without recording completion; returning a claim instead keeps it open for further work. Retained judgments keep their original assessed scope and attribution under the [assessment reuse rules](#assessment-reuse).

## Inbox handoffs

Use the [shared personal-work conventions](../platform/02-personal-work.md) for these Growth handoffs:

| Explicit transition | Personal inbox work |
| --- | --- |
| Employee requests agreement on an objective | An assigned eligible assessor reviews the planned work and evidence expectations. |
| Employee submits a completion claim | An assigned eligible assessor reviews the submitted claim. |
| Employee requests cancellation | An assigned eligible assessor reviews the cancellation request. |
| Objective approver returns a claim | The employee follows up on the returned work and prepares resubmission. |

Agreement requests and completion submissions send a notice to each eligible assigned assessor.
A returned agreement or completion claim sends a notice to the employee. These notices appear in
**Employee → Notifications** and arrive by managed email for accounts with verified sign-in
addresses. Each links to the relevant Growth workspace. Saving a draft preserves the current
notice. A resubmission starts a new one, and a decision or loss of eligibility clears obsolete work.
Email omits the submitted material and decision explanation. [Shared notification rules](../platform/02-personal-work.md#notifications-and-reminders)

## Assessment reuse

An accepted rubric-point or skill assessment can satisfy the same unchanged requirement in a later roadmap, allowing the person to focus on remaining gaps. Retain the assessed requirements, supporting evidence, assessor and assessment date. Changed requirements require deliberate consideration; similar names or level labels do not establish equivalence automatically.

A later performance review [automatically carries accepted judgments into matching unchanged requirements](02-reviews.md#review-input-assembly), while retaining its own consolidation and human approval for new full-level confirmations. Carrying an assessment into another roadmap does not automatically approve a later review.

## AI assistance

AI-assisted roadmap and objective drafting is required for the [first deployed release](../release-scope.md#required-ai-workflows). From the employee's development gaps, prepare editable objectives with suggested activities and evidence expectations. Users review and edit the structured draft before the applicable self-tracking or agreement process.

AI support for reviewing completion claims is also required for the first release. Compare submitted evidence with the objective's agreed work and evidence expectations, identify supporting evidence, gaps or contradictions, and suggest verification questions. Project history, previous feedback and mentor interviews can support different parts of a claim within the approver's permitted context. Assistance can also turn unstructured notes into an assessment narrative. An assigned eligible assessor makes the decision to accept or return the claim; explainable AI support and human judgment remain distinguishable.

Run coverage review on explicit request in v1, with a prominent action offered before completion submission. People can request it early and refine their work. Changed notes, evidence or rubric inputs mark the previous AI result outdated. AI coverage findings, employee submission, human objective acceptance and formal skill-level confirmation remain separate meanings. A positive AI finding confirms none of the business outcomes; submission and human decisions remain available without inference. Automatic triggers are deferred until actual use justifies them.

[Performance reviews](02-reviews.md#ai-and-historical-inputs) also require AI-assisted contribution and consolidation drafting. [Shared AI rules](../platform/02-ai-assistance.md) govern context selection, provenance, changed inputs and human authority across these workflows.

Removing a source from a Growth assistant conversation means it is never sent to inference again in that conversation. This applies to roadmap, objective, skill, job-profile and skill-tag drafting, completion and submitted-claim coverage, and performance-review drafting and coverage. When the selected or admitted sources change (for example, progress deselected from a completion claim, a target profile removed from the roadmap or an assessor removed from a review), the next refinement drops the earlier proposal and every earlier turn and continues from the current selection only. The author still sees the full conversation history; it is not resent to the model ([implementation](03-assistance-implementation.md#runtime-privacy-and-adoption)).

PPR offers an optional, prominent **Check coverage** before self-assessment submission and during consolidation. It checks every applicable selected rubric requirement, including inherited requirements, for written support, partial support, missing support, conflicts or unclear information, with exact source quotations and concrete follow-up questions. XP sufficiency comes from native policy calculations and remains distinct from practical depth. A check makes no assessment edit or confirmation and never blocks submission.

Checks remain author-private unless their report and analyzed saved material are explicitly attached. Self-reports follow contribution disclosure; consolidation reports follow combined-result visibility. Conversations and private instructions are never attached. Changed assessment text, selected XP sources, included evidence or applicable rubrics make a retained report outdated. The same work context can support several criteria without duplicate experience entry.

## Open questions

Reopening accepted work and deliberate carry-forward against changed requirements remain design
work. Detailed notification and reminder timing and preferences remain with
[personal work](../platform/02-personal-work.md). Technology profiles and project/time integration
retain their [scope boundaries](02-first-use-scope.md).

Current framework, mentor/reader, coordinator and roadmap-assessor permissions and source/version
checks are recorded in the implementation guides. Formal review eligibility, returns and source
adoption follow [native PPR](03-performance-reviews-implementation.md); broader coordination and
source ingestion remain with the [review questions](02-reviews.md#open-questions). PIP-linked
coordination requires separate consideration under [Personnel PIP rules](../personnel/02-performance-improvement.md).

Required roadmap/objective drafting and completion-claim assistance are implemented. Their
usefulness and business acceptance remain deferred until real-life use; additional AI workflows
need separate scope decisions under [release scope](../release-scope.md).
