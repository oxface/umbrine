# Umbrine UI

`@umbrine/ui` is the private pnpm package for shared controls, component variants and
Tailwind theme tokens. Application routes, business rules and account state stay in
applications; layout composition lives in `@umbrine/app-shell`.

Button, Input, Badge, Checkbox, Tabs, Card, Dropdown Menu, Table, Select, Sheet, Alert Dialog, Combobox, Input Group and Textarea come from the official shadcn **Base UI** registry
(`base-nova`). The pinned shadcn 4.22.1 CLI installs the original controls; Table, Select and
Sheet source was retrieved from the same official registry during the 28 October list lab. These are owned source files,
not a dependency on a prebuilt shadcn component library. Their upstream MIT license is
retained in [LICENSE.md](LICENSE.md). Umbrine customizes the palette and default button/input
height to 44px, including the default Select trigger; compact Select triggers remain 36px.

```tsx
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';
```

Import `@umbrine/ui/styles.css` once from each application's main stylesheet. It owns the
Tailwind import, semantic theme tokens and an explicit source scan for shared components.
Prefer the shadcn **Base UI** registry for new shared controls, using Tailwind utilities and
semantic theme tokens for styling, variants and states. Reuse these controls in both portals.
Keep custom CSS focused on theme definitions and necessary base styles. Simple semantic
helpers such as `ErrorMessage` use Tailwind directly. Icons use the pinned `lucide-react`
package matching the configured icon library.

Keep page-specific spacing/layout in the application. Use `buttonVariants()` for navigation
anchors so they retain link semantics, and `Button` for actions.

From the repository root:

```bash
pnpm ui:add dialog
pnpm check:web
```

The application's `components.json` directs shared controls into this package and keeps
application blocks local. It and the package configuration use the same Base UI style.
Review generated source/dependency/theme changes and format them with repository tooling;
regeneration can replace local customizations. Add components as they become useful.

`RecordTabs` composes accessible horizontal record sections with a scrollable mobile tab strip.
`AuditHistory` renders shared activity metadata and states; each application supplies its typed
event adapter. `SaveStatus` presents draft persistence separately from business application.
These helpers use Tailwind and semantic theme tokens. Import shared styles once; source scanning
includes the app-shell package as well as UI controls.

The generated Tabs source is adapted to Base UI 1.9.0's `data-orientation` attributes. Review
registry output against installed dependency contracts when regenerating; a pinned generator
does not freeze the remote registry. Dropdown menu labels belong inside a menu group.

The consuming Vite app runs React Compiler over application and linked workspace source.
The package exposes source exports for that build; it has no separate bundling step.

`CollectionResults`, `CollectionSettings`/`CollectionColumns`, `CollectionPagination` and
`FieldSelect` provide the production collection presentation. `collectionTableFeatures` composes
TanStack Table 9.3.1 sorting, visibility/order and client pagination for **complete authorized
arrays**. Server-paged/cursor collections need their own feature/query configuration rather
than applying this pagination again. Applications own typed queries, filters, column definitions,
commands and preference schemas. The People collection is the first consumer; it supplies only
its actual summary fields and does not enable selection without a batch operation.

`SheetContent side="responsive"` opens on the right from `sm` upward and at the bottom below
that breakpoint, with a bounded scrolling body supplied by `CollectionSettings`. Escape and
Done dismiss it using Base UI focus management. `CollectionResults` uses an explicit Table
subscription around state-dependent rendering so React Compiler does not skip table updates.
`useLocalPreferences` reads/writes UI preferences with storage-failure fallback; the application
must validate the stored value and remount the collection when its scoped key changes. It does
not persist records or synchronize tabs/devices.

Generated Select icons use explicit children instead of a `render` replacement so Base UI
1.9.0 does not inject its fallback arrow into the SVG. Table and Sheet borders explicitly use
the shared border token; the unmodified registry assumes an application-wide border default.

All shared user-facing labels use `@umbrine/i18n`'s typed `common` namespace, including accessible
control names, counts, save states and history metadata. Applications supply localized column
labels, record links and event descriptions. `CollectionResults` accepts an optional `recordLink`
factory for a native identity/name link; routing stays with the application. Plain clicks on
other desktop cells or mobile-card content follow that link. Keyboard/new-tab interactions,
inline controls and text selection keep their own behavior. There is no trailing open button.

`AlertDialog` is also sourced from the official `base-nova` registry. It owns modal semantics,
focus trapping and return, and Escape handling for membership suspension and unsaved-draft
navigation. Applications supply the consequence text and resolve the action. Its popup is
bounded to the viewport and its footer uses the shared border token. Full page unloads retain
the browser's native unsaved-change prompt; browser policy does not permit replacing that UI.

`UnsavedChangesDialog` composes Alert Dialog with common translated text and `open`, `onStay`
and `onLeave` props. The consuming application owns navigation blocking, dirty/save state and
what those callbacks do; the shared UI has no router or Personnel dependency.

`Combobox` provides the shadcn Base UI autocomplete, with owned Input Group/Textarea dependencies.
The control shares the 44px input height, translated toggle/clear labels and theme tokens. Its
empty-results live region stays mounted instead of being hidden with `display: none`, matching
Base UI 1.9.0's accessibility contract. Applications own candidate queries and selection; the
member linker filters its complete loaded candidate list immediately using the active locale.
Server-side search can later debounce requests without delaying the input or keyboard navigation.

## Navigation guards and feedback

Mount `UnsavedChangesProvider` once beneath the portal router (the shared app-shell adapter
handles this). Editors pass `useUnsavedChanges` their dirty or in-flight state; modal close calls
the shared controller's `confirm()` and closes only on acceptance. The provider owns the sole
dialog, while the router adapter owns route and native before-unload integration.

In-flight ends when the server has accepted the save. A mutation stays pending until the refreshes
its `onSuccess` awaits have ended, so use `useRefreshPhase` to tell the two apart:
`useUnsavedChanges(dirty || (save.isPending && !refresh.isActive(save)))`.

`NotificationsProvider` renders Base UI Toast primitives. The shared portal query client reports
unowned failures there; forms with inline validation/recovery mark their requests accordingly.
`QueryContent` owns loading/error/retry presentation, and root render failures use the shared
portal recovery screen. `PeoplePicker` now delegates selection/filter state to its hook and
option presentation to a separate component, keeping the public view focused on composition.

## Server-paged collections and fields

`useServerCollection` supplies shared page/search/sort state and debounced search, resetting the
page after query changes. Use TanStack's `manualPagination` and `manualSorting` with the returned
server rows/total count. `CollectionResults`, `CollectionPagination` and `CollectionSettings`
remain shared presentation. See [Hiring's implementation](../../docs/hiring/03-criterion-authoring-implementation.md#pagination)
for the matching backend contract and its offset/snapshot limits.

`TextField` composes native Base UI Field label/control/description with the shadcn Input/Textarea.
It keeps textarea content out of its accessible label and supplies generated control association.

Select popups use content width bounded by the available viewport and allow long option labels
to wrap. Field-level triggers can still choose a compact width. Record tabs allow horizontal
scrolling while suppressing accidental vertical scrollbars. Prefer grid gaps for form layouts
when individual children also reset their own margins.

Prefer components for repeated markup and behavior; global CSS remains appropriate for tokens,
base defaults, shared layout, custom utilities and third-party integration. Use cascade layers
where utilities should override shared CSS. Icon-and-text actions already compose `Button` with
a decorative Lucide child; a new visual variant is not needed merely to add an icon. Icon-only
actions use an icon size and an accessible label. Add a semantic command wrapper when it owns
shared behavior, rather than making one wrapper per icon.
