# Hiring delivery scope

## Current status

The standalone interviewer loop is **open for real-world acceptance testing**. The
[first workflow slice](02-recruiting-workflow-proposal.md) adds internal progression and the
Personnel handoff. Its pilot acceptance and the standalone
[interviewer acceptance](02-v1-acceptance.md) have separate checks.

## Delivered interviewer loop

| Area | Available behavior | Owning rules |
| --- | --- | --- |
| Definitions | Manual/assisted criteria, configurable default scales, published revisions and reusable Opening types | [Definitions](02-definitions.md) |
| Openings | Description-driven requirements, explicit revision adoption/overrides, interviewer pools and advisory preparation review | [Opening preparation](02-assessment.md#opening-preparation-review) |
| Library | Questions/exercises, level guidance, duration/technology context, bulk drafting and personal exclusions | [Library](02-definitions.md#questions-exercises-and-interviewer-guidance) |
| Preparation | Reusable budgeted blueprint, candidate CV/background and per-Opening screening, source warnings, brief and named-participant/material selection | [Preparation](02-assessment.md#reusable-plans-and-candidate-briefs) |
| Interview | Explicit session sharing, curated candidate reference, independent private notes, shared organizer clock and advisory topic warnings | [Interview workspace](02-assessment.md#people-and-interview-workspace) |
| Assessment | Selected-note/transcript assistance, human recommendation, rubric findings, explicit publication, immutable versions and copying into an external recruitment system | [Publication](02-assessment.md#publication-and-external-handoff) |

Every assisted editor also supports manual authoring, iterative refinement and explicit Apply.
Applying a suggestion does not publish it. Current production-like inference and offline/model-judge
verification follow the [shared inference guide](../architecture/implementation/03-inference-evals-implementation.md).

Published assessments are immediately visible to admitted interview participants. Preparation and
working drafts stay private. This standalone flow does not wait for an internal collection/approver
workflow and does not update an external recruiting system automatically.

## Deferred recruitment-management direction

The following remain documented product direction, outside the completed interviewer slice:

- Configurable per-Opening candidate pipelines and an internal approver's progression decisions.
- Required-feedback collection, reassignment, clarification and post-decision correction review.
- Explicit reuse of permitted prior assessment material across Openings, preserving provenance.
- Successful-hire creation/linking in Personnel and the associated reviewed field handoff.
- Dedicated reusable-content import/transfer tooling, including Folio if still needed. Pasted notes
  already support reviewed authoring; historical interviews/assessments are not an implemented import.

These areas were outside the standalone interviewer increment. The
[first Hiring workflow slice](02-recruiting-workflow-proposal.md) defines the subset selected
for the internal pilot through confirmed hire and probation. Candidate-facing UI, external ATS
synchronization, automatic calendar booking and audio transcription are not delivered capabilities.
