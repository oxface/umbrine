# Opening responsibilities and preparation review

Opening responsibilities complement the [interviewer registry/pool](03-interviewer-pools-implementation.md).
The [business rules](02-assessment.md#opening-preparation-review) own the advisory lifecycle and
responsibility boundaries. [Coverage](../coverage.md) owns acceptance status.

## Authoring and authority

The Opening header shows preparation status. Its Team and review tab assigns one optional Hiring
coordinator and one optional preparation reviewer through the shared debounced, paged Personnel
picker. Both can reference the same person. Only applied, currently available Personnel identities
are offered for new selection. Unlinked people can be assigned in advance; assignment grants no
access. Existing unavailable assignments remain visible rather than silently disappearing.

`hiring.openings.maintain` controls team assignment. The distinct `hiring.openings.review` permission
allows Opening viewing and preparation review, but recording requires the assigned reviewer's active
linked Umbrine account. Source Criterion/Opening type viewing remains separately authorized.
Technical administrators and coordinators do not implicitly receive review authority. Review does
not change an Opening's authoring version, grant maintenance or publish reusable definitions.

Preparation reads, team assignment and review resolve only the assigned coordinator and reviewer
through `IPersonnelDirectory`, including their linked accounts' current membership. The team picker
searches, filters available people and pages in Personnel persistence, so neither path loads the
organization's whole directory.

TanStack Form owns the assignment/comment state; shared Base UI controls, query feedback and the
unsaved-change guard provide interaction. Preparation refreshes every ten seconds. A review form
pins the observed setup rather than silently accepting background changes. Review current setup
acknowledges a refreshed basis and retains the unsent comment. Pending local Opening edits disable
review until saved. Concurrent changes are refused by the API even before a periodic refresh.

## Persistence and consistency

Hiring owns `hiring.opening_preparations`, keyed by organization and Opening, with an independent
optimistic version. The module migration and runtime grants provision the table; Gloaming's tenant
save guards apply to synchronous and asynchronous writes. No legacy state, backfill or developer
data reset is required.

The current status compares a canonical hash with the latest reviewed hash. The basis includes the
assigned reviewer, description/background notes, selected Opening type revision, resolved Criterion
revision content and effective requirement selections. Criterion order is normalized; an absent
requirement and its explicit empty default have the same meaning. Publication flags, cosmetic
Opening names, coordinator changes and interviewer pool/qualification state are outside this hash.
Draft rubric edits invalidate review even when their revision number has not changed.

Recording review checks the preparation version, Opening version, source version and fingerprint.
A transaction holds a read lock on the Opening and selected definitions until the review snapshot,
latest review attribution and audit entry commit together. Contention and optimistic conflicts return
409. Team writes also check their independent version; concurrent first creation conflicts instead
of replacing an assignment. Rollback leaves no accepted review audit event.

Audit events `opening.team-assigned` and `opening.preparation-reviewed` use versioned typed JSON
payloads in Opening history. Every review event retains its exact resolved Opening/source snapshot,
reviewer identity, name, timestamp and comment. Later edits preserve those events. The aggregate
stores only the latest review metadata and hash; UI history renders the matching payload version.
Interviewer coverage continues to report live eligibility separately.
