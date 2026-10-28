# UI contracts, localization and dates

[Shared product conventions](../platform/02-shared-conventions.md) own user-visible behavior. This document owns technical representations and pending validation.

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
sections only to the relevant administrators. Person profiles use Profile and History tabs.
`@umbrine/ui` owns shadcn Base UI Tabs, Cards, Dropdown Menu and Alert Dialog source, the horizontally
scrollable `RecordTabs`, `SaveStatus` and generic `AuditHistory` timeline. Aggregate-specific
adapters interpret versioned event payloads and own event labels/details. Unknown events retain
their action/version identity with an unavailable-details state; the UI does not dump arbitrary
payload JSON. Loading/error/empty states, actor identity and local timestamp display are shared.
Current history endpoints remain limited to their latest 100 entries.

Draft state and autosave stay above tab panels, so changing panels does not discard work.
Tabs support native keyboard navigation and horizontal touch scrolling of the tab strip.
Panel swipe gestures are not implemented; record forms retain native scrolling/selection.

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

Generated shadcn source must be checked against the installed Base UI contract. The current
registry's tab CSS used `data-horizontal`/`data-vertical` flags; Base UI 1.9.0 emits
`data-orientation`. Our source uses the installed attributes, passes orientation to the native
root, and browser checks verify the tab strip stays above its panel on desktop and phones.

### Collection workspaces

[Record-list research](03-list-workspaces-research.md) compared operations tables, filter-led
explorers and a review desk. The operations-table layout was selected for the first
[production People collection](../personnel/03-people-implementation.md#people-collection).
The synthetic comparison, fixtures, query switches, entry links and launcher have been removed
from application source; the research note retains the design verdict. Explorer/review layouts
remain possible future designs, not hidden product modes.

Shared production controls use owned shadcn Base UI source and TanStack Table 9.3.1. Desktop
headers sort; phones use labeled cards and a Sort control. Every row/card offers a named profile
link and a separate right-edge Open link for discoverability. Columns and Filters use a right
sheet on desktop and bottom sheet on phones. Applications own validated preference schemas and
account/organization scope; the shared storage hook tolerates unavailable storage. People saves
columns/order, filter layout/values, sorting and page size, without name searches or record data.
A future server-backed preferences capability may synchronize devices; its module boundary is
not selected.

Production People currently filters/sorts/pages the complete authorized array in the browser.
Server-side paging and comprehensive history filtering still require module-owned queries;
filtering only the latest 100 history entries must not be presented as a complete audit search.

## Date and time contracts

Use UTC instants for audit timestamps, submissions and approvals. Keep date-only business values without converting them to UTC midnight or shifting them for a viewer. One named organization time zone controls local business rules; the user's system zone provides display defaults. A numeric offset is not the organization time-zone identity. This does not require a time-zone field on every object.

The organization working calendar defines working week and manually maintained holidays. Personal availability derives from that calendar and module-owned absence data. Exact types/library choice, scheduling, zone changes and daylight-saving edge cases await focused design; narrower regional/personal/process/project overrides are deferred.

**Web findings, reviewed 15 October 2026:** Microsoft distinguishes instants represented by DateTimeOffset from DateOnly business dates, which remain the same date rather than shifting with a time-zone conversion. A numeric UTC offset also does not identify a named zone or capture its daylight-saving rules. These support the proposed distinction without selecting an additional date/time library. [Microsoft: choosing date/time types](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)

**Web findings on calendar integration, reviewed 15 October 2026:** Microsoft Graph exposes Outlook calendar operations over cloud mailbox data in Exchange Online, including event operations and free/busy scenarios. Microsoft identity-platform permissions and consent separately authorize resource access through delegated or app-only scenarios. Umbrine inference from these contracts: signing in through customer federation does not by itself grant customer calendar access; an Outlook integration needs its own permission/admission design. This is reference context, not an integration implementation commitment. [Microsoft: Outlook calendar API](https://learn.microsoft.com/en-us/graph/outlook-calendar-concept-overview), [Microsoft: permissions and consent](https://learn.microsoft.com/en-us/entra/identity-platform/permissions-consent-overview)

## Drafts and concurrency

Use debounced autosave for draft editing, grouping nearby edits into a save attempt after a pause in editing. Autosave updates draft content; submit, approve and publish remain explicit business transitions under the [shared draft/validation rules](../platform/02-shared-conventions.md#drafts-and-validation).

Debounce timing, pending-save handling at navigation/submission, retries and initial draft creation remain implementation details. Persistence/revision behavior should be designed per application rather than assuming every autosave publishes a definition revision. Preserve input on concurrent-edit conflicts; live collaborative editing is deferred. Shared UI should support keyboard navigation, clear labels, visible focus and understandable validation.

The external findings above were recorded on 15 October 2026 and were not freshly verified during cleanup. [Employee Handbook rendering](../employee/03-handbook-rendering.md) owns its content-specific implementation constraints.
