# Shared authoring assistant

`@umbrine/assistant` owns the reusable `AssistantPanel`: private conversation presentation,
localized messages/timestamps, a user-facing activity timeline, instruction entry, change scope, pending/error feedback and
proposal application/discard/new-conversation controls. It composes `@umbrine/ui` shadcn
Base UI controls and shares the customer theme, including the explicit Tailwind source scan.

Applications supply stable message IDs, optional historical artifact content, availability, pending/error state, scope options, proposal content
and callbacks. They own transport/query keys, permissions, saved background notes, workflow sessions and
the business effect of adoption. The package has no provider SDK, Hiring DTO or application
account dependency. Instructions are protected by the shared unsaved-changes registry.

Hiring's `CriterionAssistant` and `useCriterionConversation` demonstrate the integration.
Generation/refinement creates a proposal; applying it and publishing the record remain separate
actions. Failed requests leave instructions available for another explicit attempt.
Earlier proposal content uses shared Base UI collapsibles; the application supplies the typed
content renderer. This package never parses native model context or technical executor traces.

`AssistantWorkspace` opens with the editor/content at full width. From the `lg` breakpoint,
its layout switch offers full-width content, full-width assistant and a side-by-side split view.
Smaller screens use a sticky Definition/Assistant view switch instead of putting the assistant
after a long form. Controlled Base UI collapsibles keep both views mounted, so switching,
record tabs and resizing preserve unsent instructions and the application-owned conversation.
The switch uses pressed buttons with explicit controlled-panel IDs, without overriding native
tab-panel visibility or mounting duplicate composers.

View modes now compose the shared Base UI Toggle Group. The split uses keyboard-accessible
resizable panels while retaining the single mounted editor/composer; widths last for the mounted
workspace. Conversation turns use shared Message/Bubble, activity markers and proposal disclosure.
These are sanitized user-facing activities and application-supplied artifacts, not model reasoning
or executor traces. The instruction/send surface uses Input Group and keeps its existing explicit
submission, unsent-text guard and failure retention. No AI SDK, new protocol or additional
inference is introduced by these presentation components.
