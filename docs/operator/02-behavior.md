# Operator behavior

The administration/inspection and read-only customer-support workflows below form the [required first-release Operator baseline](../release-scope.md#agreed-additional-workflows). Detailed controls and session mechanics remain focused design.

## Administration and inspection

Operator manages organizations/demos, commercial entitlements, inference allowance/usage/run status, operational failures and service metadata. Cost/status inspection and access to private inference inputs/results are distinct permissions. Detailed billing is deferred.

Operator also controls organization-level eligibility for previews and gradual capability release, separately from customer activation, commercial terms, individual permissions and inference funding. Start with simple explicit controls; no general feature-management engine is selected. Application/infrastructure deployment remains in the deployment workflow rather than becoming an Operator feature merely because rollout eligibility is administered there.

The [platform controls](../platform/02-organizations-and-access.md) define the independent activation, entitlement, rollout, permission and funding concepts. Demo organizations cannot become regular organizations and receive no automatic inference allowance. Customer trials use explicit founder/Operator grants.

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
without a deployment, preserving global and organization limits together. The remaining organization/support controls are later Operator work.

Allowance is granted directly by staff for now. A customer allowance-request/review workflow is
optional future scope, not a production prerequisite. Subscription tiers may later supply
organization limits, with possible extra credits or pay-as-you-go funding; no tier, pricing,
credit ledger or charging model is selected. The installation ceiling remains a shared system
safety cap, not a default organization plan or an inherited grant.

The [first workforce administration slice](03-first-administration-slice.md) now supplies the enabling allowance administration increment ahead of further AI feature expansion.
It includes separate staff identity and ordinary allowance administration; the later required
support baseline remains distinct.

## Customer support

Routine Operator access is for operational metadata. Private customer business content requires explicit customer authorization. The customer designates who may approve support access and the business-data scope each approver can authorize. This authority is separate from technical membership and capability administration.

Support access uses scoped, time-limited, revocable sessions with read-only access as the default. Exact duration limits, revocation mechanics and any write access require focused design.

An approved support session can offer "view as this user" to reproduce a selected customer user's permitted view. The effective view is limited by both that user's permissions and the customer-approved support scope, under the session's read-only default. Preserve the actual Umbrine operator identity in audit and distinguish it from the effective customer user and the person who authorized support. Credential sharing or silent reuse of a customer's existing login session is not the support mechanism.

The separate host/authentication arrangement and distinction between actor identity and authority are recorded in [Operator architecture](../architecture/03-identity-and-isolation.md#operator-and-support).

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

The scoped "view as this user" capability is agreed. Detailed permissions for customer-designated support approvers, session scope/duration limits, revocation mechanics, effective-user implementation and any write access need focused design. Commercial terms, exact controls, operational views and permission ownership are not fully specified. No broad impersonation or feature-management framework is selected.
