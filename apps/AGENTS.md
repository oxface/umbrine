# Portal guidance

For portal changes, follow the [frontend conventions](../docs/architecture/03-coding-conventions.md#frontend-behavior)
and [feature/routing ownership](../docs/architecture/03-ui-and-calendar.md#frontend-ownership-and-routing).

- Keep routes and entrypoints to composition; place business views, hooks and transport inside
  the owning feature. Split hooks/components when their state or behavior differs materially.
- Compose shared shadcn Base UI/Tailwind primitives and semantic theme tokens. Reuse the existing
  feedback, query-state, TanStack Table collections and unsaved-change patterns. Follow the
  linked conventions for TanStack Form adoption and shared field composition.
- Name transport operations and hook state by their role. Separate save acknowledgement from
  replacement of editable fields; keep newer unsaved edits intact during autosave responses.
- Configure the shared customer shell for common session/organization navigation. Keep feature
  account state, transport, navigation definitions and business behavior in the application.
  Exercise meaningful affected flows on desktop/mobile through the isolated browser workflow.

The root instructions own staging, formatting and verification.
