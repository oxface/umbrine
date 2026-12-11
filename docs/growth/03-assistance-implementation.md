# Growth drafting and coverage assistance

Growth owns source admission, prompts, typed proposals, validation and business effects. The shared
[inference guide](../architecture/implementation/03-inference-evals-implementation.md),
[persistence guide](../architecture/implementation/03-agent-persistence-implementation.md) and
[pinned MAF API reference](../architecture/implementation/03-agent-framework-api.md) own execution.
Manual planning, assessment, publication and approval remain available without inference.

## Runtime, privacy and adoption

`GrowthDraftRuntime` composes the native `ReviewedAgentWorkflow`, organization allowance,
reduced EF working history, append-only native checkpoints and complete private visible transcript
for planning, objective and PPR assistance. Each conversation retains organization, author, target,
selected published references, source stamp and native execution head. Graph/agent/executor identities,
request types and checkpoint versions follow the shared compatibility policy; graph reuse must not
change Hiring's current checkpoint contracts. Growth conversations, history and checkpoints are retained
indefinitely in v1, with no purge ([retention](../architecture/implementation/03-agent-persistence-implementation.md#retention-and-erasure)).

Every read, turn, refinement and adoption checks live ownership or the workflow's assignment and
capability. Conversations, instructions and unapplied proposals remain author-private. Mentoring or
whole-roadmap readership grants no access to another person's dialogue. PPR context obeys normal
stage disclosure; private peer drafts never enter another participant's context. Historical HR
assessment documents do not enter an objective assessor's context. URLs remain unfetched references.

Private conversation writes use a tenant/author-qualified NOWAIT lock. Provider calls hold no business
source lock. Failed turns roll back provisional checkpoint/history/proposal changes. A denied or failed
initial planning or review-draft generation records the failure and supersedes the author's earlier
failed initial attempts for the same target only if the author still has source access after waiting
for the target's failure-retention lock. Only one stays `failed`; superseded attempts are
`discarded` and excluded from the latest-conversation read, but their instructions remain stored
([persistence rules](../architecture/implementation/03-agent-persistence-implementation.md#visible-conversation-and-progress)).
The remaining failure is a fallback, so it never hides the last usable draft. A denied or
failed refinement of planning, review-draft and objective conversations records its failure in a separate
transaction: the conversation keeps its status and selected proposal, its version advances, and the
transcript keeps the instruction followed by a `failed` activity entry. After the provider
turn, generation and refinement re-admit the author through the same source admission before the
proposal commits, so access revoked during the turn rejects it without retaining a proposal. Apply locks the
conversation and business target in its ordinary lock order, reauthorizes, compares source fingerprints
and observed versions, then restores the native pending request using a client that cannot invoke
inference. Business content, native adoption and audit commit atomically through the same domain save
cores as manual forms. Apply/Discard invoke no inference; stale sources and repeated adoption conflict.
Refinement deliberately captures current saved sources.

Retained model context is bound to the source snapshot it was built from. Planning (planning,
skill, job-profile and skill-tag drafts), objective assistance (objective drafting, completion and
submitted-claim coverage) and performance-review assistance (preparation, contribution,
consolidation and both coverage checks) select it through `GrowthRefinementContext`: a refinement
resumes the selected checkpoint/working history, whose assistant turns hold the previous proposal,
only while the conversation's recorded source fingerprint equals the one captured for the current
turn. Otherwise it starts a fresh native session from the currently admitted and authorized input,
without the previous proposal or earlier turns, and records the new fingerprint. Deselected or
removed sources therefore cannot return to the provider through history or a carried-forward
proposal: for example progress removed from a completion claim, a deselected target profile, an
assessor removed from a review or a definition, assessment or record that left the selection.
Size reduction is not an authorization filter. The visible transcript keeps every turn and is
never replayed to the model; a restart keeps the conversation's captured deployment and, like a
resume, conflicts when the conversation's workflow version is no longer current.

Adoption creates editable content or explicitly shares an advisory report. It never requests agreement,
submits an assessment/claim, creates a human finding, confirms XP/levels, publishes a definition,
advances a stage or approves work. Closed targets and accepted/cancelled objectives retain readable
reports but admit no assistant writes. Later business changes mark retained reports outdated without
rewriting the analyzed sources or original result.

## Planning and skill drafts

`PlanningDraftAgent` handles provisional starting levels, objectives for selected development gaps
and unpublished skill rubrics through one native reviewed-draft graph. Its typed domain adapters own
proposal persistence and validation.

Baseline inputs include published skills, the employee's provisional ratings, approved standing and
recorded historical assessments. Unnecessary original document text, reported totals and overall
conclusions are omitted; explicit pasted assessment facts can be supplied privately. Proposals cite
observed history/standing/baseline references or the supplied request. Unknown dates, levels and mappings
need clarification. A target is no evidence of attainment; generated ratings remain provisional and
cannot claim a native approved-review source identity. Apply merges selected skills, preserving
unselected ratings and plan metadata.

Objective planning admits selected published skill/level references, dates, target, provisional ratings,
approved standing and existing objective titles/requirement links; unrelated objective notes stay out.
It uses the shared framework requirement expansion for inherited levels and explicit exceptions.
Planning and objective drafting read the employee's own saved roadmap plan, including its free-text
roadmap notes. Those notes are admitted input in the same way as the saved objective fields; they
belong to the person who asks and reach no other participant.
Selected proposals append through `MyRoadmap` with ordinary requirement validation and audit, without
progress, findings or agreement requests. Users edit the saved objectives before requesting agreement.

Skill drafting requires an active editable revision. It preserves substantive wording, examples,
qualifiers, stable keys and the selected level scale unless the user requests a change. Raw source
text is not part of the agent input or proposal; the server preserves it on the stored revision.
`Skills.SaveDraftCoreAsync` handles manual and assisted draft saves; publication keeps
its existing validation and explicit decision. File imports, tags and target-profile agents are not
introduced by skill drafting.

`RoadmapStartingLevels` reads the same `IConfirmedSkillLevels` projection as Personnel. Creating a new
roadmap copies current non-withdrawn levels with exact rubric revision, original approval date and
review reference. It never copies a preceding plan's provisional ratings, revives withdrawals or
invents point findings. Later approvals do not rewrite existing plans. Ordinary saves retain approved
provenance only for an unchanged retained rating or an exact current approved snapshot.

## Job profile drafts

A framework maintainer can ask for a proposal against the current editable job profile. The native
reviewed-draft graph uses only the profile draft and the organization's current published skill
catalogue with exact rubric revisions and level keys. An exact requirement already pinned in the
draft can be retained. Questions identify notes the assistant could not confidently map. The model's
output stays label-free; the server attaches each proposed requirement's exact skill name and level
label from the captured catalogue and the draft's resolved requirements, without another read.

Proposal generation and refinement remain private. Apply rechecks the profile version, captured
catalogue and exact admissible requirements. It saves through the ordinary profile draft operation
and leaves publication as a separate decision. The job profile graph has its own agent and workflow
identity.

## Skill tag suggestions

The native reviewed-draft workflow takes the current saved skill definition and unassigned tag
identities, names, groups and versions from the same organization. Raw source text is omitted.
The author can refine suggestions in a private conversation. The server resolves labels from the
catalogue and checks the skill and source versions again before applying selected additions through
the ordinary audited classification write. Applying preserves existing tags, skill wording and
publication status. Manual classification remains available.

## Objective drafting and claim coverage

`IMyObjectiveAssistance`, `IAssignedObjectiveAssistance` and `ISharedObjectiveAssistance` enforce their
own resource boundaries. Objective drafting admits saved fields, exact published requirements,
selected target profile and provisional starting levels. Only selected fields are adopted; proposals
cannot generate or replace progress and evidence.

Employee completion assistance analyzes the retained agreement, saved description and selected saved
progress. It can prepare a description and check each applicable requirement for written support,
gaps, contradictions or insufficient information, with verification questions. Written support does
not verify that the work happened.

Each independent assigned assessor has a separate conversation using the exact immutable submitted
claim/agreement, their published requirements and eligible earlier human findings. Unsent employee
descriptions and changed current notes are excluded, because the unsent completion draft is private
to the employee until submitted (the ordinary review reads withhold it from assessors and readers
as well). A suggested comment can fill the ordinary local
decision draft; acceptance/return and findings still require the explicit human review operation.
A new submission or responsibility change requires a fresh check.

Whole-roadmap readers see only explicitly attached reports. Attachment retains the analyzed description,
notes, evidence, exact requirement descriptions, attribution and execution provenance. The prompt revision
comes from the selected committed proposal's transcript entry, not a later failed refinement or the prompt
running at Apply. The private conversation and unapplied descriptions/comments remain excluded. Apply may
save selected objective edits, a completion draft and an optional advisory attachment atomically. Changed
dependencies prevent adoption. Saved reports retain the original source meaning through later edits.

## PPR recorded-work preparation and coverage

**Prepare from recorded work** explicitly includes permitted roadmap and experience snapshots.
Self-assessment preparation fills only missing narratives, preserving human edits. Included claimed XP
is shown separately from previous confirmed totals. Eligible new/edited complete experience records
produce a refresh notice only for readers permitted to see them; refresh is explicit sharing.

Consolidators preview previous XP, retained policy, proposed active months/XP and supporting records,
then explicitly apply selected proposals in bulk. The server calculates from included record versions,
counts same-skill overlap once and rejects stale fingerprints or review/consolidation versions. Apply
preserves assessment text and level decisions. Only final PPR approval confirms selected experience.

Source selection retains the highest recorded version of each experience record, independently of its
end date. Distinct point findings from one objective remain distinct sources; deduplicating a repeated
snapshot must not discard another finding from that objective. Self-preparation and coverage use the
same retained-source selection rules.

Self-assessment and consolidation offer optional **Check coverage**, with Not checked, Checked or
Outdated status; submission never depends on a check. Checks cover every applicable selected rubric
requirement. Framework expansion supplies inherited requirements and explicit exceptions consistently
for planning, objective coverage, PPR coverage, full-level gates and XP views. An opt-out of lower-level
inheritance excludes both its lower-level points and their XP gates; no prose-based equivalence is inferred.

Reports distinguish written support, partial support, missing support, conflicting information and
unclear material. Citations must quote admitted saved material exactly for the same skill or overall
conclusion, with concrete follow-up questions. Native policy calculations supply XP requirements;
included claims, proposed confirmations and prior confirmed XP stay separate from practical depth.
One work context can support several skills/requirements; revisions of the same record are history,
not independent activity.

Self-checks use saved assessments and explicitly included evidence. Consolidation checks compare the
proposed result with disclosed submitted assessments and retained sources. **Attach report** explicitly
shares only the report, analyzed saved material and execution provenance. Self-reports obey contribution
disclosure; consolidation reports obey combined-result visibility. Attachments are append-only and
atomic with audit/native adoption. Attaching rechecks live responsibility and source fingerprints under
the review lock, with no provider invocation. It makes no assessment edit, XP selection or submission.

## Workspace and verification

Planning starts from selected gap rows, baseline editors or skill editors; objective assistance opens
within its existing workspace. Shared `AssistantPanel`, `RecordPanel`, rubric/reference views and
checkboxes render proposals/history. Rows/fields are opt-in; changing selected inputs requires a new
proposal. Unsent instructions use the shared unsaved-work guard. Busy panels cannot close during a
turn/adoption. Unsaved/failed business edits block assistance until resolved; applying freezes the
relevant form without replacing concurrent manual edits.

Disposable database tests cover restored refinement/adoption, source freshness, ownership/revocation,
immutable submissions, stage privacy, exact quotation/reference admission, invalid generated progress,
atomic rollback, closed targets, bulk preparation, allowance and next-roadmap provenance/withdrawals.
Native tests cover cumulative expansion and explicit inheritance exceptions. Playwright journeys cover
selective planning, unpublished skill drafting, objective/review workspaces and report freshness.

Microsoft evaluation suites `growth-planning`, `growth-objective-assistance` and
`growth-performance-review` separate deterministic/domain checks from semantic judging and include
expected-negative calibration controls. Objective offline checks use `pnpm exec nx run repository:evals-offline:objectives`.
Live runs are explicit and call-budgeted. Bounded PPR coverage evaluations and judge calibration supply
evidence for those checks; deterministic fixtures do not establish model quality, and usefulness across
all assistant workflows remains unestablished. Business acceptance is deferred until a real-life case
is available, such as a representative employee roadmap.
