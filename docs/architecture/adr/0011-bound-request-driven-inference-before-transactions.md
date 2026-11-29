---
status: accepted
recorded: 2026-11-29
---
# Bound request-driven inference before module transactions

Request-driven authoring retains a module transaction across provider execution so native history,
checkpoints, the selected head and business effects can commit together. Protect manual work with
one shared native HTTP concurrency policy for generating/refining operations, rejecting excess
requests before tenant admission and long module transactions rather than queueing them.

**Implementation decision during first-release hardening.** A limiter inside the provider client
would run after callers already hold database connections: queued requests could exhaust the
shared customer pool before the limiter protects anything. Native authentication/authorization,
including policy-driven actor resolution, still precedes concurrency admission. The limiter
grants no business authority and does not replace physical-call spending reservations.

Reads, ordinary business writes and proposal Apply/Discard stay outside the policy. A saved
proposal waiting for a later human decision consumes no permit. Each Server process owns its
request limit; database allowance remains installation/organization-wide. The
[inference guide](../implementation/03-inference-evals-implementation.md#request-concurrency)
owns tunable limits and pool headroom.

Moving provider execution outside the owning transaction or into durable workers requires a
separate consistency/recovery design under [native agent execution](0009-use-microsoft-agent-framework.md).
This decision adds no queue or workflow runtime.
