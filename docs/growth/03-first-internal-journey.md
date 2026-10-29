# Technical dependencies for the employee–mentor loop

Design map recorded on 16 October 2026 for the [selected journey's business actions](02-first-internal-journey.md#selected-outcome). Its scope is the ordinary objective/completion transitions; [current workflow design includes AI-assisted drafting](02-first-internal-journey.md#assistance-sequence). Existing decisions remain in their linked authoritative documents. Interface needs remain design work, not implemented contracts or completed research.

## Settled baseline

Growth owns [objective agreement, completion claims and judgments](02-development.md), including [coordinator-managed assignments and approver handover](02-development.md#mentoring-and-approver-assignments). The [module/host architecture](../architecture/03-structure-and-stack.md#modules-contracts-and-hosts) already establishes module-owned persistence, Contracts and thin host endpoints. The selected stack and repository shape do not need another decision for this journey.

## Actors and authorization checks

These are business responsibilities, not a selected fixed-role implementation. [Assignment does not itself grant authorization](../platform/02-personal-work.md#product-defined-actions); resource permissions and business-state checks must both hold.

| Actor | Work in this journey | Checks the design must express |
| --- | --- | --- |
| Employee | Prepare objectives, seek agreement, submit/revise completion claims | Acting for the correct linked person; permitted objective; applicable agreement, claim revision and transition state. |
| Mentor | Follow the assigned mentee's roadmap across objectives and completion claims | Mentoring assignment plus relevant Growth read permission; source-specific restrictions and review-feedback boundaries; objective approval still requires its separate designation and permission. |
| Objective approver | Agree planned work; accept or return claims | Designation for this objective plus approval permission; relevant agreement and submitted claim revision; permitted evidence access. |
| Growth coordinator | Assign/change mentors and objective approvers; follow assignments and pending-work status | Permitted coordination scope and assignment-management authority; eligible participants; detailed roadmap/evidence reads need separate permission; pending work continues under the agreed handover rules. |
| Framework maintainer | Prepare/publish definitions used by the objective | Framework-maintenance/publication permission; published revisions remain distinct from drafts and from revisions already adopted by objectives. |

Every protected operation also needs trusted organization context, active membership and applicable [capability availability](../platform/02-organizations-and-access.md#independent-capability-controls). Technical membership/configuration administration does not confer private Growth access. Exact grants, participant eligibility and authorized queries remain focused design.

## Module interfaces to design

Module names below express ownership already documented; exact packaging of shared personal work and files remains open. Calls must cross the owning module's interface rather than its private tables.

| Owner / dependency | Needed interaction | Status |
| --- | --- | --- |
| Access and organization admission | Establish admitted actor/organization and applicable permissions/availability for Growth operations. | Separation is settled; permission evaluation, authoritative grant relationships and revocation/query behavior depend on [existing research](../architecture/research/03-research-status.md#existing-shared-project-research). |
| Personnel | Resolve the authorized person/account association needed for employee actions and participant selection, without exposing unrelated HR details. | Independent lifecycles and explicit linking are settled; trusted linking and the narrow lookup interface need design. Unlinked people must not block unrelated preparation. |
| Growth | Expose objective preparation/agreement/cancellation, claim submission/revision, decisions and permitted reads with revision context. | Business ownership and transitions are settled; concrete inputs/results, concurrency handling and authorization integration need design. |
| Personal work | Present Growth-owned pending responsibilities in the Employee inbox and link to the permitted action. | [Shared meaning/ownership](../platform/02-personal-work.md) and [objective/claim handoff events](02-development.md#inbox-handoffs) are settled; projection/interface, packaging, delivery preferences and notification delivery need design. An inbox entry cannot authorize an action. |
| Evidence storage | Associate permitted attachments/references with Growth work and retrieve them for authorized participants. | [Business-record ownership](../platform/02-data-and-content.md#attachments-and-definition-content) is settled; formats, limits, file interfaces and access to referenced sources need design. |

## Approver access scope

The [business access rules](02-development.md#objective-approver-access) establish the specialist approver's default scope; [mentor access](02-development.md#mentor-access) permits wider roadmap readership for assigned mentors with the relevant read permission. [Coordinator access](02-development.md#coordinator-access) distinguishes an operational overview from separately permitted content reads. Express those scopes through the authorization model while retaining independent source restrictions and separate approval authority. Detailed permission configuration remains focused design.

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

Access/resource-authorization and tenancy/RLS results remain expected before active development. Identity federation/linking needs design and cloud rehearsal, and adopted Foundry/Gloaming revisions need verification; [research status](../architecture/research/03-research-status.md) and [identity evidence limits](../architecture/03-identity-and-isolation.md#evidence-and-open-questions) own those qualifications. This map does not resolve them.

Refine the example into the smallest module interfaces once the relevant research results and consumer design are available. Resolve actual policy choices as they arise; keep authorization-engine alternatives attached to the existing research. Formal review consolidation and reassessment, technology profiles and business completion review remain separate from this bounded transition example. The required AI workflows and their interfaces need corresponding design alongside these business actions; this map does not yet describe them.
