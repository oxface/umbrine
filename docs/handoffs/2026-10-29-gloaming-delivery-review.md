# Gloaming delivery review: native agents and evaluations

Reviewed 29 October 2026 against the [implementation request](2026-10-29-gloaming-agent-persistence.md).
**Ready for an Umbrine adoption trial; no blocking implementation defect found.** This review
does not certify Umbrine adoption, live inference quality or production deployment.
Subsequent adoption work is tracked in the [implementation record](../architecture/implementation/03-agent-persistence-implementation.md#verification); the findings below retain their review-time scope.

## Feedback to Gloaming

The delivered boundaries fit the request: native MAF checkpoints, versioned EF working history,
independent visible conversation storage and typed start/resume helpers. Optional packages keep
MAF, EF, workflows and providers out of unrelated consumers. The evaluation package adds reusable
typed execution and native metrics without taking ownership of our providers or business policy.

Please record the **Umbrine reference revision or snapshot fingerprint used during implementation**.
Our request explicitly asked for this because the reference was in an approved working tree;
HEAD alone did not identify it. The delivery identifies Gloaming's build/review snapshots very
well, but we could not find the corresponding Umbrine reference identity. This is a non-blocking
traceability follow-up: add delivery metadata without overwriting or repacking the retained version.
If no fingerprint was captured, record that limitation rather than asserting one retroactively.

No API redesign or further framework abstraction is requested from this review. We will report
concrete consumer findings when integrating the packages.

## Standards

No actionable documented-standard breaches or substantiated design-smell findings. Reviewed the
new public surfaces, EF mappings, guards, lifecycle helpers, evaluation runner, examples and tests
against Gloaming's repository, .NET and library conventions. Consumer policy remains explicit and
optional dependencies remain separate.

## Spec

No verified runtime contract defect found. Source and retained tests cover exact-version history
restoration, earlier branches, partition/conversation/agent/session isolation, ordered opaque
checkpoints, native tool messages, reducers, explicit transcript versions, transaction rollback,
save guards/database grants, consumer locking, typed inputs, multiple pending requests, failures
and cancellation. Resume also checks native port request/response types.

One non-blocking delivery requirement remains: identify the Umbrine reference snapshot, as above.

## Independently reproduced evidence

Checks used isolated copies and disposable PostgreSQL 18.6, without modifying either repository's
code, dependencies or developer database. Only this review and delivery-status documentation changed.

| Check | Result |
| --- | --- |
| Retained archives against manifest SHA256 | All 29 matched |
| Package-source and review-source snapshots against their per-file hashes | Both matched, 1,243 files each |
| Review snapshot against approved `fd32a65e11bc1f4190d6f54d2102a78916ac515d` | Matched |
| Package-to-review differences | Formatting and one test concurrency-observation correction, consistent with handoff |
| Native persistence tests | 14 passed |
| Evaluation tests | 21 passed |
| Architecture tests | 86 passed |
| Package-only evaluation consumer | Locked restore and execution passed; native/typed reports generated |
| Package-only persistence consumer | Locked restore and reconstruction/refine/accept passed; zero model calls during acceptance |

The evaluation consumer restored into an initially empty package cache; the persistence consumer
then used the same cache. These consumers used the retained feed and package references, without
Gloaming source project references. Inference used fixtures; no paid model calls were made.
Gloaming's broader 24-profile package proof was inspected as supplied evidence, not rerun here.

## Umbrine adoption boundary

Use the exact **`1.0.0-local.1793290091091.g33d5e5a9`** archives and update selected Gloaming roots
together. Map `Gloaming.*` to the retained `feed/`, keeping nuget.org for third-party packages.
Retain locks and copy the artifact for another runner; do not repack this version.

Compose mappings and both save-path guards in module-owned contexts. Keep conversation locking,
selected heads and business changes in the caller transaction; discard advanced sessions after
rollback. Native JSON stays ordered text. The local state keys/mappings differ, so adoption needs
the current model's migration rather than a pre-v1 legacy bridge.

Keep authorization, authorship, graph definitions, provider/model settings, quotas, transcript
payload admission/projection and UI in Umbrine. For evaluations, keep datasets, prompts, rubric
thresholds, expected-negative calibration policy and native reporting composition here. Wrap both
generation and judge transports for the shared call cap; it defaults to zero and is not billing.
Cancellation returns a ledger after cooperative cleanup, which our runner adapter must accommodate.

Do not retire the local implementations until Umbrine's adoption/recovery, branch/isolation and
transaction checks pass against these packages. No package adoption was performed in this review.

Standards: **0 findings**. Spec: **1 non-blocking traceability follow-up; 0 runtime defects found**.
