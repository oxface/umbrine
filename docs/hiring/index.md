# Hiring documentation

Company-side interview preparation, capture and assessment. The current interviewer-focused slice
is complete and **open for real-world acceptance**. See [delivery scope](02-v1-scope.md) and
[acceptance criteria](02-v1-acceptance.md). The
[first workflow slice](02-recruiting-workflow-proposal.md) adds internal progression and the
confirmed-hire handoff. Its pilot acceptance remains open. Hiring definitions and judgments
stay distinct from Growth and Personnel.

## Reading order

| Document | Read for |
| --- | --- |
| [01-overview.md](01-overview.md) | Audience, journeys and scope |
| [01-domain.md](01-domain.md) | Candidates, Opening types, definitions/maintainers, interviews, plans/questions/exercises, rubric-level guidance, candidate briefs, approvers and decisions |
| [02-v1-scope.md](02-v1-scope.md) | Current delivered interviewer loop, pending acceptance and deferred recruitment management |
| [02-v1-acceptance.md](02-v1-acceptance.md) | Current authoring/preparation/interview/publication acceptance and pending real-source scenarios |
| [First Hiring workflow slice](02-recruiting-workflow-proposal.md) | Application-to-hire journey, blueprint reuse, optional approvals, Personnel probation handoff and acceptance cases |
| [02-definitions.md](02-definitions.md) | Assessment scope, Opening-specific expectations, library/publication, rubric-level answer guidance, AI selection and assisted authoring |
| [02-assessment.md](02-assessment.md) | Interviews, reusable blueprints versus participant preparation, candidate briefs and human screening decisions, method/style instructions, notes/transcript inputs, individual report content, independent feedback, approver decisions/material correction reviews, edit history, pipeline, candidates and handoff |
| [03-criterion-authoring-implementation.md](03-criterion-authoring-implementation.md) | Delivered criterion library/editor, shared assistant, native private checkpoint storage, publication, pagination and allowance configuration |
| [03-openings-implementation.md](03-openings-implementation.md) | Delivered Opening preparation, selected source revisions, tailored expectations, private assistance and source-change guards |
| [03-opening-preparation-review-implementation.md](03-opening-preparation-review-implementation.md) | Opening coordinator/reviewer assignments, advisory status, review authority and immutable reviewed snapshots |
| [03-interviewer-pools-implementation.md](03-interviewer-pools-implementation.md) | Personnel-backed interviewer registry, qualification levels, Opening suggestions/coverage, audit and manual review |
| [03-opening-types-implementation.md](03-opening-types-implementation.md) | Delivered reusable assessment scopes, criterion revision links, publication, private catalogue-aware assistance, permissions and verification |
| [03-authoring-composition.md](03-authoring-composition.md) | Shared typed Criterion sub-workflow, planner ownership, native batch recovery and evaluation targets |
| [03-interview-content-implementation.md](03-interview-content-implementation.md) | Delivered questions/exercises, rubric links, manual/AI authoring, publication and verification |
| [03-interview-content-library-implementation.md](03-interview-content-library-implementation.md) | Criterion-first browsing, bulk native drafting, private exclusions and removal lifecycle |
| [03-interview-content-timing-and-scope.md](03-interview-content-timing-and-scope.md) | Estimated interview minutes and descriptive technology context on content and criterion qualifications |
| [03-opening-interview-blueprint-implementation.md](03-opening-interview-blueprint-implementation.md) | Ordered Opening interview sections, independent budgets/history, role handoffs, manual/native AI authoring and source guards |
| [03-interview-preparation-implementation.md](03-interview-preparation-implementation.md) | Candidate-specific participant/content selection, saved blueprint snapshots, native private assistance, eligibility and advisory time/coverage checks |
| [03-interview-session-implementation.md](03-interview-session-implementation.md) | Retained interview plans, explicit linked-account sharing, independent private notes/history and session access |
| [03-interview-assessment-drafts-implementation.md](03-interview-assessment-drafts-implementation.md) | Private assessment drafts, participant-visible publications, immutable revisions, copy handoff, method-guided summaries, selected sources and verification |
| [03-conversational-preparation-implementation.md](03-conversational-preparation-implementation.md) | Organization/private interview methods, conversational question authoring and candidate-specific discussion guides with explicit scoped timing |
| [03-candidates-and-briefs-implementation.md](03-candidates-and-briefs-implementation.md) | Shared profiles, private Opening considerations, manual/native candidate briefs, editable source warnings, source admission, access and verification |

## Ownership and dependencies

Dependencies: [Personnel](../personnel/index.md), [Projects](../projects/index.md), [AI rules](../platform/02-ai-assistance.md), [authorization](../architecture/03-identity-and-isolation.md) and [reuse evidence](../architecture/03-structure-and-stack.md). [Focused v1 design](02-v1-scope.md#deferred-recruitment-management-direction) stays in the scope document; business and integration questions stay in their owning documents.

## Decisions

- [0001: Keep Hiring assessment distinct from Growth skills](adr/0001-separate-hiring-and-growth-assessment.md)
- [0002: Share candidate profiles while scoping consideration history](adr/0002-shared-candidates-scoped-considerations.md)

These are retrospective records of existing decisions. Rationale sources and later confirmations are recorded in each ADR.

The [relational business-state increment](03-relational-business-state.md) records current columns,
child tables, migration/security boundaries and the retained JSON document use cases.
