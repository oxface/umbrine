# Shared authoring assistant

`@umbrine/assistant` owns the reusable `AssistantPanel`: private conversation presentation,
localized messages/timestamps, a user-facing activity timeline, instruction entry, change scope, pending/error feedback and
proposal application/discard/new-conversation controls. It composes `@umbrine/ui` shadcn
Base UI controls and shares the customer theme, including the explicit Tailwind source scan.

Applications supply stable message IDs, optional historical artifact content, availability, pending/error state, scope options, proposal content
and callbacks. They own transport/query keys, permissions, saved Context, workflow sessions and
the business effect of adoption. The package has no provider SDK, Hiring DTO or application
account dependency. Instructions are protected by the shared unsaved-changes registry.

Hiring's `CriterionAssistant` and `useCriterionConversation` demonstrate the integration.
Generation/refinement creates a proposal; applying it and publishing the record remain separate
actions. Failed requests leave instructions available for another explicit attempt.
Earlier proposal content uses shared Base UI collapsibles; the application supplies the typed
content renderer. This package never parses native model context or technical executor traces.
