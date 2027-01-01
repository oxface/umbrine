# Release publication and production-like rehearsal

## Publish a numbered release

The rolling release PR runs the same suites as every other PR
([continuous integration](03-testing-and-performance.md#continuous-integration)). Squash-merging it is
the publication decision; there is no separate publish approval or manual tag.

1. On each `main` push, [Release](../../.github/workflows/release.yml) runs Release Please, which
   opens or refreshes the release PR, ready for review. GitHub holds the CI run of each refresh until
   someone approves it. When you intend to release, use **Approve workflows to run** and wait for
   `ci / required` on the current head. A later `main` push refreshes the PR, which then needs a new run.
2. Squash-merge the release PR. The **Release** run for that merge tags `v<version>` at the merge
   commit, creates a draft GitHub Release with the changelog notes and marks the PR
   `autorelease: tagged`. Before publishing the draft, it requires that the tag is the merge of a
   release PR on `main`; otherwise the GitHub Release stays a draft. It does not look up the CI result:
   the ruleset of `main` lets a PR merge only when `ci / required` passed on its head. This
   publishes a source release, not packages or a deployment. Future artifact publishers (images,
   charts) run from the tag before the draft is published, so a public release means its
   artifacts were accepted.

### Retry a release

- Use **Re-run failed jobs** on the original **Release** run. The tag already exists, so Release
  Please stays consistent and keeps proposing releases.
- If that run can no longer be rerun, open **Actions → Release → Run workflow** on `main` with
  the existing tag, such as `v0.4.0`. It accepts only a lightweight tag of a commit on `main`
  that is the merge of a release PR.
- Fix source problems forward with a new version. Never move or delete a published tag.

## Rehearse a deployment when deployment is in scope

Use the intended customer deployment configuration with synthetic company data and dedicated customer and workforce test identities. Rehearse the exact revision and deployable artifacts intended for release. Record the revision, product version, build and test reports, image digests and migration artifact before testing. [Operations](03-operations.md) · [Release and persistence versions](adr/0010-independent-release-and-persistence-versions.md)

## Establish the candidate

1. Start from the tagged release commit and match its product version and Release Please manifest. Record the artifact digests and deployed revision for the customer host, workforce host, worker, migrator and portals. Verify the configured callback and portal origins against the deployed HTTPS addresses.
2. Keep the release PR's build, browser and backend report links with the rehearsal record. Run the supported hosted browser selection when isolating a failure. Record whether each check used isolated or deployed resources. [Testing and performance](03-testing-and-performance.md#continuous-integration)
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
