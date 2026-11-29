# Architecture implementation

Current setup and technical mechanisms. The [architecture index](../index.md) owns direction and
ADRs; the [testing guide](../03-testing-and-performance.md) owns verification responsibilities.
Production and pending business behavior require their own evidence.

## Reading order

| Document | Read for |
| --- | --- |
| [03-foundation-implementation.md](03-foundation-implementation.md) | Source ownership, local setup, immutable package distribution, development tooling and verification commands |
| [03-gloaming-adoption.md](03-gloaming-adoption.md) | Published package ownership, upgrades and consumer compatibility verification |
| [03-version-handling.md](03-version-handling.md) | Shared product/build identity, release input checks and independent persisted compatibility versions |
| [03-invitations-implementation.md](03-invitations-implementation.md) | Recipient proof, invitation lifecycle, transactional email delivery, acceptance/replay and local identity policy |
| [03-business-roles.md](03-business-roles.md) | Organization-defined roles, additive grants, membership, history and UI |
| [03-inference-evals-implementation.md](03-inference-evals-implementation.md) | Native MAF agents/review graphs, OpenAI/Foundry parameters, recovery and deterministic/judge eval reports |
| [03-agent-persistence-implementation.md](03-agent-persistence-implementation.md) | Shared EF checkpoint/history/transcript adapters, native lifecycle helpers, visible history and library-adoption boundaries |
| [03-text-formatting.md](03-text-formatting.md) | Reusable native formatting agent, shared Markdown fields/rendering, explicit field adoption and assistant focus views |
| [03-browser-review-workflow.md](03-browser-review-workflow.md) | Prepared E2E sessions, requested local review with manual sign-in, inference boundaries and private browser evidence |
| [03-agent-framework-api.md](03-agent-framework-api.md) | Version-pinned native agent/session/graph/checkpoint/evaluation API reference |

Application mechanisms remain in [Personnel](../../personnel/03-people-implementation.md),
[Hiring](../../hiring/03-criterion-authoring-implementation.md) and
[Growth](../../growth/03-assistance-implementation.md).
