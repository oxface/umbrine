# Production-like release rehearsal

Use the intended customer deployment configuration with synthetic company data and dedicated customer and workforce test identities. Rehearse the exact revision and deployable artifacts intended for release. Record the revision, product version, build and test reports, image digests and migration artifact before testing. A Release Please tag identifies source and release metadata. The deployment artifact record identifies the binaries and images exercised. [Operations](03-operations.md) · [Release and persistence versions](adr/0010-independent-release-and-persistence-versions.md)

## Establish the candidate

1. Match the immutable tag commit to the version in `Version.props` and the Release Please manifest. Record the published artifact digests and the deployed revision for the customer host, workforce host, worker, migrator and portals. Verify the configured callback and portal origins against the deployed HTTPS addresses.
2. Dispatch **Extended validation** with **full** on that revision. Keep the resulting build, browser and backend report links with the rehearsal record. Run the supported hosted browser selection when isolating a failure. Record whether each check used isolated or deployed resources. [Extended workflow](../../.github/workflows/extended-validation.yml) · [Testing and performance](03-testing-and-performance.md#continuous-integration)
3. In the rehearsal environment, verify health and sign-in using a synthetic customer tenant and the permitted workforce directory. Record which deployment, mail route and test identities were used. Use the approved restore destination and inference allowance for the rehearsal. Retain evidence in the authorized test location with credentials and invitation links omitted.

## Exercise customer admission and delivery

- Register a synthetic customer user and create a regular organization. Send a personal invitation to a dedicated external test mailbox. Record delivery and the invitation worker's correlated outcome. Confirm refusal with an account that does not match the recipient, then sign in as the intended recipient and accept. Verify the membership, assigned responsibility and separately linked Personnel record in their normal UI.
- Publish a Handbook policy or assign checklist work to the admitted member. Follow the notification link as that member from the external mailbox. Confirm the link lands in the correct tenant and that another tenant member is refused access. Record the accepted actions and their history. [Identity and admission](03-identity-and-isolation.md#identity-and-admission) · [Notification delivery](03-operations.md#notification-delivery)
- Sign in as a separate workforce operator. Request access to one published Handbook revision. A separate customer approver selects that revision, an ordinary effective member and a short duration. Verify the workforce view is read-only, revoke access, and verify the read action is refused afterward. Save customer history identifying requester, approver, effective member and revision. Repeat only with authorized synthetic content. [Operator support rules](../operator/02-behavior.md#customer-support)

## Exercise migration and recovery

Record the source and target revisions and a few attributable business events before taking the approved rehearsal backup. Include resource identifiers for the database, attachment storage and shared keys where the configuration uses them. Apply the release's finite migrator and confirm completion and the expected module migration history. Record whether the prior runtime revision is compatible with the resulting schema under the selected deployment procedure.

Restore into the isolated rehearsal destination and start the approved application and worker versions against it. Repeat customer and workforce sign-in, read a representative restored record and retained business history, then generate a new invitation or workflow notice and verify delivery. Record the actual elapsed recovery time, visible data cutoff and outstanding operations. Recovery proof needs the runtime and relevant worker observations in addition to restoration logs. [Operations and recovery boundary](03-operations.md#production-verification-boundary) · [Foundation migrations](implementation/03-foundation-implementation.md)

## Verify bounded live assistance

Use the selected provider, model and an explicit call cap. Record the suite, case IDs, provider, model, actual calls, outcome and human review. Include a usable Hiring output, insufficient candidate evidence, and a Growth output that preserves the distinction between evidence and an approved decision. Exercise a zero-allowance operation in the customer tenant to verify refusal and the manual authoring path. Inspect the supported live outputs for source fidelity before adopting or publishing any result. Keep synthetic inputs and results within the authorized rehearsal location. [Inference and evaluation profiles](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands)

## Record the decision

Keep one outcome for each of release identity and artifact, customer admission and external delivery, tenant isolation, workforce support, migration and restore, and bounded live assistance. Record the relevant actor, environment, time, expected result, observed result and evidence link. Keep isolated CI and local fixtures as supporting evidence. Report any unverified deployed outcome as open before release sign-off.
