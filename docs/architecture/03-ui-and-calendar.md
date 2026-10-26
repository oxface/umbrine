# UI contracts, localization and dates

[Shared product conventions](../platform/02-shared-conventions.md) own user-visible behavior. This document owns technical representations and pending validation.

## Language contracts

English is the initial UI language, with frontend text structured for later localization. Backend business contracts should carry stable error/message codes, structured parameters and status/enum values rather than user-facing English wording. Frontend code owns localized presentation. Email templates are an explicit exception; do not introduce a general backend translation engine. This does not require translating user-authored business content.

## Date and time contracts

Use UTC instants for audit timestamps, submissions and approvals. Keep date-only business values without converting them to UTC midnight or shifting them for a viewer. One named organization time zone controls local business rules; the user's system zone provides display defaults. A numeric offset is not the organization time-zone identity. This does not require a time-zone field on every object.

The organization working calendar defines working week and manually maintained holidays. Personal availability derives from that calendar and module-owned absence data. Exact types/library choice, scheduling, zone changes and daylight-saving edge cases await focused design; narrower regional/personal/process/project overrides are deferred.

**Web findings, reviewed 15 October 2026:** Microsoft distinguishes instants represented by DateTimeOffset from DateOnly business dates, which remain the same date rather than shifting with a time-zone conversion. A numeric UTC offset also does not identify a named zone or capture its daylight-saving rules. These support the proposed distinction without selecting an additional date/time library. [Microsoft: choosing date/time types](https://learn.microsoft.com/en-us/dotnet/standard/datetime/choosing-between-datetime)

**Web findings on calendar integration, reviewed 15 October 2026:** Microsoft Graph exposes Outlook calendar operations over cloud mailbox data in Exchange Online, including event operations and free/busy scenarios. Microsoft identity-platform permissions and consent separately authorize resource access through delegated or app-only scenarios. Umbrine inference from these contracts: signing in through customer federation does not by itself grant customer calendar access; an Outlook integration needs its own permission/admission design. This is reference context, not an integration implementation commitment. [Microsoft: Outlook calendar API](https://learn.microsoft.com/en-us/graph/outlook-calendar-concept-overview), [Microsoft: permissions and consent](https://learn.microsoft.com/en-us/entra/identity-platform/permissions-consent-overview)

## Drafts and concurrency

Use debounced autosave for draft editing, grouping nearby edits into a save attempt after a pause in editing. Autosave updates draft content; submit, approve and publish remain explicit business transitions under the [shared draft/validation rules](../platform/02-shared-conventions.md#drafts-and-validation).

Debounce timing, pending-save handling at navigation/submission, retries and initial draft creation remain implementation details. Persistence/revision behavior should be designed per application rather than assuming every autosave publishes a definition revision. Preserve input on concurrent-edit conflicts; live collaborative editing is deferred. Shared UI should support keyboard navigation, clear labels, visible focus and understandable validation.

The external findings above were recorded on 15 October 2026 and were not freshly verified during cleanup. [Employee Handbook rendering](../employee/03-handbook-rendering.md) owns its content-specific implementation constraints.
