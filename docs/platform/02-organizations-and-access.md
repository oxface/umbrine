# Organizations, access and availability

Agreed product direction unless a paragraph explicitly identifies a candidate or deferred design. [Architecture](../architecture/03-identity-and-isolation.md) owns identity and enforcement mechanisms.

## Organizations and admission

People can self-register without joining or creating an organization. Registration creates a global application user; an organization membership or Personnel record is not required. They can create multiple organizations, gaining an administrator membership in each organization they create. A company per organization is the normal model, but a large company may choose separate organizations for departments. Those organizations remain independent; shared policy or cross-organization reporting is not implied.

Self-registration and self-service creation of regular organizations are included in the [first-release foundation scope](../release-scope.md#foundation-for-the-first-useful-workflows).

Sending an organization invitation does not itself create membership. Accepting it with an authenticated application user creates membership in the inviting organization. Membership does not require a linked Personnel record: for example, an administrator can join to configure the organization before its people records are created. Creating or linking a Personnel record is explicit and is required only for workflows that need Personnel data; matching email text alone does not establish the link. [Personnel rules](../personnel/02-people-and-relationships.md#person-records-and-account-linking) govern those records and links.

Organization creation may offer a demo checkbox. A demo organization contains sample data and cannot be converted into a regular organization. Demo status grants no automatic inference allowance. Customers can request a demo and the Operator can explicitly approve bounded inference access. The acquisition value of this approach still needs validation.

### Organization addresses

Organizations have readable slugs in their public addresses, separate from their display names and stable identities. Creation derives an available address from the name. An active technical organization administrator can change the address; changing the display name leaves it unchanged.

Previous addresses remain aliases reserved to that organization, so existing links keep working and cannot later lead to a different organization. An organization can restore one of its own previous addresses. Case variations lead to the current canonical address. Aliases confer no membership or authority: current admission and operation permissions apply to every address.

The [implementation record](../architecture/implementation/03-foundation-implementation.md#organization-address-resolution) owns normalization, collision handling, and redirects. [The architecture decision](../architecture/adr/0008-public-slugs-and-stable-identities.md) records the shared direction for other addressable objects.

### Daily write limits

In v1, each account can create organizations, rename them or change their address at most five
times per UTC calendar day in total, across all of its organizations and including demo
organizations. Saving the current name or address, a stale edit and an address claimed elsewhere do
not count. Each organization can create at most 50 invitations per UTC calendar day; revoking an
invitation does not return its place. A write over either limit saves nothing and reports that the
daily limit was reached; the allowance resets at midnight UTC.

### Invitation acceptance exceptions

Invitations are personal and non-transferable, as confirmed on 22 October 2026. Forwarding a link does not authorize another person's admission. Acceptance must establish that the authenticated application user is the intended recipient; an unresolved recipient/account mismatch creates no membership and does not bind the invitation to that account.

The recipient can switch accounts or request a corrected invitation. The [first implementation](../architecture/implementation/03-invitations-implementation.md) checks recipient proof from the trusted sign-in provider, then binds the accepted invitation to the authenticated application user. Local development explicitly emulates that proof; production provider mapping remains deferred. Creation queues email delivery and provides a copyable link. Delayed or failed delivery does not undo the invitation or create membership; administrators can also share its link directly.

Reusing an already accepted invitation preserves the existing membership, business permissions and Personnel association. It creates no duplicate membership, restores no removed grants and does not undo a later suspension. These outcomes follow the separate admission, grant and suspension boundaries. The presentation of a repeated acceptance remains focused design.

In the current foundation slice, a newly issued invitation accepted by an existing active member preserves their existing membership and permissions. A new invitation for a suspended member cannot reactivate them. Accepted invitations cannot be revoked to remove membership. [Readmission](#membership-readmission) is a separate administrator decision.

Active technical administrators can inspect invitation status and revoke an outstanding invitation. Expired and revoked invitations cannot be accepted. Replacing a lost or expired link requires revoking the outstanding invitation and creating another; acceptance/revocation history is retained. The initial lifetime and duplicate-handling details live in the [implementation record](../architecture/implementation/03-invitations-implementation.md#lifecycle-and-transactions).

### Initial business permission grants

The organization creator initially receives separate, removable [business permission grant authority](01-domain.md#language). They can explicitly grant scoped business permissions to themselves or other members, including the initial Personnel, Hiring and Growth grants needed to set up the organization. This initial authority was confirmed on 22 October 2026.

An active technical administrator can grant or remove technical administration on another active member in **Organization → Membership**. An active business grant administrator can separately grant or remove business permission grant authority there. Each decision uses the current membership version and records the actor, affected member and change in [business history](02-shared-conventions.md#business-audit). Private business records still require their own permissions and scopes.

### Administrative continuity

Every organization needs an active technical administrator and an active business grant administrator without a scheduled suspension. These can be different members. Removing either authority, suspending a member immediately or scheduling a suspension preserves a continuing holder of each affected authority. A holder whose cutoff is already scheduled cannot cover a second cutoff, even if that holder is still active. Grant the relevant authority to an eligible successor or cancel an existing future cutoff before proceeding.

### Organization-defined business roles

An organization can define named roles such as HR Coordinator or Recruiter, choose their business
permissions and assign several roles to each member. Role names do not carry built-in authority.
The separate business-grant authority controls both role definitions and their member assignments;
technical administration and grant authority cannot themselves be added as business permissions.
No default role or role assignment is created implicitly.

Effective business permissions combine direct grants and all assigned active roles. Clearing a
direct grant or removing one role leaves permissions supplied by another source in effect.
There are no explicit deny overrides or nested roles in this increment. New assignments require
an active organization membership and an active role. Deactivating a role withdraws its contribution
without erasing its definition, member assignments or history; reactivation restores that contribution
for retained active memberships. Removing an assignment remains possible after member suspension
or role deactivation. Membership suspension continues to deny all protected organization access.

Changing a role's permission set affects all its members on the next protected operation. Selecting
permissions is explicit: newly registered module permissions do not silently enter existing roles.
Role definition changes, deactivation/reactivation and membership changes retain attributable
history. Existing direct grants remain explicit exceptions, with their sources visible in administration.

A role bundles authority; [Personnel's HR assignment](../personnel/02-people-and-relationships.md#hr-responsibility)
records responsibility for a particular employee. Neither supplies the other. Later review initiation
must check both the relevant operation permission and the employee's HR assignment.

The [role implementation](../architecture/implementation/03-business-roles.md) records persistence, UI and current limits.

### Membership suspension

An authorized organization administrator can suspend a person's Umbrine organization membership. They can still authenticate, but cannot access protected business capabilities in that organization; other active organization memberships and permitted global account functions remain independent. Customer IdP identity management remains the customer's responsibility. Personnel engagement status and retained business history are separate from membership suspension.

The authorized administrator can also schedule suspension for an explicit date and time in the [organization's authoritative time zone](02-shared-conventions.md#dates-business-time-and-calendars). Suspend the membership at that cutoff independently of unfinished handover or offboarding. For example, access can end Wednesday at 18:00 although the person's company relationship ends Friday. Immediate suspension remains available.

HR's offboarding coordination does not itself grant authority to schedule suspension. An authorized organization administrator can review and cancel a suspension that has been scheduled but has not taken effect. Cancelling offboarding does not itself cancel that schedule or restore suspended access; the access decision remains with the authorized administrator. To change a future cutoff, cancel it and schedule a new one. Choose an unambiguous local time when clocks change. The recorded instant stays fixed if the organization time zone is changed later. Access admission checks that instant on every new protected operation, including operations from existing sessions. The organization history records the administrator's scheduling and cancellation decisions.

[Relationship-end date changes during offboarding](../personnel/02-onboarding-and-offboarding.md#relationship-end-date-changes) flag a scheduled cutoff for administrator review without changing it automatically.

Pending responsibilities can be manually reassigned; [personal-work rules](02-personal-work.md#responsibility-readiness) govern warnings and transition checks.

### Membership readmission

An active technical administrator can explicitly readmit a suspended member in **Organization → Members** once the immediate or scheduled suspension is effective. The administrator selects the retained member and records a reason. The decision retains the original membership and account, creation date, access history and Personnel association. The current cutoff is cleared, and the history records readmission separately from the earlier suspension. Cancelling a future suspension remains a distinct operation.

Readmission restores basic organization admission. Any direct business grants and role assignments still recorded for the member are withdrawn with history, including assignments to inactive roles. Technical administration and business grant authority also end. A grant administrator can deliberately reapprove selected business grants or role assignments through their usual controls. A continuing administrator can make a fresh [delegation decision](#initial-business-permission-grants) for the corresponding authority.

A readmitted member signs in through their existing trusted identity and may act on their own assigned work under the owning workflow rules. Personnel records the new dated company relationship and prepares onboarding independently. Workflows that require a business grant check it alongside their current assignments. Project reporting reviewers and overtime approvers require a [fresh Projects designation](../time-reporting/02-behavior.md#submission-and-review) after readmission. Every admission, including the first, has its own admission identity, and readmission replaces it. Those designations are bound to the admission that Projects confirmed. Relinking the Personnel record to a different account therefore also requires a fresh Projects designation, while relinking the same account keeps it. Earlier responsibilities and decisions stay in their owning records for review.

A pending invitation issued before the decision cannot be accepted by the returning member. An address previously proven by that membership also cannot be used to claim a pending invitation from its suspended or earlier admission on another account. An already accepted invitation remains bound to its original user and only reports current admission. Other organization memberships and sign-in stay independent.

If readmission has already committed when delivery checks a queued invitation for that previously proven address in the same organization, it skips the superseded email. An email already in flight can still arrive; accepting the link still checks current admission.

## Independent capability controls

Separate organization administration, commercial access and controlled rollout. Organization administration enables/disables capabilities and configures their use. Umbrine manages commercial entitlements through the Operator application, alongside the separate inference allowance controls. Organization administrators cannot grant themselves commercial entitlements merely by activating a capability. Entitlements describe permitted use under applicable terms and do not inherently imply a charge. Operator also manages organization-level preview/rollout eligibility; code deployment remains in the deployment workflow. Individual resource permissions and inference allowances remain separate from all three. Do not build a generalized licensing or rollout engine before concrete implementation needs establish its shape.

The Operator staff portal lets authorized staff grant or adjust an organization's monthly
allowance. Initial grants fund development/demos from the operator's budget. A customer request
flow is optional future scope. Subscription tiers, extra credits, pay-as-you-go funding and
organization-supplied provider credentials remain future options; none is selected as the v1
billing model. The installation ceiling is a shared system safety cap, not an organization default.
[Technical controls](../architecture/03-inference-and-data.md#funded-inference) own admission and
concurrent spending enforcement.

Customers can [inspect remaining inference credits and independently disable assistance](../organization/02-behavior.md#ai-assistance-settings).
Only technical organization administrators change that preference. It does not grant funding,
reset usage, change resource permissions or modify installation limits.

Capability availability applies wherever the behavior appears. Planned administrative deactivation follows the [deadline-based wind-down](#capability-wind-down-and-retention), including Growth behavior exposed through Employee and other entry points. Related inbox actions, reminders and backend operations respect that lifecycle. Backend enforcement combines applicable availability controls with user permissions. Disabling a capability is not itself a data-deletion instruction or a revocation of the owning module's shared records from other permitted uses.

Common business data has one authoritative owner and may be projected or presented elsewhere. Do not build separate lightweight people records inside each application or duplicate each workflow into variants depending on optional Personnel access. Shared foundational capabilities should be consistently available to applications that require them, with explicit dependencies where necessary.

A consistently available Umbrine core remains a simplification candidate. Its contents and any future commercial bundles are not settled; do not infer paid add-ons merely from module or application boundaries. Advanced or less widely used capabilities can have separate administration, commercial terms or rollout restrictions where justified. These are distinct reasons for controlling availability, not one mandatory license mechanism.

The [availability decision](adr/0001-independent-availability-controls.md) records this separation. Exact core contents, dependencies and commercial bundles remain open.

## Workforce organization availability

[Workforce activation and suspension](../operator/02-behavior.md#organization-activation-and-suspension)
control customer admission to an entire organization. Suspension applies to the next admission,
including an organization alias or pending invitation. Global account functions and admission to
other organizations continue. Activation again evaluates the original membership and its effective
suspension cutoff. Organization availability does not change individual memberships or AI
allowance.

Invitation email waits while the organization is suspended. If the organization is activated
while the invitation is still pending, the queued email is sent then. An invitation that expires,
is revoked or is otherwise closed during suspension is never emailed.

## Capability wind-down and retention

Planned capability deactivation has a deadline. During wind-down, historical data remains read-only, no new independent records/processes may be started, and existing active work can be processed until the deadline. Data and actions needed to complete an existing process, such as a remaining assessment contribution or approval, are permitted. The owning module defines which operations belong to finishing current work. Existing resource permissions and inference allowances still apply.

At the deadline the capability becomes unavailable across applications and backend entry points. Hide its ordinary entry points and stop its actionable inbox/reminder experience; retain its data read-only in existing storage, including unfinished process state without pretending the work completed. Read-only retention does not grant ordinary customer access after deactivation. Deactivation does not automatically delete data. This is an orderly exit process, separate from immediate membership suspension. Re-enabling, deadline changes and administrative recovery require detailed design.

Organization closure follows the same lifecycle across the organization: stop starting new work, allow existing work to finish or migrate before the deadline, then make the organization unavailable while retaining its data read-only in existing storage. Closure is not automatic permanent deletion. Detailed retention/deletion policy is deferred rather than a requirement to build a separate removal or recovery system now.

Physical offloading, cold storage, archive packages and paid recovery are deferred possibilities. The initial product keeps retained data in place and requires no archive/restore implementation. Logical archival of an individual business record remains a separate domain mechanism.

## Open questions

Re-enabling capabilities, changing deadlines, administrative recovery and detailed retention/permanent-deletion policy require focused design. Broader identity admission/linking and queued-operation admission remain [shared-project/consumer design work](../architecture/03-structure-and-stack.md). These do not imply an archive/restore implementation or another research gate.
