# Technical dependencies for the employee–mentor loop

Design map for the [selected journey's business actions](02-first-internal-journey.md#selected-outcome). Its scope is the ordinary objective/completion transitions; [current workflow design includes AI-assisted drafting](02-first-internal-journey.md#assistance-sequence). Existing decisions remain in their linked authoritative documents. The [personal roadmap increment](03-personal-roadmap-implementation.md) delivers manual self-tracking. Human-agreement/completion-claim interface needs remain design work, not completed research or implemented contracts.

## Settled baseline

Growth owns [objective agreement, completion claims and judgments](02-development.md), including [coordinator-managed assignments and approver handover](02-development.md#mentoring-and-approver-assignments). The [module/host architecture](../architecture/03-structure-and-stack.md#modules-contracts-and-hosts) already establishes module-owned persistence, Contracts and thin host endpoints. The selected stack and repository shape do not need another decision for this journey.

## Reusing Hiring mechanisms

Use the delivered Hiring patterns as implementation evidence for stable definition identities and published revisions, optimistic editing, retained assessment inputs, explicit publication/application and source-version checks. Keep Growth skills, objective judgments and formal review outcomes in Growth-owned aggregates and permission-aware contracts; similar labels do not make them Hiring criteria or interview reports.

Reuse the existing shared inference allowance, Microsoft Agent Framework execution, persisted private conversations/checkpoints and assistant UI mechanisms. Growth owns its prompts, context selection, typed proposals, domain validation and business effects. The [inference implementation guide](../architecture/implementation/03-inference-evals-implementation.md) and [API reference](../architecture/implementation/03-agent-framework-api.md) govern agent implementation; [authoring composition](../hiring/03-authoring-composition.md) records the delivered reuse pattern.

Hiring's delivered independent report publication does not supply Growth's staged contribution collection, coverage resolution, focused returns or human consolidation. Those need Growth-specific design. Do not introduce a shared Hiring/Growth assessment aggregate or general review engine merely because both use rubrics and assisted drafts. Definition-revision adoption and focused contribution returns also remain distinct operations under their owning business rules.

## Actors and authorization checks

These are business responsibilities, not a selected fixed-role implementation. [Assignment does not itself grant authorization](../platform/02-personal-work.md#product-defined-actions); resource permissions and business-state checks must both hold.

| Actor | Work in this journey | Checks the design must express |
| --- | --- | --- |
| Employee | Prepare/self-track objectives, seek agreement, submit/revise completion claims | Acting for the correct linked person; distinguish self-completion from accepted work; permitted objective, agreement, claim revision and transition state. |
| Baseline confirmer | Confirm an externally sourced starting assessment | Source/date/rubric mapping, scoped confirmation permission, independent actor by default and external provenance without invented native review history. |
| Mentor | Follow the assigned mentee's roadmap across objectives and completion claims | Mentoring assignment plus relevant Growth read permission; source-specific restrictions and review-feedback boundaries; objective approval still requires its separate designation and permission. |
| Objective approver | Agree planned work; accept or return claims | Designation for this objective plus approval permission; relevant agreement and submitted claim revision; permitted evidence access. |
| Growth coordinator | Assign/change mentors and objective approvers; follow assignments and pending-work status | Permitted coordination scope and assignment-management authority; eligible participants; detailed roadmap/evidence reads need separate permission; pending work continues under the agreed handover rules. |
| Framework maintainer | Prepare/publish definitions used by the objective | Framework-maintenance/publication permission; published revisions remain distinct from drafts and from revisions already adopted by objectives. |

Every protected operation also needs trusted organization context, active membership and applicable [capability availability](../platform/02-organizations-and-access.md#independent-capability-controls). Technical membership/configuration administration does not confer private Growth access. The [mentoring increment](03-mentoring-implementation.md) defines mentor/reader grants, eligibility and authorized queries. Baseline-confirmation and objective-approver policy/contracts remain focused design.

## Module interfaces to design

Module names below express ownership already documented; exact packaging of shared personal work and files remains open. Calls must cross the owning module's interface rather than its private tables.

| Owner / dependency | Needed interaction | Status |
| --- | --- | --- |
| Access and organization admission | Establish admitted actor/organization and applicable permissions/availability for Growth operations. | Separation is settled; permission evaluation, authoritative grant relationships and revocation/query behavior depend on [existing research](../architecture/03-structure-and-stack.md). |
| Personnel | Resolve the authorized person/account association needed for employee actions and participant selection, without exposing unrelated HR details; present approved review levels and independently confirmed starting baselines. | Independent lifecycles, explicit linking and confirmed-level meanings are settled; Growth-specific lookups/result contracts need design. Unlinked people must not block unrelated preparation. |
| Growth | Expose objective preparation/agreement/cancellation, claim submission/revision, decisions and permitted reads with revision context. | Business ownership and transitions are settled; concrete inputs/results, concurrency handling and authorization integration need design. |
| Personal work | Present Growth-owned pending responsibilities in the Employee inbox and link to the permitted action. | [Shared meaning/ownership](../platform/02-personal-work.md) and [objective/claim handoff events](02-development.md#inbox-handoffs) are settled; projection/interface, packaging, delivery preferences and notification delivery need design. An inbox entry cannot authorize an action. |
| Evidence storage | Associate permitted attachments/references with Growth work and retrieve them for authorized participants. | [Business-record ownership](../platform/02-data-and-content.md#attachments-and-definition-content) is settled; formats, limits, file interfaces and access to referenced sources need design. |

## Approver access scope

The [business access rules](02-development.md#objective-approver-access) establish the specialist approver's default scope; [mentor access](02-development.md#mentor-access) permits wider roadmap readership for assigned mentors with the relevant read permission. [Coordinator access](02-development.md#coordinator-access) distinguishes an operational overview from separately permitted content reads. Express those scopes through the authorization model while retaining independent source restrictions and separate approval authority. Detailed permission configuration remains focused design.

## Delivered mentoring access foundation

The [mentoring increment](03-mentoring-implementation.md) supplies coordinator-managed mentor/reader assignments, the employee's participant list and read-only shared roadmaps. Growth combines current Access capabilities with its own assignment predicates, retained account/person identities and tenant guards. Its contracts deliberately separate coordination metadata, assigned content reads and own-roadmap participants.

This supplies the readership foundation for the selected loop. Objective agreement, feedback publication, completion submissions, narrowly scoped approver access and inbox handoffs still need their own business operations. Shared readership does not imply any of those authorities or a confirmed Personnel skill level.

## Concrete return and resubmission example

**Proposed interface example:** An objective requires explaining deployment rollback and demonstrating a tested rollback. Its existing agreement identifies theory point T and practical point P against a particular rubric revision. The agreement stays unchanged throughout this example. The labels below identify separate submissions and judgments; they do not select identifier formats or persistence types.

| Caller / operation | Inputs the interface must distinguish | Result required by the existing business rules |
| --- | --- | --- |
| Employee submits claim C1 | Objective/agreement reference, description and permitted theory evidence E1 | C1 becomes the submitted claim awaiting the designated approver. Saving a draft alone would not submit it. |
| Approver returns C1 | Exact submitted claim revision, judgment J1 demonstrating T, remaining practical gap P and return explanation | Objective remains open; C1, E1 and J1 retain their attribution and rubric context. |
| Employee submits claim C2 | Same objective/agreement, revised description and evidence E1 plus practical evidence E2 | C2 becomes the latest submitted claim; C1 and J1 remain available within the caller's permitted scope. |
| Approver accepts C2 | Exact submitted claim revision, retained J1, judgment J2 demonstrating P and completion decision | Objective completes against the unchanged agreement. J1 retains its original source; J2 identifies its supporting evidence. No full Personnel skill-level confirmation is inferred. |

Each proposed Growth operation needs the admitted actor/organization context, resource reference and relevant revision context. Results must distinguish saved draft, submitted claim, returned work and accepted completion, and provide the permitted current revision/state needed to resolve concurrent changes under the [shared draft/concurrency rules](../platform/02-shared-conventions.md#drafts-and-validation). Exact contract types and concurrency representation remain design work.

Growth enforces its transition and resource checks for every admitted caller. Evidence references must resolve within the approver's authorized source access; including a reference cannot broaden that access. The example needs no wider roadmap or private HR readership. Attachment representation, authorized lookup interfaces and permission evaluation remain the dependencies listed above.

## Evidence and next design work

The foundation now supplies live Access permission evaluation, native tenant filters/save guards and explicit Personnel/account linking. The [framework increment](03-framework-implementation.md) uses those mechanisms for organization-wide catalogue permissions. The mentoring increment now implements employee/mentor readership predicates and consumer isolation/revocation tests through the existing narrow Personnel directory. Agreement/claim authorization, objective-approver designation and inbox contracts remain implementation work for this objective loop. Delivered research is distinct from these consumer obligations; [identity evidence limits](../architecture/03-identity-and-isolation.md#evidence-and-open-questions) retain cloud/deployment qualifications without making production federation a prerequisite for local Growth development.

Refine the example into the smallest module interfaces once the relevant research results and consumer design are available. Resolve actual policy choices as they arise; keep authorization-engine alternatives attached to the existing research. Formal review consolidation and reassessment, technology profiles and business completion review remain separate from this bounded transition example. The required AI workflows and their interfaces need corresponding design alongside these business actions; this map does not yet describe them.
