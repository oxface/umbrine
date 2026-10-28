# Personnel documentation

People/HR management, employment relationships, dated unit/location affiliations/reporting relationships and absence records. [Organization](../organization/index.md) owns structure definitions; Employee Portal presents permitted employee self-service.

## Reading order

| Document | Read for |
| --- | --- |
| [01-overview.md](01-overview.md) | Audience, journeys and scope |
| [01-domain.md](01-domain.md) | People and company relationships, baseline working hours, position/HR assignments, confirmed skill levels, onboarding/offboarding, affiliations/reporting, probation/presets and PIP vocabulary |
| [02-people-and-relationships.md](02-people-and-relationships.md) | Person records, restricted HR, HR responsibility, concurrent positions/history/direct management, future staffing's baseline working hours, confirmed skill levels/reassessment, dated affiliations/reporting and PER acceptance cases |
| [02-onboarding-and-offboarding.md](02-onboarding-and-offboarding.md) | Presets/AI preparation, onboarding deadline changes/result validity, offboarding deadlines/end-date changes, separate access review, HR coordination, lifecycle, returning people/access handover and ONB/OFF/RET acceptance cases |
| [02-probation.md](02-probation.md) | Probation ownership, the founder's full-assessment example, reusable setup, employee participation, direct HR decision authority, extensions/cancellation and business completion walkthrough |
| [02-performance-improvement.md](02-performance-improvement.md) | Deferred PIP journey: preparation/initiation, employee participation, acknowledgment, progress/outcomes, amendments, direct HR authority and remaining design |
| [02-absence.md](02-absence.md) | Leave, approvals, accepted coverage, sickness, future cancellation, availability privacy and ABS acceptance cases |
| [03-people-implementation.md](03-people-implementation.md) | Delivered profiles/drafts, explicit account linking, responsible-HR assignments, permissions, tenant protection, hosts and checks |
| [03-probation-research.md](03-probation-research.md) | Dated employer-policy and HR-product evidence, limits and candidate design implications |

## Ownership and dependencies

The [probation research note](03-probation-research.md) records external evidence rather than an implementation design. Shared dependencies: [identity/permissions](../architecture/03-identity-and-isolation.md), [Projects](../projects/index.md), [Growth](../growth/index.md) and [platform actions/calendar](../platform/index.md). Open questions remain in the behavior documents.

Shared [foundation acceptance criteria](../platform/02-foundation-acceptance.md#business-authority-and-personnel-preparation) exercise pre-account preparation, trusted linking and the distinction between business permission and HR assignment.

[Personnel acceptance cases](02-people-and-relationships.md#business-acceptance-cases) exercise concurrent positions, scoped position/HR-assignment authority, dated affiliations/reporting and coordinated retirement with preserved history. The owning rules retain their focused exceptions.

## Decisions

- [0001: Keep Personnel records independent of user accounts](adr/0001-people-independent-of-accounts.md)

These are retrospective records of existing decisions. Rationale sources and later confirmations are recorded in each ADR.
