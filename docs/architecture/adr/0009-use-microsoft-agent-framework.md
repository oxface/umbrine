---
status: accepted
recorded: 2026-10-28
---
# Use Microsoft Agent Framework for AI execution and workflows

Use Microsoft Agent Framework for agents, sessions, context/history providers, native tools,
graph execution, typed human-input ports and checkpoints. Use its evaluator integration and
Microsoft.Extensions.AI.Evaluation reporting for deterministic checks and model judges.
Provider composition supplies `IChatClient`; domain workflows remain independent of the vendor.

**Rationale: explicitly requested on 28 October 2026.** Reimplementing these mechanisms creates
avoidable risks around restored sessions, waiting nodes and request correlation. Prefer the
framework's implementations over the initial bespoke drafting transport and result format;
Umbrine retains domain validation, authorization, budgets, checkpoint-head selection and
business effects. Checkpointed in-process execution is distinct from distributed durable hosting;
evaluate Microsoft's Durable Task integration when that hosting boundary is introduced.

[Pinned research](../implementation/03-agent-framework-api.md) records the API and hosting distinctions;
[the implementation guide](../implementation/03-inference-evals-implementation.md) owns delivered behavior and proof.
