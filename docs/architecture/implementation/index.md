# Architecture implementation records

Delivered technical mechanisms, setup instructions, verification and remaining limits.
[Architecture guidance](../index.md) owns durable direction and ADRs;
[research](../research/index.md) owns supporting source/option evidence. These records do not
imply that unverified production behavior or pending business scope has been delivered.

## Reading order

| Document | Read for |
| --- | --- |
| [03-foundation-implementation.md](03-foundation-implementation.md) | Source ownership, local setup, immutable package distribution, development tooling and first-slice verification |
| [03-invitations-implementation.md](03-invitations-implementation.md) | Recipient proof, invitation lifecycle, transactional email delivery, acceptance/replay and local identity policy |
| [03-business-roles.md](03-business-roles.md) | Organization-defined roles, additive grants, membership, history and UI |
| [03-inference-evals-implementation.md](03-inference-evals-implementation.md) | Native MAF criterion agent/review graph, Foundry parameters, recovery and deterministic/judge eval reports |
| [03-agent-persistence-implementation.md](03-agent-persistence-implementation.md) | Shared EF checkpoint/history/transcript adapters, native lifecycle helpers, visible history and library-adoption boundaries |
| [03-text-formatting.md](03-text-formatting.md) | Reusable native formatting agent, shared Markdown fields/rendering, explicit field adoption and assistant focus views |
| [03-browser-review-workflow.md](03-browser-review-workflow.md) | Prepared E2E sessions, requested local review with manual sign-in, inference boundaries and private browser evidence |

Application records remain in [Personnel](../../personnel/03-people-implementation.md) and
[Hiring](../../hiring/03-criterion-authoring-implementation.md). External library delivery requests
are tracked under [handoffs](../../handoffs/index.md), separately from implemented capabilities.
