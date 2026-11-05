# Umbrine documentation index

Umbrine has a documented product/domain baseline and [foundation](architecture/implementation/03-foundation-implementation.md), [basic Personnel](personnel/03-people-implementation.md), [criterion authoring](hiring/03-criterion-authoring-implementation.md), [Opening type authoring](hiring/03-opening-types-implementation.md), [Opening preparation](hiring/03-openings-implementation.md), [candidate context and briefs](hiring/03-candidates-and-briefs-implementation.md) and [workforce allowance administration implementations](operator/03-first-administration-slice.md). This is the shared navigation source for humans and agents, referenced by both READMEs and [docs/AGENTS.md](AGENTS.md). A documentation folder is a reading/ownership slice, not a declaration that its application and backend module boundaries coincide.

## Start here

1. Read [product.md](product.md) for purpose, priorities, broad scope and expansion opportunities.
2. Read [domain.md](domain.md) for shared vocabulary and context glossary links; [naming.md](naming.md) owns project names.
3. Follow the relevant slice below, beginning with its overview and proceeding only as deep as needed.
4. Use [coverage.md](coverage.md) for the current high-to-low review and pending work. [platform-direction.md](platform-direction.md) is a compact map of shared behavior versus technical architecture.
5. Read [functional release scope](release-scope.md#v1-priorities-and-scope-definition) for the foundation → Hiring → Growth priorities and selected first-release coverage. Its [business acceptance map](release-scope.md#business-acceptance-map) links the working cases for humans and agents. [Growth first-use scope](growth/02-first-use-scope.md) records the development/review/probation boundary, required supporting setup and proposed simulation.

## Levels and decision status

| Prefix | Question answered | Contents |
| --- | --- | --- |
| `01-` | Who is this for, and what is it? | Overview, audience, scope, main journeys and domain vocabulary |
| `02-` | How should the feature behave? | Business rules, permissions in business terms, workflows, exceptions and interactions |
| `03-` | How might we implement or validate it? | Contracts, technologies, storage, integration, operations and technical evidence |

Indexes, root orientation documents and ADRs have their own roles and do not use these prefixes. Create levels only when there is material for them. Within a slice, its index supplies the reading order; same-level documents are separate subjects.

Within [architecture](architecture/index.md), durable guidance stays at the top level,
[implementation records](architecture/implementation/index.md) describe delivered mechanisms and
[research](architecture/research/index.md) holds dated evidence. [Handoffs](handoffs/index.md)
are dated coordination requests, separate from the durable documentation and level prefixes.

Treat explicit agreed direction as the starting product/design baseline. Working proposals/candidates remain undecided; deferred scope is not an implementation commitment. Dated external findings and other-project inspections are evidence with stated limits, not requirements or proof of current Umbrine behavior. The docs do not imply implemented capabilities.

## Slices

| Slice | Overview | Detailed navigation |
| --- | --- | --- |
| Shared platform product | [Purpose and boundaries](platform/01-overview.md) | [Platform index](platform/index.md) |
| Employee Portal | [Navigation and personal work](employee/01-overview.md) | [Employee Portal index](employee/index.md) |
| Organization | [Administration and structure](organization/01-overview.md) | [Organization index](organization/index.md) |
| Personnel | [People and HR management](personnel/01-overview.md) | [Personnel index](personnel/index.md) |
| Projects | [Project context and participation](projects/01-overview.md) | [Projects index](projects/index.md) |
| Growth | [Development, mentoring and reviews](growth/01-overview.md) | [Growth index](growth/index.md) |
| Hiring | [Company-side hiring assessment](hiring/01-overview.md) | [Hiring index](hiring/index.md) |
| Time Reporting | [Work and absence reporting](time-reporting/01-overview.md) | [Time Reporting index](time-reporting/index.md) |
| Operator | [Internal administration/support](operator/01-overview.md) | [Operator index](operator/index.md) |
| Technical architecture | [Goals and boundaries](architecture/01-overview.md) | [Architecture index](architecture/index.md) |

Learning/courses, candidate-facing applications, CVs and other expansion opportunities remain in the [product outlook](product.md#expansion-opportunities); they do not yet need empty slice directories.

## Decision records

Consequential decisions live in their owning slice's `adr/`: [architecture](architecture/index.md#decisions), [platform](platform/index.md#decisions), [Personnel](personnel/index.md#decisions) and [Hiring](hiring/index.md#decisions). Number records independently within each folder and link them by path; an unqualified ADR number is ambiguous across scopes.

ADRs record consequential choices and their context and rationale; each record identifies its recording date and any retrospective status. The initial records reconstruct choices from the 14–15 October 2026 discussion; later records capture decisions as they are agreed. Current behavior/technical documents remain the current specification. Accepted describes a design decision, not implemented or validated behavior. Accepted retrospective decisions can have explicitly inferred rationale awaiting confirmation. Record only meaningful durable trade-offs, rather than making an ADR for every feature rule. Keep a shared decision at its broadest owning scope and link it from affected slices.

## Evidence and research

[Research status](architecture/research/03-research-status.md) owns delivered-request status and pending work. The [26 October Gloaming readiness review](architecture/research/03-gloaming-readiness.md) records the initial source/package review; the [package distribution guide](architecture/implementation/03-foundation-implementation.md#package-distribution-and-ci) owns current adoption and CI setup. [Folio integration](hiring/03-folio-integration.md) and [technical reuse evidence](architecture/research/03-reuse-evidence.md) preserve revision-pinned sources and proof limits. External workflow findings now sit beside [personal-work behavior](platform/02-personal-work.md#external-reference-context) and [absence behavior](personnel/02-absence.md#external-reference-context).

The former appendix documents have been reconciled into these owning subjects. Membership-suspension handoff references were removed after the founder confirmed delivery; no local copy is required. [Coverage](coverage.md#evidence-limitations) records remaining evidence limits.

The 29 October [public web/PWA assessment](architecture/research/03-public-web-and-pwa-research.md)
records deferred rendering and future update/offline options. The active
[Gloaming library implementation request](handoffs/2026-10-29-gloaming-agent-persistence.md)
records the delivered packages and adoption status; it supersedes the historical first-consumer handoff.
The [native agent persistence increment](architecture/implementation/03-agent-persistence-implementation.md)
records the Gloaming-backed consumer composition and package-adoption evidence.
