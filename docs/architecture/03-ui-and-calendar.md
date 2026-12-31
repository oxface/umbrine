# UI contracts, localization and dates

[Shared product conventions](../platform/02-shared-conventions.md) own user-visible behavior. This document owns technical representations and pending validation.

## Appearance and page layout

All customer and workforce portals provide Light, Dark and System appearance from the shared
shell. System is the default. Shared semantic tokens own both palettes; application styles must
use those tokens rather than fixed light surfaces. The appearance choice is browser presentation,
not an organization permission or an AI input.

The shared bootstrap applies the saved mode before rendering, and System follows OS changes.
A host-scoped preference cookie shares the choice across local portal ports; local storage and
focus/storage notifications synchronize browser tabs. This is not an account preference service
or a cross-device setting. Standard pages use a full-viewport flex layout: their footer follows long
content and reaches the viewport bottom on short pages without overlaying the main content.

Operational screens declare optional `staticData.contentLayout: 'workspace'` in their route.
The shared customer shell reads active matches, with the deepest explicit layout taking precedence.
Workspace mode allocates dynamic viewport height to natural header/footer rows and the remaining
content row; nested flex/grid panes use `min-height: 0` and their own scrolling. Ordinary routes
default to `standard`. Shared shells must not recognize feature URL strings or measure DOM offsets
to size working panes. See [TanStack static route data](https://tanstack.com/router/latest/docs/guide/static-route-data).

## Frontend ownership and routing

Use a feature-first structure in every portal. `src/app` composes its shell, router and
application-owned navigation definitions; `src/routes` contains thin TanStack Router file routes.
Route files validate URL search state, read typed parameters and pass them into feature views.
Keep record-specific state keyed to its organization/identity when navigating between records.

Group business capabilities under `src/features/<capability>` with their views, components,
hooks and transport colocated. Split growing capabilities by workflow, for example Criteria's
`library`, `editor`, `revisions` and `defaults`, rather than global component/hook directories.
Use `src/shared` for actual reuse within a portal; workspace packages own cross-portal UI and
behavior. Features can consume another feature's explicit API or read-only preview without
moving business ownership into a generic component. Shared components receive data/callbacks;
feature queries, permissions, mutations and navigation remain in the owning feature.

Criteria and Opening types have independent list hooks and views. Shared library controls own
only table state/preferences and presentation. Opening type scope components change exact
criterion-revision references, order and removal; rubric editing belongs to the Criterion editor.

File routing works with React/Vite without TanStack Start. Group route segments in directories;
add a layout route only when its UI actually wraps descendant screens. A directory alone is
organizational, so historical revisions need not mount the current editor. The Vite plugin runs
before React and splits route components automatically. Native `tsr generate` also runs before
standalone type checks/builds, including editor checks, so clean checkouts do not need a dev server.
Commit `routeTree.gen.ts` as generated output; regenerate it rather than editing it. Lint,
formatting and editor search exclude it.

Applications provide typed, translated navigation items from their own definitions arrays;
`@umbrine/app-shell` renders the shared responsive menu and matches active path segments.
`createPortalShell` supplies the complete customer shell from an application ID,
injected environment and organization loader, with optional feature-menu and organization-destination
adapters. It owns session/recovery presentation, the account-scoped organization query, organization
route context, switching, app discovery, account controls, unsaved-change protection and the routed outlet. Transport and
feature-specific queries remain application-owned. Its catalogue owns cross-portal entry links
and their origin keys. The organization query keeps the shared `['organizations', actorId]` cache
identity and runs only after session success; the cache instance remains the portal's QueryClient.
The shell reads active router matches for the organization and uses native navigation so unsaved
changes still block organization switches. Manage organizations opens the Organization portal.
Customer app discovery excludes the separate workforce portal.
Organization switching returns to the current feature's collection/settings destination, without
carrying an individual record into another organization. Single-destination portals need no
artificial menu. This is a lightweight ownership convention, not the full Feature-Sliced Design
layer taxonomy. Follow the official [TanStack route-tree conventions](https://tanstack.com/router/latest/docs/framework/react/routing/route-trees) when adding routes.

### Record navigation and actionable feedback

Use the shared `PageLayout` for page headings, command areas and content. Its grid gap preserves
vertical spacing independently of typography margins. Keep controls that belong to the same
heading or collection in one child group.

Primary collections open their records as navigable detail pages with stable links. An aggregate's child requirements, findings, assignments and evidence may use overlay panels inside that workspace. A short create panel can lead into the created record's page. Settings entries without a substantial detail workspace can retain compact editors. My reviews opens an objective review page; the Hiring interviewer registry opens the interviewer profile page. Opening-specific interviewer expertise remains contextual child work.

Show the current workflow outcome together with its permitted reason, attribution, affected work and next action in the working view. A returned status cannot require opening history to discover the requested revision. History retains earlier events; contextual Help explains general rules. Stage/privacy filtering belongs to the business read model, including explicit revision recipients. Shared `WorkflowNotice` owns presentation only. Closed PPRs initially open their released result.

### Authentication and request proof

Private route files live below the pathless `_authenticated` layout. Its `beforeLoad` uses
`@umbrine/auth/router` with the portal's QueryClient, supplied through typed root context.
Customer and Workforce adapters use separate session endpoints/clients and query keys. Session
hooks, guards and CSRF requests share their owning portal's cache, with a 60-second freshness
window and no retries. Returning to a document (the visibility/focus event) always revalidates
the session, even inside that window. Backend authorization remains authoritative on every request.

Each portal binds its QueryClient to the cookie session's lifecycle once at startup
(`configureCustomerSession`/`configureStaffSession`, implemented by `@umbrine/auth`'s
`session-lifecycle.ts`). When the session ends, is refused (4xx other than 408/429) or is replaced
by another identity, every other cached query and mutation result is removed, which also cancels
reads still in flight. A transient failure keeps the confirmed identity. Open documents of the
same portal exchange lifecycle signals over a per-portal `BroadcastChannel`:

- Submitting sign-out announces it. Other documents purge protected state and show the sign-in
  state without requesting the session, so their request cannot overtake the sign-out; returning to
  such a document revalidates it.
- A document that observes a refused session announces sign-out; one that observes a signed-in
  identity announces it, and documents showing a different identity reload their session.
- A document restored from the back/forward cache, or resumed after the browser froze it, keeps its
  authenticated content mounted but hidden (React `Activity`) until a fresh session response
  arrives. Unsaved work survives a confirmed session; a refusal unmounts it.

`BroadcastChannel` is scoped to one origin. Portals on another origin, including local portals on
other ports that share the host cookie, learn of a sign-out when they next revalidate (focus,
resume, navigation or a refused request). Vite's default browser targets all support it, so there
is no storage-event fallback.

Only a 401 during actual navigation starts a document navigation to `/auth/login`, preserving
the requested local path/search. Speculative preloads never start sign-in. A 403 or unavailable
session endpoint reaches the existing shell recovery UI. A successful session retry also
invalidates the router so blocked routes load again. Public `/` entries keep the existing welcome/sign-in
experience; invitation deep links authenticate before reading invitation details. The existing
Customer shell continues to react to session-refetch errors while a screen is mounted.

`@umbrine/api-client` supplies native openapi-fetch middleware for CSRF headers. Each portal
binds its own session token source once during startup; feature APIs no longer take token
arguments. Safe methods and foreign origins do not request or attach a token. Missing/failed
proof prevents dispatch. Existing same-origin canonical-address redirects remain supported.
Backend OIDC and logout use normal document/form navigation. There is no
automatic mutation replay on authentication/CSRF failure. Logout retains its hidden antiforgery
form token, and the existing backend filters validate request proof in both APIs.

`pnpm test:web:unit` type-checks and runs focused transport tests with Node's native TypeScript
test runner, without process isolation. The isolated browser suite exercises real OIDC, protected
links, permission/error recovery and actual mutations with backend CSRF validation. This is
frontend test coverage in addition to the existing .NET integration checks.

Sources checked 30 October 2026: [TanStack authenticated routes](https://tanstack.com/router/latest/docs/guide/authenticated-routes),
[router context](https://tanstack.com/router/latest/docs/guide/router-context),
[openapi-fetch middleware](https://openapi-ts.dev/openapi-fetch/middleware-auth) and
[ASP.NET antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).
These native facilities supply navigation and request plumbing; they do not move authorization
or CSRF validation into the browser.

## Markdown workflow help

The [product-help specification](../platform/02-product-help.md) owns the immediate user-facing
scope: one global reader/catalogue and a common destination from every portal, independent of
organization selection. The public `apps/help` frontend uses the `react-markdown`/`remark-gfm` renderer
plus a small article catalogue, shared reader and feature-owned contextual-link adapter.
Its articles live in `apps/help/src/features/help/content/en/**/*.md`; Vite discovers them without
an article enumeration in React code. The shared reader and question-mark link live in the UI package.
Public routes use `/{module}/{article}` and a shared index; the first path segment supplies topic filtering.
The frontend has no session setup or API proxy. Its shell composes shared presentation with the
activity indicator disabled, so no QueryClient/session provider is required for reading guides.

`react-markdown` already maps parsed elements to shared React components. Vite imports `.md`
content as strings through `?raw`, and literal `import.meta.glob` patterns can load a collection
of articles. These facilities supply content loading and rendering without another site runtime.
See [react-markdown](https://github.com/remarkjs/react-markdown),
[Vite raw imports](https://vite.dev/guide/assets#importing-asset-as-string) and
[glob imports](https://vite.dev/guide/features#glob-import).

The reader reuses Umbrine's shell, router, Markdown rendering and semantic theme instead of adding
a separate documentation-site runtime. Workflow articles need ordinary Markdown, not executable
JSX, expressions or imports. A larger documentation engine requires a concrete need beyond the
current catalogue, search and contextual links.

The shared shell owns discovery of the common Help destination. Business features supply explicit
contextual article/section targets; they do not maintain isolated reader/catalogue copies. Keep
article identity independent of portal origin and organization slug. The shared `HelpProvider` supplies the configured `VITE_HELP_ORIGIN`; header and feature controls
construct the same destination with the shared `helpDestination` function and open a new tab.
Features supply a translated subject label and article/section identity, retaining business ownership
of guide accuracy. Help does not carry organization slugs, account data or a return URL in its links.
If the Help origin is absent, controls remain unavailable rather than guessing an application-local route.

The current `Markdown` component skips raw HTML and uses an element allowlist and safe URL
transformation. Its `links` option chooses link behavior: `navigable` (default) renders ordinary
anchors; `destination-text` renders each link as its text followed by its destination in
parentheses, with no anchor. Use `destination-text` when the reader sits outside the author's
trust boundary, as Workforce does for tenant-authored Handbook pages in support reads. Help adds
an opt-in remark transform with IDs prefixed `help-`; ordinary business
Markdown is unaffected. Authors use headings such as `## Agree planned work {#agreement}` for stable
targets. Headings without an explicit ID get a text-derived ID with suffixes for duplicates; renaming
those headings can change their targets. The same parsed-heading logic supplies rendering IDs and
the contents list. The first H1 supplies the article title and the first paragraph supplies the index
description. The reader renders that title once. Article IDs come from the `.md` filenames.
Frontend checks validate internal article/section links and page-owned contextual destinations.
See [heading-ID behavior](https://docusaurus.io/docs/markdown-features/toc#heading-ids)
and [rehype-slug's security considerations](https://github.com/rehypejs/rehype-slug#security).

TanStack Router already supports `Link.hash` and `hashScrollIntoView`. Load the article before
trying to navigate to its heading. The reader scrolls only to a known rendered heading after mounting,
including cold/hash navigation, and recovers to the index/contents for unknown destinations.
See [hash links](https://tanstack.com/router/latest/docs/guide/navigation#hash-links).
Articles use canonical links such as `/growth/planning#help-baseline`. Contextual controls use
ordinary cross-origin links with `target="_blank"` and `rel="noopener noreferrer"`, leaving the source
form and its unsaved-change guard in place. Define asset/business-link
conventions when those article capabilities are needed;
Vite's raw string import does not rewrite Markdown image/link destinations by itself. The present
renderer does not admit images or every GFM-generated element; supporting those requires an
intentional shared rendering change.

## Language contracts

English is the initial UI language, with frontend text structured for later localization. Backend business contracts should carry stable error/message codes, structured parameters and status/enum values rather than user-facing English wording. Frontend code owns localized presentation. Email templates are an explicit exception; do not introduce a general backend translation engine. This does not require translating user-authored business content.

### Current implementation

`@umbrine/i18n` owns the frontend runtime (i18next 26.5.11 and react-i18next 17.1.9)
and typed English catalogs for shared controls, Organization, Personnel and API errors.
React views/hooks subscribe through `useTranslation`; dynamic messages use complete catalog
entries with named interpolation and plural forms. Machine status/permission/event identifiers,
routes, filter values and stored preference IDs remain stable across languages. UI labels are
resolved during render, including audit event titles and unknown-event fallbacks.

English is the only shipped language. Missing translations fall back to English. There is no
language picker or persisted locale preference until another reviewed catalog is added.
The runtime exposes language changes without remounting routes or draft editors, and updates
`html.lang`/direction. Shared number/date-time helpers use the runtime locale; timestamp display
retains the browser time zone unless an explicit zone is supplied. Date-only business values
retain their separate contract below. Additional languages still need translation and layout
review; runtime direction support alone does not establish a tested RTL product.

Customer API errors use native Problem Details with stable `urn:umbrine:problem:{code}` types.
The title carries that code, not a translated business explanation. The browser transport and
React error presenter resolve the same frontend error catalog; mounted errors can update after
a locale change and unknown codes receive a safe generic message. Validation exceptions expose
their code explicitly. Current rules have fixed messages; add structured parameters when needed.
Business permission definitions contain keys only, with labels in the shared frontend catalog.
Backend diagnostics and email templates retain their separate operational purposes. User-authored
names, organization content and record data are never passed through message translation.
See the [i18n package guide](../../packages/i18n/README.md) for adding text and languages.

## Shared record UI

Organization uses General, Membership, Permissions and History tabs, showing restricted
sections only to the relevant administrators. Person profiles use Profile, Account link,
Responsible HR and History tabs.
`@umbrine/ui` owns shadcn Base UI Tabs, Cards, Dropdown Menu and Alert Dialog source, the horizontally
scrollable `RecordTabs`, `SaveStatus` and generic `AuditHistory` timeline. Aggregate-specific
adapters interpret versioned event payloads and own event labels/details. Unknown events retain
their action/version identity with an unavailable-details state; the UI does not dump arbitrary
payload JSON. Loading/error/empty states, actor identity and local timestamp display are shared.
Current history endpoints remain limited to their latest 100 entries.

Draft state and autosave stay above tab panels, so changing panels does not discard work.
Accepted record replacements reset the form before browser input resumes; action/reload
acknowledgements must not overwrite edits delivered after the transition.
Tabs support native keyboard navigation and horizontal touch scrolling of the tab strip.
Panel swipe gestures are not implemented; record forms retain native scrolling/selection.

### Contextual record editing

Record routes validate their section search parameters and pass controlled state to `RecordTabs`.
Growth framework/roadmap/source records, Hiring records, Personnel profiles and Operator policies
retain their selected section in the URL. Record keys contain identity, never the selected tab.
Applications may bypass a navigation blocker for an explicit section change only when the
same mounted editor or owning aggregate retains that work. Record/organization changes and
browser navigation continue to use the shared guard. Short local tabs inside a panel remain
presentation state rather than acquiring artificial routes.

`RecordWorkspace` keeps the collection in place and opens its selected child in the shared
modal overlay Sheet at every viewport width. Editors never resize or push the main collection.
Business values and persistence remain above that surface. Selecting a row changes the child
context without creating another aggregate, revision, save lifecycle or approval. Selected rows
have a visible/current indication. Opening focuses the overlay heading without scrolling the
underlying page; closing restores focus to the invoker or a visible selected collection control.
Hidden retained tabs must not leave a modal focus trap active. Closing a child pane retains the
owning aggregate's edits and autosave; independent scratch forms still guard dismissal.

`RecordPanel` remains the shared modal Sheet for bounded forms. It supports persistent footer
actions, guarded dismissal, busy commands and focus return. Its retained content is hidden when
its owning tab is hidden. Pending child commands keep their own unsaved registration; applying
one updates the owning form or executes the existing explicit business operation. A contextual
form panel is distinct from application navigation; shadcn Sidebar is not its implementation.

Historical skills, Growth rubric levels, Hiring requirements/scope, blueprint sections and
findings use the collection/detail pattern. Target-profile requirement changes, responsible-HR
assignment and allowance editing use bounded panels. Substantial record authoring and assistant
workspaces retain full pages. Save/conflict recovery belongs above section tabs when it governs
the complete record. Historical source readiness links reveal the relevant section and field.

Business commands use a familiar decorative icon and a short verb label. Keep the principal
Create, Save/Apply, Publish or next-step action visible; place secondary lifecycle commands in
an end-aligned `ActionsMenu` using the existing Dropdown Menu. Row menus name their record.
Menu triggers match the height of adjacent actions: compact in collection rows, regular in
record headers. Action rows align their controls on the vertical center.
Keep error recovery and blocking source repair visible beside the problem. Overflow does not
remove reasons, confirmation, permissions or pending guards. Record-name links, tabs and choice
values are navigation/inputs rather than commands requiring decorative action icons.

Record tabs use a consistent height and horizontal padding, with their active underline touching
the strip's bottom border. The objective editor uses the same line-tab presentation in its Sheet.
The shared semantic color tokens use a blue palette in light and dark modes; Umbrine's
existing system/light/dark preference and cross-portal synchronization remain authoritative.

The shared Base UI compositions include grouped view modes, tooltips for titled action buttons,
disclosure groups, persistent alerts, loading skeletons/spinners, empty states and semantic
breadcrumbs. Markdown code fences use a shared readable/copyable code block without rendering
raw HTML or requiring syntax highlighting. Essential errors and action explanations remain
visible; hover help and transient notifications are supplementary.

Resizable workspaces use `react-resizable-panels` 4.21.0 through the shared shadcn composition,
including native separator keyboard interaction. Assistant editor/review widths and the wide
interview agenda/question/reference allocation can be adjusted without moving persistence into
presentation. These widths are local to the mounted workspace, not a new preference service.
Narrow interview layouts retain their existing sheets. Inference percentages and skill attainment
are not inferred from panel activity; Operator usage bars use actual bounded allowance counters.

Portal development builds include route source in [Vite's dependency scan](https://vite.dev/config/dep-optimization-options.html#optimizedeps-entries).
Lazy record routes must not discover UI dependencies only after a user starts editing: dependency
reoptimization can otherwise reload the page and interrupt local input.

The customer shell supplies compact account and Apps menus plus an organization switcher in
both portals. Applications own membership-list queries and route changes; the shell owns selector
presentation. Switching organization opens its collection/settings landing page rather than
carrying an individual record into a different organization. A default portal entry opens a sole
organization automatically; explicit Manage organizations remains available for selection and
creation, and invitation/deep links keep their own context. Only organizations returned by the
authorized active-membership query are listed. Applications provide their own cross-portal links,
preserving selected organization context. These menus replace page-level
cross-portal links; the full organization-scoped [application catalogue](../employee/02-behavior.md#navigation-and-personal-context)
remains an Employee Portal feature. Navigation visibility never substitutes for endpoint permissions.
The simple square monogram is a provisional shell mark, not a finalized brand/logo asset.

Generated shadcn source must follow the installed Base UI contract. Tabs use native
`data-orientation` attributes and forward orientation to the primitive root; avoid registry CSS
that assumes unsupported `data-horizontal`/`data-vertical` flags.

When adopting a control from the [shadcn catalogue](https://ui.shadcn.com/docs/components), inspect
its Base variant, dependencies and locked-version compatibility rather than relying on its name.
Some entries compose native HTML or other libraries. Availability is not a product requirement;
reuse an existing local composition when it already supplies the behavior. AI Elements may inform
assistant presentation, but do not replace the native MAF workflow, private history, checkpoint
or explicit business-adoption contracts with an example chat transport or client-side rollback.

### Collection workspaces

Operations tables are the shared interactive collection pattern, with server-owned queries,
mobile cards and responsive column/filter settings. The [People collection](../personnel/03-people-implementation.md#people-collection)
uses the production summary contracts. Reuse shared controls, not throwaway fixtures or simulated
actions; alternative explorer/review-desk layouts are not production modes.

Shared production controls use owned shadcn Base UI source and TanStack Table 9.3.1.
Place collection search and adjacent commands in the shared `CollectionToolbar`.
Desktop
headers sort; phones use labeled cards and a Sort control. Every row/card offers a named profile
link and a separate right-edge Open link for discoverability. Columns and Filters use a right
sheet on desktop and bottom sheet on phones. Applications own validated preference schemas and
account/organization scope. The shared storage hook reloads preferences when the key changes before
persisting under that key, and ignores setters retained by a different scope. Pass `null` while
the scope is unresolved to keep state in memory without reading or writing storage. Callers need
not remount solely to protect preference storage; other workspace state can still require a keyed
boundary. Invalid or unavailable storage falls back to usable defaults and visit-only edits. People saves
columns/order, filter layout/values, sorting and page size, without name searches or record data.
A future server-backed preferences capability may synchronize devices; its module boundary is
not selected.

Production People currently filters/sorts/pages the complete authorized array in the browser.
Server-side paging and comprehensive history filtering still require module-owned queries;
filtering only the latest 100 history entries must not be presented as a complete audit search.

## Date and time contracts

Use UTC instants for audit timestamps, submissions and approvals. Keep date-only business values without converting them to UTC midnight or shifting them for a viewer. One named organization time zone controls local business rules; the user's system zone provides display defaults. A numeric offset is not the organization time-zone identity. This does not require a time-zone field on every object.

Access stores shared and location holidays in separate columns of its organization calendar and saves configuration
with the organization version and audit record in one transaction. Personnel owns dated location
affiliations and supplies the affiliation effective on each holiday date. Employee availability
and checklist date offsets compose those records with the calendar. Time Reporting uses the same
dates for capacity and full-day absence hours, and captures the applied day-by-day basis at month
closure. Organization-wide deadlines use the shared calendar.

A save counts the shared and location lists against the host's
[working calendar size budget](implementation/03-foundation-implementation.md#working-calendar-size-budget)
right after the administrator check. It does this before checking dates, observed days or location
references, and an over-budget save writes no calendar, version or audit change. The save endpoint
also limits its request body to the size a calendar at that budget can need.

Readers that evaluate several people use `WorkingCalendar.ResolveHolidays(startsOn, endsOn)`. It
indexes the shared and location holidays inside the requested period once; each person then looks
up dates with their own dated location, and shared holidays still win over a location holiday on
the same day. Lookups outside the resolved period fail rather than reporting an ordinary day.

Microsoft distinguishes instants represented by DateTimeOffset from DateOnly business dates, which remain the same date rather than shifting with a time-zone conversion. A numeric UTC offset also does not identify a named zone or capture its daylight-saving rules. These support the proposed distinction without selecting an additional date/time library. [Microsoft: choosing date/time types](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)

Microsoft Graph exposes Outlook calendar operations over cloud mailbox data in Exchange Online, including event operations and free/busy scenarios. Microsoft identity-platform permissions and consent separately authorize resource access through delegated or app-only scenarios. Umbrine inference from these contracts: signing in through customer federation does not by itself grant customer calendar access; an Outlook integration needs its own permission/admission design. This is reference context, not an integration implementation commitment. [Microsoft: Outlook calendar API](https://learn.microsoft.com/en-us/graph/outlook-calendar-concept-overview), [Microsoft: permissions and consent](https://learn.microsoft.com/en-us/entra/identity-platform/permissions-consent-overview)

## Drafts and concurrency

Use debounced autosave for draft editing, grouping nearby edits into a save attempt after a pause in editing. Autosave updates draft content; submit, approve and publish remain explicit business transitions under the [shared draft/validation rules](../platform/02-shared-conventions.md#drafts-and-validation).

An explicit Save applies a bounded change to live settings, such as the working calendar, a
business role, or a project name. Direct-grant checkboxes apply each grant or revocation as an
individual action. Handbook authoring uses an explicit draft save for its editor and a separate
publication action.

Debounce timing, pending-save handling at navigation/submission, retries and initial draft creation remain implementation details. Persistence/revision behavior should be designed per application rather than assuming every autosave publishes a definition revision. Preserve input on concurrent-edit conflicts; live collaborative editing is deferred. Shared UI should support keyboard navigation, clear labels, visible focus and understandable validation.

[Employee Handbook rendering](../employee/03-handbook-rendering.md) owns its content-specific implementation constraints.

## Shared people picker

`@umbrine/ui/components/people-picker` composes existing shadcn Base UI combobox, select,
checkbox and badge primitives. Applications supply presentation options built from their
module-authorized candidates; the UI imports no Access/Personnel contracts. Role and connection
filters, search, selected identity and empty state share one candidate set. Filter/search changes
clear the parent selection, and clear controls, keyboard selection and mobile popup bounds
retain the existing combobox behavior. Suggested candidates carry factual relationship reasons;
there is no inferred identity, automatic selection or authorization policy in this component.

Personnel maps typed relationship keys into frontend translations. Organization's role-member
picker uses its already authorized role administration response, without reading Personnel data
or claiming personal relationships it cannot establish. The backend returns stable relationship
keys and authored role names rather than translated prose.

## Shared navigation and error feedback

`UnsavedChangesProvider` owns one registration set and one translated shadcn Alert Dialog per
portal. Forms register their dirty/in-flight state through `useUnsavedChanges`; they do not
create their own route blocker or dialog. `PortalNavigationGuard` adapts that state to TanStack
Router inside the root route. Sheet close uses the same confirmation controller. Native reload,
window close, sign-out and cross-portal document navigation use the browser's before-unload
confirmation, whose wording and rendering the application cannot customize.

The registration set is read live during a decision so completed saves/removed forms do not
block an accepted canonical-address redirect. New navigation attempts cannot replace a pending
confirmation. Organization name/address editing and both existing Personnel/role editors opt
into this shared mechanism. Organization sections retain their mounted editors across tab changes;
Personnel continues to keep its draft state above tab panels. Future editors must register their
own state; the guard does not infer dirty business objects from arbitrary inputs.

Organization's `RecordTabs keepMounted` keeps inactive panels hidden but mounted. Switching
sections therefore preserves local name/address edits and their unsaved-change registrations.
The trade-off is that hidden panels also retain their query subscriptions and mounted UI.
This is local navigation state, not durable draft persistence; leaving the organization still
uses the guard. If those sections become expensive, lift editor state and guard registrations
above the panels before returning to unmount-on-switch behavior.

Both portals create query clients through one shared factory. Requests whose owning form/view
renders recovery UI declare `meta.errorDisplay: inline`; otherwise query/mutation failures use
one deduplicated Base UI toast. Validation and version conflicts remain beside their action,
without an additional toast. Permission-discovery failures receive the fallback. Stable backend
problem codes map to the shared frontend catalog; unknown failures use generic translated text
rather than exposing raw exception messages. Native framework diagnostics remain available to
developers. Root route errors show a common recovery screen with reload, instead of a stack trace.

`QueryContent` standardizes loading, failed-query retry and successful rendering. Refused reads
(4xx except timeout/rate-limit responses) hide retained snapshots. Network, server, timeout and
rate-limit failures show recovery feedback while keeping mounted editors and unsaved fields intact.
This presentation does not grant write authority; every operation remains server-authorized. Person profile fields,
role membership and picker option presentation have their own files. The people-picker hook
owns filtering and input/selection synchronization; its view composes existing Base UI controls.

People-picker field layout uses grid gap rather than sibling margins: Base UI emits an
out-of-flow hidden form input after the visible combobox, and sibling spacing otherwise adds
an unwanted bottom margin to the visible control. Assignment actions align with the input in
both Organization roles and Personnel responsibility panels.

Personnel's save indicator distinguishes **Draft saved** from **Profile applied** by comparing
the current draft with the recorded profile, so the applied state survives reloads. Editing
away from the recorded values returns to the draft-saving states. The shared `SaveStatus`
accepts an owning view's translated label while retaining shared progress/error presentation.

## Editor and Markdown checks

The applications use the native TypeScript 7 compiler. VS Code's JavaScript language-service
SDK is pinned separately at the repository root to TypeScript 5.9.3 because the installed native
package does not supply that SDK. Shared workspace settings point at the supported SDK;
`pnpm check:web` runs the portal compiler checks.
Fresh checks resolve the current HR/role translation keys; stale editor diagnostics can require
**TypeScript: Restart TS Server** after the dependency/source update.

`pnpm lint:docs` checks MD060 compact table spacing across repository Markdown, excluding
vendor/generated output. `pnpm format:docs` applies the rule's fixes without introducing padded
tables. Source formatting remains owned by Prettier/CSharpier; Markdown keeps its explicit lint
workflow. `pnpm lint` includes this documentation check.

### Record collection navigation

Shared `CollectionResults` opens a record when the user clicks a desktop row or mobile card
background. The identity column remains a real application link for keyboard access, modified
clicks and native new-tab behavior. Inline links/controls retain their own actions and text
selection does not activate the row. There is no separate trailing open-button column. People,
Hiring criteria, published revisions and workforce organizations share this behavior.

## Public rendering, updates and offline work

Protected portals remain React/Vite SPAs. Public landing-page rendering is deferred; static HTML
or SSG can be introduced independently of the customer API when public content needs it. RSC,
Nitro and SSR are not selected infrastructure.

Update notification and offline use are separate capabilities. A future update prompt should
compare frontend build/API compatibility, preserve unsaved edits and active inference, and avoid
reload loops during deployment. It does not require PWA installation. Offline work needs an
explicit supported journey and local data policy; network loss must not look like a server save.
Do not silently queue approvals/publications or treat authentication failure as connectivity loss.
No service-worker business cache or offline synchronization is implemented.
