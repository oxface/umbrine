# Customer portal shell

`CustomerShell` owns shared authentication presentation, app discovery and account controls.
`OrganizationPortalShell` adds the standard brand and organization selector. Applications supply
their organization query results, links, route selection and callbacks. `PortalNavigationMenu`
uses the shared Base UI Sheet for a left navigation drawer on desktop and mobile; application
links keep their native link semantics and close the drawer after selection.

`useCustomerApplications` owns one static customer catalogue of IDs, translation keys and icons.
Each portal supplies its contextual destination URLs and current application. `CustomerShell`
renders those descriptors without branching on application IDs. The workforce portal is not a
customer catalogue entry.

## Request and save feedback

`createPortalQueryClient` supplies consistent error handling and reports completed writes to
the shell activity indicator. Native TanStack fetching/mutation state drives loading, saving and
working states. The shared unsaved-change registrations take precedence over a previous saved
message. A successful write shows “Changes saved” briefly; local `SaveStatus` remains useful
beside an autosaved draft. Errors never report successful persistence.

`meta` is TanStack Query's optional custom metadata object. `errorDisplay` and `activity` are
Umbrine conventions consumed by the query/mutation caches and shell indicator, not built-in
TanStack behavior. `query-meta.ts` registers their types globally. `errorDisplay: 'inline'` leaves
the error with the owning form; the default/`toast` choice uses shared error notifications.

Mutations default to save feedback. Set `meta: { activity: 'work' }` for operations such as AI
generation that should show working progress without announcing a saved business edit. Other
metadata, including `errorDisplay: 'inline'`, remains independent.

For async work outside TanStack Query, `usePortalActivity().run(operation, successMessage?)`
provides the same pending/success channel. It rethrows failures for the caller's existing error
handling. Supply translated custom messages; transport clients retain stable server codes.
Activity state is transient presentation, not durable process state or an audit trail.

The indicator is in the desktop header and a compact floating status on narrow screens. Theme
colors come from the shared UI semantic tokens. Keep domain validation and business decisions
in the owning application/module.

## Appearance and footer

`AppShell` includes the shared Base UI Light/Dark/System menu, also on signed-out and workforce
screens. `@umbrine/ui/lib/theme` owns the browser preference and OS-mode subscription; every
portal's Vite HTML transform installs its pre-paint bootstrap. A host-scoped cookie shares the
selection across local portal ports, while local storage/focus events update other tabs.
The root `dark` class switches semantic palette tokens and Tailwind dark variants together.
The shell's flex layout reserves the remaining viewport height for main content, keeping its
footer below content at both short and long page heights.
