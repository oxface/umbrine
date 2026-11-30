# Platform documentation

Shared product behavior, admission/availability and cross-application conventions. These documentation subjects do not establish backend module packaging.

## Reading order

| Document | Read for |
| --- | --- |
| [01-overview.md](01-overview.md) | Purpose, audiences, journeys and boundaries |
| [01-domain.md](01-domain.md) | Admission, permission, availability and authoring-context vocabulary |
| [02-organizations-and-access.md](02-organizations-and-access.md) | Organizations, independent controls, membership suspension/readmission and wind-down |
| [02-foundation-acceptance.md](02-foundation-acceptance.md) | Working acceptance criteria for registration, organization creation/admission, personal invitations, initial grants and separate business authority, roles, Personnel linking and independent availability/funding |
| [02-personal-work.md](02-personal-work.md) | Inbox, responsibility readiness, notifications and reminders |
| [02-data-and-content.md](02-data-and-content.md) | Attachments, required baseline imports/repeat corrections and IMP acceptance cases, export direction, definition history and removal |
| [02-ai-assistance.md](02-ai-assistance.md) | Core AI direction, manual/AI-assisted authoring, saved context, refinement/resumption, private dialogue, human authority and inference privacy/funding |
| [02-shared-conventions.md](02-shared-conventions.md) | Interaction, contextual people selection, independent assessments, language, calendars, views, service and audit expectations |
| [02-product-help.md](02-product-help.md) | Dedicated global Markdown Help slice, shared catalogue/reader, contextual controls, article ownership and acceptance |
| [03-baseline-import-runbook.md](03-baseline-import-runbook.md) | Prepare bounded CSV batches for a customer migration and resume from its progress ledger |

## Ownership and dependencies

Implementation mechanisms live in [architecture](../architecture/index.md). Employee presents personal work; business modules retain its meaning. [Coverage](../coverage.md) links the remaining questions.

## Decisions

- [0001: Keep product availability controls independent](adr/0001-independent-availability-controls.md)
- [0002: Start with product-defined processes and individual actions](adr/0002-product-defined-processes.md)
- [0003: Wind down capabilities and retain data in place](adr/0003-wind-down-and-in-place-retention.md)
- [0004: Readmit the retained membership with fresh authority](adr/0004-membership-readmission.md)

Rationale sources and later confirmations are recorded in each ADR.
