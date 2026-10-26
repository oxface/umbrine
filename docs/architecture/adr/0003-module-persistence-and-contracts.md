---
status: accepted
recorded: 2026-10-15
record_type: retrospective
---
# Preserve module persistence ownership and explicit contracts

Each module owns its persistence model, writes and migrations. Peers consume selected Contracts or deliberately maintained read models. Start with `{Module}` and `{Module}.Contracts`; application presentation does not transfer data ownership.

**Rationale: documented in the existing discussion notes.** Explicit ownership prevents combined user experiences from creating a shared domain model and preserves useful extraction seams. The notes expressly avoid promising effortless later extraction.

Current design: [module, contract and host design](../03-structure-and-stack.md#modules-contracts-and-hosts).
