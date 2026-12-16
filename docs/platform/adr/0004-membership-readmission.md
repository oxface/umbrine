# 0004. Readmit the retained membership with fresh authority

Status accepted.

The [returning employee journey](../../personnel/02-onboarding-and-offboarding.md#returning-to-the-organization)
reuses a Personnel identity after a real employment gap. Reusing the same user and organization
membership allows their own assigned Employee work while preserving attribution. Leaving prior
permissions effective would also restore former authority, including roles reactivated later or
time-reporting approvals derived solely from project designations.

Access owns the organization membership in the `access` schema. A versioned administration
command locks the acting and target memberships in a consistent order and rechecks authority.
Other direct-grant and role-assignment writers take the same membership locks. Access commits
readmission, authority withdrawals, and their audit entries in one transaction using the customer
Server credential. The original creation/suspension facts and new readmission reason and instant
are recorded in append-only history. Personnel alone owns the dated relationship and account link.
The identity provider and Account directory still establish the authenticated application's
immutable user ID.

Projects owns review and overtime designations in the `projects` schema. Its assignment writes
capture the current readmission identifier of the designated person's linked active membership.
The Projects directory checks that identifier for effective reviewer/approver scope. A change in
Access thus withdraws stale designations without updating another module's records or risking a
partial cross-module commit. Explicit reapproval in project settings confirms the observed
readmission identifier and creates a fresh audited Projects decision. The customer Server credential has column-scoped update grants for the
designation data.

The [access product rules](../02-organizations-and-access.md#membership-readmission) own the
scope of restoration. Current HR, leave, Hiring and Growth approval operations still require
their business grants. Named personal work continues to use the owning workflow's assignee and
state checks.

Clarification (2026-12-10): the identifier Projects captures is the membership's admission
identifier (`AdmissionId`). Access issues it when a membership is created and replaces it on
readmission, so an initial admission never shares an empty value with another account. A Personnel
relink to a different account therefore needs the same explicit Projects reapproval. A relink to the
same account keeps the same membership and its admission identifier, so its designations remain in
effect. The decision above is unchanged.
