# Operator overview

Operator is the separate internal application for Umbrine staff. It administers organizations/demos, commercial entitlements, inference allowances and usage/run status, preview/rollout eligibility, operational failures and service metadata.

The [first deployed release requires an Operator baseline](../release-scope.md#agreed-additional-workflows) covering administration, inference oversight, operational inspection and customer-authorized, audited read-only support.

## Main journeys

- Inspect organizations and administer explicitly controlled access terms.
- Grant bounded inference allowance, including for customer demos.
- Inspect operational usage, run state and failures.
- Manage organization-level preview/gradual-release eligibility.
- Enter explicitly authorized customer-support sessions and reproduce a selected user's permitted view within the approved scope.

## Boundaries

Routine operational inspection does not grant unrestricted access to private customer business content. Customer organization administration cannot grant Operator authority or self-fund inference. Customer-authorized support is distinct from routine inspection.

Code/infrastructure deployment remains in the deployment workflow. Detailed billing and general feature-management or support frameworks are not prerequisites. [Behavior](02-behavior.md) owns product rules; [architecture](../architecture/03-identity-and-isolation.md#operator-and-support) owns host/authentication direction.
