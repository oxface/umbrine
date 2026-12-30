# Umbrine documentation index

This is the shared navigation source for humans and agents. Root documents describe the product;
slice specifications own behavior; technical documents explain current mechanisms and limits.
A documentation folder does not imply a matching backend or deployment boundary.

## Start here

1. [Product](product.md): purpose, priorities and expansion boundaries.
2. [Domain](domain.md) and [naming](naming.md): shared vocabulary and project names.
3. [Delivery status](coverage.md): what is implemented, open for acceptance or still future scope.
4. [Release scope](release-scope.md): broader release direction and supporting business workflows.
5. Follow an owning slice below. Use the [foundation guide](architecture/implementation/03-foundation-implementation.md)
   for setup and the [testing guide](architecture/03-testing-and-performance.md) for verification.

To report a problem or propose a change, follow the [contributing guide](../CONTRIBUTING.md).

## Agent workflows

The [issue process](agents/issue-process.md) takes a report to a merged change and explains the
labels; [work intake and delivery](agents/issue-tracker.md) adds what is particular to this
repository. The [delivery steps](../AGENTS.md#delivery) cover one change and its pull request.
Use [working with the maintainer](agents/owner-collaboration.md) for what to ask, batching and
review packages, and [domain docs](agents/domain.md) to find the owning documentation.

## Levels and ownership

| Prefix | Purpose |
| --- | --- |
| `01-` | Audience, high-level capability, journeys and domain vocabulary |
| `02-` | Business behavior, responsibilities, exceptions, scope and acceptance criteria |
| `03-` | Technical mechanisms, setup, persistence, security and verification procedures |

Root orientation documents, indexes and ADRs sit outside that numbering. Keep a rule in one owning
home and link to it elsewhere. Retain current behavior, agreed future direction, useful API/setup
references and consequential decisions. Completed handoffs, investigation notes, implementation
plans and test-run diaries belong in Git history rather than this index. Deferred design must not
be described as delivered functionality.

## Slices

| Slice | Overview | Detailed navigation |
| --- | --- | --- |
| Shared platform | [Purpose and boundaries](platform/01-overview.md) | [Platform index](platform/index.md) |
| Employee Portal | [Personal work](employee/01-overview.md) | [Employee index](employee/index.md) |
| Organization | [Administration and structure](organization/01-overview.md) | [Organization index](organization/index.md) |
| Personnel | [People and HR management](personnel/01-overview.md) | [Personnel index](personnel/index.md) |
| Projects | [Projects and participation](projects/01-overview.md) | [Projects index](projects/index.md) |
| Growth | [Development and reviews](growth/01-overview.md) | [Growth index](growth/index.md) |
| Hiring | [Company-side interviewing](hiring/01-overview.md) | [Hiring index](hiring/index.md) |
| Time Reporting | [Work and absence reporting](time-reporting/01-overview.md) | [Time Reporting index](time-reporting/index.md) |
| Operator | [Workforce administration](operator/01-overview.md) | [Operator index](operator/index.md) |
| Architecture | [Goals and boundaries](architecture/01-overview.md) | [Architecture index](architecture/index.md) |

Hiring is complete for the interviewer-focused slice and open for real-world acceptance. The
[first workflow slice](hiring/02-recruiting-workflow-proposal.md) defines progression
through confirmed hire and probation, with pilot acceptance still open. Growth's [first-use scope](growth/02-first-use-scope.md) retains
the employee–mentor, Performance review and probation goals. Learning/courses and candidate-facing
work remain [product expansion](product.md#expansion-opportunities), without placeholder modules.

## Decision records

Consequential decisions live in the owning slice's `adr/`, with independent four-digit numbering
and links from its index. An unqualified ADR number is ambiguous across slices. An ADR explains
context and trade-offs; current specifications own present behavior and delivery status.
Retrospective records identify inferred reasoning rather than inventing certainty. Technical
references are version-pinned where needed; resolved dependency locks remain authoritative.
