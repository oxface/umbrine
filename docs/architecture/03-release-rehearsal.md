# Release qualification and production-like rehearsal

## Qualify and publish a numbered release

1. On the ready Release Please PR into `main`, require a fresh `foundation` pass for its
   current head. Confirm the run included the Release build, backend and offline evaluations,
   frontend checks and builds, and every planned browser batch. If GitHub holds the bot's run,
   use **Approve workflows to run** after reviewing the change. After a CI policy update, refresh
   the PR against `main` and use the resulting run; rerunning a pre-cutover run uses older code.
2. Squash-merge the release PR to authorize publication. In **Actions → Qualify and publish releases**,
   open the push run for its merge SHA. It verifies the exact Release Please merge and matching
   version, manifest and changelog, then builds and tests that revision. **Require all release proofs**
   must succeed and record `release-qualification-<attempt>`; a PR pass or nightly run is not a substitute.
3. On the same run, **Tag and publish the qualified release** creates `v<version>` at the tested SHA
   and publishes the GitHub Release with that commit's changelog notes. It marks the PR
   `autorelease: tagged` only after readback. There is no separate publish approval or manual tag.
   This publishes a source release, not packages or a deployment. The Release archive remains a CI
   test handoff, not a deployable bundle.

### Retry or leave the candidate unpublished

- Use **Re-run failed jobs** on the original run for a transient qualification or publication
  failure. Publication accepts an existing lightweight tag only when it points to the qualified
  SHA; it never moves a tag. Check the tag, release and labels before retrying a partial publication.
- If the source or validation code needs a fix and nothing shipped, replace the candidate. First
  verify that neither the tag nor the GitHub Release exists. Revert only the abandoned proposal's
  version, manifest and changelog in a reviewed PR. After that revert lands, remove
  `autorelease: pending` from the abandoned PR. Clearing the label does not run Release Please:
  check the next eligible `main` push or rerun **Update release PR (Release Please)** on the current
  `main` push. Verify the fresh proposal's versions and changelog before merging it.
- Release Please's pinned version stops opening proposals while a merged `autorelease: pending`
  proposal remains untagged. Do not mark an unpublished candidate as tagged or use the latest
  `main` commit as a substitute for the qualified SHA.

## Rehearse a deployment when deployment is in scope

Use the intended customer deployment configuration with synthetic company data and dedicated customer and workforce test identities. Rehearse the exact revision and deployable artifacts intended for release. Record the revision, product version, build and test reports, image digests and migration artifact before testing. [Operations](03-operations.md) · [Release and persistence versions](adr/0010-independent-release-and-persistence-versions.md)

## Establish the candidate

1. Start from the qualified commit and match its product version and Release Please manifest. Record the artifact digests and deployed revision for the customer host, workforce host, worker, migrator and portals. Verify the configured callback and portal origins against the deployed HTTPS addresses.
2. Keep the qualification, build, browser and backend report links with the rehearsal record. Run the supported hosted browser selection when isolating a failure. Record whether each check used isolated or deployed resources. [Testing and performance](03-testing-and-performance.md#continuous-integration)
3. In the rehearsal environment, verify health and sign-in using a synthetic customer tenant and the permitted workforce directory. Record which deployment, mail route and test identities were used. Use the approved restore destination and inference allowance for the rehearsal. Retain evidence in the authorized test location with credentials and invitation links omitted.

## Exercise customer admission and delivery

- Register a synthetic customer user and create a regular organization. Send a personal invitation to a dedicated external test mailbox. Record delivery and the invitation worker's correlated outcome. Confirm refusal with an account that does not match the recipient, then sign in as the intended recipient and accept. Verify the membership, assigned responsibility and separately linked Personnel record in their normal UI.
- Verify invitation telemetry through the portal, sign-in, preview and acceptance paths using synthetic data. Inspect the effective application, ingress and collector outputs for the marker without retaining raw invitation links. Record the redaction, retention and reader-access controls; a passing application trace test does not establish those deployment controls.
- Publish a Handbook policy or assign checklist work to the admitted member. Follow the notification link as that member from the external mailbox. Confirm the link lands in the correct tenant and that another tenant member is refused access. Record the accepted actions and their history. [Identity and admission](03-identity-and-isolation.md#identity-and-admission) · [Notification delivery](03-operations.md#notification-delivery)
- Sign in as a separate workforce operator. Request access to one published Handbook revision. A separate customer approver selects that revision, an ordinary effective member and a short duration. Verify the workforce view is read-only, revoke access, and verify the read action is refused afterward. Save customer history identifying requester, approver, effective member and revision. Repeat only with authorized synthetic content. [Operator support rules](../operator/02-behavior.md#customer-support)

## Exercise migration and recovery

Verify the effective Data Protection Blob locations, network rules and workload identity grants before release. The customer Server and Worker must share the intended customer ring while Operator and other environments use separate rings. Confirm each workload can use its own ring but cannot read or write another ring. Preserve the existing customer keys during any cutover until pending invitation delivery no longer needs them; rehearse session continuity and invitation delivery before switching storage.

Record the source and target revisions and a few attributable business events before taking the approved rehearsal backup. Include resource identifiers for the database, attachment storage and shared keys where the configuration uses them. Apply the release's finite migrator and confirm completion and the expected module migration history. Record whether the prior runtime revision is compatible with the resulting schema under the selected deployment procedure.

Restore into the isolated rehearsal destination and start the approved application and worker versions against it. Repeat customer and workforce sign-in, read a representative restored record and retained business history, then generate a new invitation or workflow notice and verify delivery. Record the actual elapsed recovery time, visible data cutoff and outstanding operations. Recovery proof needs the runtime and relevant worker observations in addition to restoration logs. [Operations and recovery boundary](03-operations.md#production-verification-boundary) · [Foundation migrations](implementation/03-foundation-implementation.md)

## Verify bounded live assistance

Use the selected provider, model and an explicit call cap. Record the suite, case IDs, provider, model, actual calls, outcome and human review. Include a usable Hiring output, insufficient candidate evidence, and a Growth output that preserves the distinction between evidence and an approved decision. Exercise a zero-allowance operation in the customer tenant to verify refusal and the manual authoring path. Inspect the supported live outputs for source fidelity before adopting or publishing any result. Keep synthetic inputs and results within the authorized rehearsal location. [Inference and evaluation profiles](implementation/03-inference-evals-implementation.md#evaluation-runners-and-commands)

## Record the decision

Keep one outcome for each of release identity and artifact, customer admission and external delivery, invitation telemetry, keyring isolation, tenant isolation, workforce support, migration and restore, and bounded live assistance. Record the relevant actor, environment, time, expected result, observed result and evidence link. Keep isolated CI and local fixtures as supporting evidence. Report any unverified deployed outcome as open before release sign-off.
