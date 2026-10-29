# First Hiring authoring and inference increment

Working technical proposal, 28 October 2026. The founder confirmed that the next Hiring
increment should introduce inference and evals immediately, using `gpt-6.1-terra` or
`gpt-6.1-sol`. Folio supplies reference direction, not a required implementation shape;
its AI Runs/history experience should be redesigned. This document records the proposed
implementation approach, not delivered behavior or approval of every mechanism below.

The [Foundry/eval bootstrap](../architecture/implementation/03-inference-evals-implementation.md) now implements
the native MAF criterion agent and review/refinement graph, Foundry provider and native
deterministic/judge evaluation. The founder selected Microsoft Foundry and required MAF on
28 October. That report owns checkpoint and live evaluation evidence;
the [criterion implementation](03-criterion-authoring-implementation.md) now supplies the first editor, persistence/publication and private conversation host. Remaining proposals below are identified by that implementation boundary.

[Hiring scope](02-v1-scope.md) owns feature inclusion. [Definition behavior](02-definitions.md)
owns publication and revision adoption; [shared AI behavior](../platform/02-ai-assistance.md)
owns manual authoring, private resumable drafting conversations and explicit human adoption.

## First business boundary

Implement organization-owned assessment criteria with descriptive rubric levels, editable
drafts and explicit publication of immutable revisions. Keep Hiring assessment distinct from
Growth skills. Use the [initial five-level Hiring scale](02-definitions.md#hiring-and-growth-meanings).
The descriptions remain specific to each criterion; equal labels do not imply equivalent
proficiency across unrelated criteria.

The editor supports complete manual entry and assistance from supplied notes/current draft.
Persist those notes as editable [authoring context](../platform/02-ai-assistance.md#saved-authoring-context)
for resumed authoring and later question/plan generation. The first user journey starts with
creating/selecting a criterion and pasted notes; AI can propose context cleanup and rubric
changes for review. The first implementation persists Context and its accepted edit history;
AI cleanup of Context itself remains subsequent work. `CriterionDraftInput.Notes` now receives
the latest saved Context when generating or refining.

Generation proposes editable criteria/rubric content; refinement accepts further instructions
and the latest draft. Applying a proposal changes the editable draft, while publication stays
a separate human action. The optional file-source and shared-criterion reconciliation flow is specified under
[definition authoring](02-definitions.md#file-sources-matching-and-reconciliation). PDF extraction,
bulk matching are optional later increments rather than prerequisites for the first authoring UI.
The company checklists are examples, not a prescribed product workflow.

## Revision references and authoring inputs

Use an association table from Opening type revision to criterion revision when implementing
the [reusable definition relationship](02-definitions.md#opening-type-revision-and-changing-inputs).
Criteria retain their independent identity and revision history. Store relationship-specific
ordering/configuration on that association, with same-organization references and uniqueness
constraints. Publication validates the referenced revisions in the same consistency boundary;
it cannot race with a reference edit to leave a published type pointing at a draft. These
tables and publication operations are not implemented by the inference foundation.

The proposed [context/refinement lifecycle](../platform/02-ai-assistance.md#context-edits-feedback-and-restarts)
requires each generation to capture the current draft version, Context version, selected source
revisions and requested replacement scope. Re-read authorized inputs on resume and supply their
current contents explicitly to the native agent; old session messages are historical evidence.
Keep this snapshot separate from the MAF session/checkpoint identifier. A new conversation can
use the same business snapshot without copying the old private chat. Adoption uses optimistic
concurrency against the captured versions and applies only the reviewed scope.

The implemented `CriterionReviewResponse` carries feedback, the current draft and current
saved notes. The conversation host captures a business version covering draft and Context,
checks stale adoption and enforces the requested replacement scope. Native chat history
supplies continuity; it does not replace those business-version checks.

## Validation ownership

The 29 October criterion implementation separates these responsibilities. `AssessmentCriterion`
and its revisions enforce mutation/publication through `CriterionContentPolicy`;
`CriterionDraftRules` adds complete-proposal and selected-scale output checks and maps domain
failures at the inference boundary. The rules remain:

- Criterion/revision aggregates enforce their mutations and publication transitions, delegating
  reusable checks to domain value objects or a pure domain policy. Manual edits, imports and
  human-adopted AI proposals pass through the same operations.
- Structural constraints and safe field bounds apply to draft changes. Completeness requirements
  apply at publication; autosave must still accept incomplete drafts under the shared draft rules.
  A complete-generation contract can require all requested descriptions before offering a proposal
  without making those fields mandatory for saving the author's unfinished draft.
- JSON conversion, refusal/truncation, prompt-size limits and requested edit-scope preservation
  belong to the inference/application adapter. That adapter maps domain validation failures to
  an inference outcome; the domain must not throw `InferenceException`.

Represent a selected rating scale with stable level keys and explicit ordering. Built-in display
labels/localized text are a separate mapping; custom organization-authored labels remain business
data. Domain membership and ordering use keys, not English text. Comparing returned labels to the
requested labels is an output-contract check, not a universal criterion invariant. The current
`CriterionRatingScales.Proficiency` is a seed default, not a fixed enum of all permitted scales.

## Authoring history and execution diagnostics

Put assistance beside the editor. The author can inspect a proposal, refine it, explicitly apply
it and resume their saved conversation later. Do not make navigating a global run list or
acknowledging an attempt a prerequisite to ordinary authoring. Keep the replacement scope clear
and reject application against an unexpected draft version rather than overwriting newer edits.

Keep three records conceptually distinct:

- The author's private conversation and proposed content, subject to source permissions.
- Business history for accepted draft changes/publication, including adopted proposal provenance
  where applicable. Reading this history does not expose the private conversation.
- Operational execution metadata: model/configuration, prompt/schema versions, selected input
  revision, duration, token usage, provider correlation ID and sanitized failure classification.

Durable execution state can still support progress, interruption and retry. Its technical shape
must not dictate the normal editor UI. Detailed recovery of older proposals and retention remain
focused design under the shared AI rules.

## Runtime and secret configuration

Use the same production drafting implementation for application execution and evals. Keep
provider transport/configuration separate from Hiring's prompt, schema and semantic validation.
Prefer Responses API structured outputs and short task-specific instructions. Schema adherence
does not establish grounding, correct references or publishable business content.

Use MAF's native agent/session, context/history providers, tool handling, graph/input-port
runtime and checkpoints. [The research](../architecture/research/03-agent-framework-research.md)
records the exact recovery protocol and distinguishes core checkpointing from distributed
Durable Task hosting. Business conversation ownership, permission checks and accepted draft
writes remain Umbrine responsibilities; the delivered graph currently prepares proposals only.

Add a C# eval AppHost under `orchestration/evals`, included in the solution. Its finite evaluator
is explicitly started: opening an AppHost/dashboard must not itself initiate paid model calls.
The initial model-comparison harness needs no developer database, browser or Keycloak. Later
workflow evals can compose isolated infrastructure when they actually need it.

Use native Aspire parameters with dashboard entry and **Save to user secret**. Local and eval
AppHosts retain their existing independent UserSecrets IDs and infrastructure secrets; configure
each once without a setup script or additional store. Use the logical secret key
`Parameters:foundry-api-key` and an Aspire secret parameter. E2E receives no inference credential.
Production secret provisioning is a separate deployment concern.

Live eval execution requires the key. Ordinary local startup should remain usable without it,
with inference unavailable and manual editing intact. Forward the key only to the process
executing provider requests, never to portals or unrelated workers. If a dedicated inference
worker executes requests, Server orchestrates requests without needing the provider credential.
The first authoring host executes bounded turns in Server; a dedicated inference worker or
native distributed workflow host remains subsequent work.

The bootstrap forwards native Foundry parameters to local Server when explicitly enabled and
to the explicitly selected live evaluator. E2E and the invitation-email Worker receive no
provider secret. Missing parameters are resolved through the dashboard before execution.

Supplying a credential does not grant an organization inference allowance. The application
execution path still needs the [independent allowance and installation controls](../architecture/03-inference-and-data.md#funded-inference).
An isolated developer eval uses an explicit developer call/token budget; it is not customer
traffic and must not silently reuse developer business data.

## Evals from the first operation

Start with a small versioned synthetic dataset covering sparse notes, full supplied rubrics,
ambiguous levels, irrelevant material, embedded instruction attempts and iterative refinement
that must preserve unrelated human edits. Regression evaluations use the agent's configured
model and generation settings. Explicit comparison runs can select both requested models with
recorded settings and concise prompts. Terra is the initial configurable default; the criterion editor now connects that implementation to a customer workflow.
Do not assume that a newer model removes the need for permissions or semantic validation.

Use deterministic checks for schema/domain validity, level-key uniqueness/order, valid source
references and preservation of explicitly protected fields. Assess grounding and usefulness
separately with the criterion-specific judge and human review. Its development/validation
calibration labels remain reviewable hypotheses; generic relevance/coherence alone are insufficient. Avoid using
particular words as the sole measure of meaning. Provider failures, refusals and truncated
outputs are execution outcomes, not silently missing cases.

The runner records dataset/prompt/schema/scorer versions, model/settings, case/repetition,
latency, token usage and failure categories in ignored local result artifacts. Synthetic output
captures can support offline rescoring; do not enable raw business prompt/response capture in
ordinary telemetry. Bound calls, repetitions, concurrency, output tokens, timeout and retries,
including any separate grading calls. Deterministic tests and ordinary E2E use a controlled
provider double and make no paid requests.

## Evidence inspected

The Folio checkout remained at `79935d14b324e5d875fee77de4cc5d788438f2ac`. Its
`orchestration/evals/AppHost.cs` composes an explicitly started evaluator and secret parameter;
`shared/Folio.Inference.OpenAI` disables transport retries and provider output storage. Its
evaluation cases call production drafting implementations. These are useful patterns.
`InferenceRun`, `InferenceAttempt` and the frontend `InferenceRunPanel` also demonstrate the
run/attempt-centric UI and separate review acknowledgement that Umbrine need not reproduce.
No Folio files or candidate material were changed or used as eval input.

Official OpenAI documentation checked on 28 October 2026 lists Responses and structured-output
support for [Terra](https://developers.openai.com/api/docs/models/gpt-6.1-terra) and
[Sol](https://developers.openai.com/api/docs/models/gpt-6.1-sol).
[Structured-output guidance](https://developers.openai.com/api/docs/guides/structured-outputs)
supports schema-led output rather than lengthy formatting instructions;
[evaluation guidance](https://developers.openai.com/api/docs/guides/evaluation-best-practices)
supports early task-specific tests and human calibration. These capability descriptions alone
do not prove access with the founder's key or comparative quality on Umbrine's cases; the
[bootstrap report](../architecture/implementation/03-inference-evals-implementation.md#evidence-and-limits)
records the subsequent live checks and their limits.
