# Operator behavior

The administration/inspection and read-only customer-support workflows below form the [required first-release Operator baseline](../release-scope.md#agreed-additional-workflows). The implemented controls start with expert opportunity publication and scoped Handbook support.

## Administration and inspection

Operator manages organizations/demos, commercial entitlements, inference allowance/usage/run status, operational failures and service metadata. Cost/status inspection and access to private inference inputs/results are distinct permissions. Detailed billing is deferred.

Operator also controls organization-level eligibility for previews and gradual capability release, separately from customer activation, commercial terms, individual permissions and inference funding. Start with simple explicit controls; no general feature-management engine is selected. Application/infrastructure deployment remains in the deployment workflow rather than becoming an Operator feature merely because rollout eligibility is administered there.

The [platform controls](../platform/02-organizations-and-access.md) define the independent activation, entitlement, rollout, permission and funding concepts. Create a demo with **Create as a demo organization** in Organization. The organization starts with
sample holidays and a permanent **Demo** designation. Workforce can manage its availability, rollout,
entitlement, and allowance from the same directory and detail views as regular organizations. The
initial AI allowance is zero. An authorized staff member grants a trial separately.

Under **Capabilities** in Workforce, grant entitlement and set rollout eligibility for publishing
new expert opportunities. Each value is independent of the Organization admin’s own **Enable new
opportunity publication** setting and inference funding. Publication requires all three settings and
the coordinator’s existing business permission. Existing published opportunities remain available
for follow-up. Workforce saves changes with a reason and records before/after values and actor in
the control history. Existing workspaces begin with all three settings enabled.

**Inference runs** lists admitted provider calls in the last 30 days with start and finish times,
outcome, reserved tokens, and provider-reported token counts when available. Failure records contain
status and timing. The allowance Overview continues to show monthly reserved usage. Requests
refused by the allowance policy never start a provider call.

**Awaiting outcome** means no completion was recorded for an admitted call. The provider may
still be working, or the process may have stopped or failed to save the completion. This status
does not establish whether the provider completed or failed. Reserved usage remains consumed;
there is no automatic retry or refund. The persisted `Running` value supplies this presentation
without inferring a terminal outcome from elapsed time.

## Production prerequisite: organization and inference administration

Before any production release, the separate Umbrine staff application must manage organization
activation/suspension and persisted inference allowance policies. Installation ceilings and
per-organization grants are operational data, not deployment configuration. Staff can
grant bounded trials, adjust or revoke allowance, and inspect
usage with an audit trail. Organization membership/capability administration does not grant
staff authority over these platform controls. Pricing and subscriptions remain future options;
a free product still needs explicit inference funding controls.

The current [criterion implementation](../hiring/03-criterion-authoring-implementation.md#inference-configuration-and-allowances)
persists policy ceilings and usage reservations separately. The customer Server can read ceilings
and reserve usage but cannot change policy. The [workforce portal](03-first-administration-slice.md) now manages explicit grants and their audit history. Changes are read
without a deployment, preserving global and organization limits together.

### Organization activation and suspension

In **Organizations**, open an organization and choose **Availability**. Existing and newly created
organizations start active. Workforce staff with the separate organization availability permission
can suspend customer access immediately or activate a suspended organization. Both changes require
a reason and appear in the workforce audit history with the actor, time and previous and updated
status. If another operator changes the status while the action is open, reload and review it
before making a new decision.

Suspension removes the organization from the customer's organization picker and denies new
protected requests and invitation admission, including from previously signed-in members. Queued
invitation email waits until activation and is sent only if that invitation is still pending. Other
organizations and global account access continue. Activating it restores normal admission for
eligible members. Membership state, business records and AI allowance remain independent. Planned
closure and capability wind-down follow their own [lifecycle](../platform/02-organizations-and-access.md#capability-wind-down-and-retention).

Allowance is granted directly by staff for now. A customer allowance-request/review workflow is
optional future scope, not a production prerequisite. Subscription tiers may later supply
organization limits, with possible extra credits or pay-as-you-go funding; no tier, pricing,
credit ledger or charging model is selected. The installation ceiling remains a shared system
safety cap, not a default organization plan or an inherited grant.

The [first workforce administration slice](03-first-administration-slice.md) now supplies the enabling allowance administration increment ahead of further AI feature expansion.
It includes separate staff identity and ordinary allowance administration; the later required
support baseline remains distinct.

## Customer support

Workforce staff with **Manage support** can request access with a reason. The request lasts 24 hours.
A member with **Approve and revoke customer support access** selects one published Handbook page,
an active effective member, and a duration of 15, 30, or 60 minutes in **Organization → Support
access**. Approval is tied to the currently published revision and to both customer members'
current admissions.

The requesting staff account opens the **Open approved page** view in Workforce. The backend
checks the recorded scope, the current memberships, organization availability, expiry and
revocation on each read. Effective suspension stops reads. Readmission of either the
approver or effective member requires a new request and approval, as does a later published
revision. The support view
renders the approved content read-only. Links in the customer page appear as their text and
destination and cannot be followed from Workforce, so a tenant-authored link cannot take staff out
of the portal. The customer **Support read history** records
the actual workforce operator, the effective member, the authorizer, and the published revision.
An authorized customer can revoke pending or approved requests from the same screen.

Approval authority is point-in-time. Approving requires the approver's current **Approve and revoke
customer support access** grant and active membership, an active effective member, a pending
unexpired request, and an allowed duration. Reads do not check that grant again: they check
only the stored session and the two members' admissions (not suspended, not readmitted). Removing the
grant from the approver therefore does not end a live session; it ends at its own expiry or when a
member holding the grant revokes it. Revoke the session when the approval should stop early.

The [identity architecture](../architecture/03-identity-and-isolation.md#operator-and-support)
owns the separate host and workforce identity boundary. Additional content scope requires the
owning module's resource permissions and a scoped reader.

## Business acceptance cases

These cases apply the required Operator baseline to observable outcomes for later human, agent or automated checks, rather than executed tests. Quinn is an authorized Umbrine operator. Casey is a customer-designated approver for the specified support scope in Aster; Morgan has technical organization-administration authority but no support-approval grant. Riley is the effective customer user. Scope and expiry are known valid fixtures; exact permission administration, duration limits and revocation mechanisms remain open.

| Case | Given and action | Observable expected outcome | Owning rules |
| --- | --- | --- | --- |
| OPR-01: inspect operations without private content | Quinn uses routine operational permissions to inspect inference usage/cost, run status or failures, then attempts to read private customer inputs/results without customer authorization. | Operational metadata is available within Quinn's scope; it does not authorize private business content. Keep status/cost and private-content access distinct. | [Administration/inspection](#administration-and-inspection), [customer authorization](#customer-support) |
| OPR-02: grant independent controls explicitly | Quinn separately grants applicable entitlement, rollout eligibility and inference allowance for Aster. | Each grant changes its own control. It does not activate the customer's capability, supply user content permissions or deploy application/infrastructure changes. The [foundation availability case](../platform/02-foundation-acceptance.md#availability-funding-and-history) exercises their combined eligibility. | [Operator controls](#administration-and-inspection), [independence](../platform/02-organizations-and-access.md#independent-capability-controls) |
| OPR-03: preserve demo boundaries | Quinn creates/manages a demo organization without explicitly granting inference allowance. | Demo status grants no automatic allowance. The demo cannot be converted into a regular organization; a customer trial uses explicit authorized grants. | [Demo controls](#administration-and-inspection), [organization kinds](../platform/02-organizations-and-access.md#organizations-and-admission) |
| OPR-04: require designated support approval | Morgan attempts to authorize private customer-content support using technical administration alone. Casey separately authorizes a valid scoped support session within Casey's designated authority. | Morgan's administration alone is insufficient. Customer authorization is limited to Casey's permitted scope rather than granting Quinn unrestricted customer-content access. | [Customer-designated authority](#customer-support) |
| OPR-05: intersect scope with effective-user access | Casey approves support access to Atlas and Mentoring content. Riley can read Atlas and Boreal. Quinn uses the approved session to view as Riley. | Only Atlas is within both sets. Neither Mentoring outside Riley's permissions nor Boreal outside the approved support scope becomes readable through the session. | [Effective support view](#customer-support) |
| OPR-06: keep support read-only | Quinn can inspect Atlas through the approved read-only session and attempts to change its business records. | Read-only support does not authorize the change, even when the effective customer user has write permission. No customer credentials or silently reused login session supply the access. | [Read-only/session identity](#customer-support) |
| OPR-07: retain distinct attribution | An authorized history reader inspects activity attributable to Quinn's approved view-as-user session. | Preserve Quinn as the actual operator, distinguish Riley as the effective customer user and Casey as the authorizer. Do not present Quinn's activity as Riley's own action. Exact audit-event granularity remains focused design. | [Support attribution](#customer-support), [business audit](../platform/02-shared-conventions.md#business-audit) |
| OPR-08: enforce the session boundary | The known session expiry is reached, or its authorization has been revoked effectively. Quinn attempts further private-content access under that session. | That expired/revoked session provides no further access. Exact revocation controls, propagation/cache behavior and any support writes remain focused design. | [Time-limited/revocable support](#customer-support) |

## Open questions

Additional content scopes, broader commercial terms, and retention for inference call metadata remain focused design. Production workforce directory setup and cloud rehearsal remain open.
