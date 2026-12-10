---
status: accepted
recorded: 2026-11-29
amended: 2026-12-09
---
# Bound request-driven inference before module transactions

Request-driven authoring retains a module transaction across provider execution so native history,
checkpoints, the selected head and business effects can commit together. Protect manual work with
one shared native HTTP concurrency policy for generating/refining operations, rejecting excess
requests after tenant admission but before long module transactions rather than queueing them.

**Implementation decision during first-release hardening.** A limiter inside the provider client
would run after callers already hold database connections: queued requests could exhaust the
shared customer pool before the limiter protects anything. Native authentication/authorization,
including actor resolution, and the existing membership-aware organization lookup precede
concurrency admission. Refused tenant requests never reach the limiters. The limiter grants no
business authority and does not replace physical-call spending reservations.

Reads, ordinary business writes and proposal Apply/Discard stay outside the policy. A saved
proposal waiting for a later human decision consumes no permit. Each Server process owns its
request limits; database allowance remains installation/organization-wide. The
[inference guide](../implementation/03-inference-evals-implementation.md#request-concurrency)
owns tunable limits and pool headroom.

**Amendment (2026-12): fair, chained limits.** The first release used one process-wide limit of
eight permits. A permit lasts for the whole request, including tool turns and provider calls of up
to 900 seconds, so a single employee could start eight generations and every other user and
organization on that replica received HTTP 429 for minutes. The single limit is replaced by three
native concurrency limits chained with `PartitionedRateLimiter.CreateChained`, checked from the
narrowest to the widest: **per authenticated account** (default 1), **per organization** (default
4, keyed by the admitted organization's stable ID across current and historical addresses)
and **per Server process** (default 32, still bounded by half the Customer connection pool).
The rejection names the limit that was hit as
`user`, `organization` or `server`. All values are host-configurable positive options. Limits
remain per process, so capacity scales with Server instances. There is still no queue.

The process ceiling is not the real capacity limit: each in-flight conversation holds a database
connection and an open transaction while the provider runs. Releasing the connection during
provider execution is recorded as a scalability follow-up in the inference guide and is not part
of this decision.

Moving provider execution outside the owning transaction or into durable workers requires a
separate consistency/recovery design under [native agent execution](0009-use-microsoft-agent-framework.md).
This decision adds no queue or workflow runtime.
