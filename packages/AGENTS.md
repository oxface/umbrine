# Shared package guidance

For shared React/UI/hooks, follow the [frontend conventions](../docs/architecture/03-coding-conventions.md#frontend-behavior).
Keep presentation and reusable mechanics independent of portal routes, account state and business
operations. Package exports are the consumer contract; extend existing primitives and semantic
theme tokens before adding another implementation.

The root instructions own staging and verification. Portal-specific feature/routing rules live
in `apps/AGENTS.md` and apply when working on their application consumers.
