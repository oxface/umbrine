# Shared package guidance

For shared React/UI/hooks, follow the [frontend conventions](../docs/architecture/03-coding-conventions.md#frontend-behavior).
The app-shell package owns the common customer session/organization-selection lifecycle through
an injected organization loader and optional navigation adapters. Keep feature routes, account
state and business operations in their applications. Package exports are the consumer contract;
extend existing primitives and semantic theme tokens before adding another implementation.

Shared business-form adapters compose TanStack Form with the existing Base UI fields and controls;
collection controls compose TanStack Table. Keep form state/validation separate from presentation
and application-owned transport, autosave and business transitions.

The root instructions own staging and verification. Portal-specific feature/routing rules live
in `apps/AGENTS.md` and apply when working on their application consumers.
