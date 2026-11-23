# Customer portal shell

`CustomerShell` owns shared authentication presentation, app discovery and account controls.
`createPortalShell` supplies the complete customer shell, including session/recovery,
the standard brand, Apps menu, organization selector, account controls, activity, appearance and
the unsaved-change guard and routed outlet. Each portal exports a shell from configuration: application ID, injected
environment, organization loader and optional feature navigation/destination adapters. The shell
owns the actor-scoped organization query and reads organization context from active router matches.
The injected loader owns transport; feature queries and the QueryClient instance remain in the
application. `PortalNavigationMenu`
uses the shared Base UI Sheet for a left navigation drawer on desktop and mobile; application
links keep their native link semantics and close the drawer after selection.

The shell's internal customer catalogue owns IDs, translation keys, icons, origin environment
keys and cross-portal entry paths. It builds contextual links from the injected
`VITE_*_ORIGIN` values and selected organization, so adding a customer application does not
require editing every portal's header. Each portal retains its typed internal routes and menu
definitions. Organization switching uses the catalogue entry by default; a destination adapter
can preserve the current feature's collection. The shared Manage organizations action opens the
Organization portal. Native router navigation retains unsaved-change protection. `CustomerShell` renders the resulting
descriptors without branching on application IDs. The workforce portal is not a customer
catalogue entry.

For example, a portal with a feature menu exports:

```tsx
export const ApplicationShell = createPortalShell({
  application: 'growth',
  environment: import.meta.env,
  loadOrganizations: api.organizations,
  navigation: GrowthNavigation,
});
```

## Request and save feedback

`createPortalQueryClient` supplies consistent error handling and reports completed writes to
the shell activity indicator. Native TanStack fetching/mutation state drives loading, saving and
working states. The shared unsaved-change registrations take precedence over a previous saved
message. A successful write shows “Changes saved” briefly after all asynchronous mutation callbacks finish; local `SaveStatus` remains useful
beside an autosaved draft. Errors never report successful persistence.

`meta` is TanStack Query's optional custom metadata object. `errorDisplay` and `activity` are
Umbrine conventions consumed by the query/mutation caches and shell indicator, not built-in
TanStack behavior. Active first reads also drive the shell main landmark's `aria-busy` alongside
routing. Cached refreshes, disabled queries and inactive prefetches do not block. Optional reads
that do not determine screen usability can declare `screenReadiness: 'background'`.
On a full-page customer portal load, the document's startup cover stays visible through session
resolution, routing and active first reads. Once loaded, route changes use the usual in-page
feedback. `query-meta.ts` registers their types globally. `errorDisplay: 'inline'` leaves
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
