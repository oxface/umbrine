# Growth documentation

Growth owns its framework, development evidence, roadmaps and assessments. Personnel owns
recognized-level presentation and company-relationship decisions. The [global Help portal](../platform/02-product-help.md)
explains the available user workflows; these documents own specifications and technical mechanisms.
[Coverage](../coverage.md) distinguishes implementation evidence from real-life acceptance, which is
deferred until a suitable case is available, such as a representative employee roadmap.

## Reading order

| Document | Read for |
| --- | --- |
| [Overview](01-overview.md) | Audience, journeys and scope |
| [Vocabulary](01-domain.md) | Skills, profiles, baselines, roadmaps, experience, mentoring and reviews |
| [Development](02-development.md) | Framework publication, planning, assignments/readership, claims, evidence, cancellation, reuse, XP and assistance |
| [First-use scope and acceptance](02-first-use-scope.md) | Required development/review/probation scope, supporting setup, remaining interfaces and DEV cases |
| [Performance reviews](02-reviews.md) | Initiation, stages, coverage, returns, consolidation, closure, recurrence and REV cases |
| [Framework implementation](03-framework-implementation.md) | Catalogue, tags, profiles, immutable revisions, authorization and audit |
| [Roadmaps and objective review](03-roadmaps-implementation.md) | Lifecycle, pinned sources, self-tracking, roadmap assessors, agreement, retained submissions/findings and concurrency |
| [Mentoring implementation](03-mentoring-implementation.md) | Person-wide mentors/readers, shared-roadmap admission, live revocation and workspace composition |
| [Historical assessment sources](03-historical-assessment-implementation.md) | Private external transcriptions, source limits, corrections and history |
| [Practical experience and XP](03-practical-experience-implementation.md) | Experience records, versioned policy, overlap calculation and explicit PPR confirmation |
| [Native PPR implementation](03-performance-reviews-implementation.md) | Stage privacy, source reuse, consolidation, approval and recognized-level projection |
| [Assistance implementation](03-assistance-implementation.md) | Shared native runtime, planning/skill drafts, objective coverage, PPR preparation/checks and explicit adoption/sharing |

## Ownership and dependencies

Shared technical dependencies: [revisions/audit/inference](../architecture/03-inference-and-data.md)
and [authorization](../architecture/03-identity-and-isolation.md). [Hiring](../hiring/index.md)
definitions have separate meanings; reusing authoring mechanisms does not create a shared assessment
aggregate or general review engine. Personnel maintains [employee-specific HR responsibility](../personnel/02-people-and-relationships.md#hr-responsibility)
and owns the separate [probation decision](../personnel/02-probation.md). Modules consume the owning
module's Contracts boundary rather than reading its private tables.
