# Interviewer registry and Opening pools

This registry supplies interviewer qualifications and selection for [Opening preparation](03-openings-implementation.md).
The [business rules](02-assessment.md#interviewer-expertise-and-coverage) own registry membership,
qualifications and coverage. [Candidate preparation](03-interview-preparation-implementation.md)
owns interview-specific selection; automatic scheduling remains future scope.

## Organization registry

Hiring navigation exposes Interviewer registry, with name sorting, search, availability filters,
server pagination and the shared TanStack Table desktop results/mobile cards. Register interviewer
uses a debounced, paged Personnel picker. Only applied Personnel profiles are eligible; a linked
application account is optional. Registration grants no permissions. An unavailable linked account
excludes the person from new Opening selection and current coverage without deleting history.

The profile sheet supports technology labels, notes, willingness to accept interviews and explicit
qualifications. Pausing retains the registration and existing selections but excludes them from
coverage and new suggestions. Qualifications are organization-wide and reused across Openings.
Personnel owns identity; Hiring owns registration and assessment qualifications. The minimal
`IPersonnelDirectory` exposes recorded names, stable person identifiers and selection eligibility
without contact details, pending profile drafts or HR information. It enforces caller admission;
Hiring enforces its own operation permissions before invoking it.

Each qualification selects a Hiring criterion revision and the highest rubric level the person
can assess. It is separate from the person's own Growth proficiency. The editor reuses the shared
criterion revision picker and Base UI fields, with TanStack Form state, explicit Save, reload,
global feedback and unsaved-change protection. History shows registration and profile snapshots.
The sheet is a side panel on desktop and a bottom panel on mobile. “Discard changes and reload”
refetches the current saved profile and resets unsaved fields after the shared confirmation; it
neither restores a historical version nor recalculates qualifications. Registry and pool tables
use bounded, wrapping expertise summaries; opening a profile exposes the complete qualifications.
Hiring navigation puts Openings and Interviewer registry before reusable definitions and settings.

Criterion and Opening type revision selectors show publication timestamps, or the latest saved
change for a draft. Draft timestamps come from the transactional subject audit; published dates
retain their publication meaning. These response fields do not change stored revision content.

## Opening selection and suggestions

An Opening's Interviewers tab selects eligible registered people rather than arbitrary application
members. Paged/debounced suggestions show total qualified coverage and how many currently uncovered
criteria the person would add. Ranking prefers additional coverage, then total coverage, with
stable name/identity tie-breakers. Suggestions are deterministic and make no provider calls.
Pagination bounds response rows. This first increment computes filtering/ranking over the
organization's current registry and minimal Personnel directory in memory; it does not yet use
a dedicated search or ranking read model. PM and technical interviewers use the same criteria model; complementary and overlapping areas
are supported without hardcoded interviewer categories.

Coverage combines selected type and additional criteria and removes explicit exclusions. The
qualification must match the exact criterion revision and content fingerprint. Its maximum level
must reach the Opening target using that rubric's ordered levels. With no target, a valid
qualification establishes declared assessment scope without inventing an Opening target.
Technology labels do not establish coverage. Missing, insufficient and review-required coverage
remains visible; complete coverage is not a save prerequisite.

A changed draft rubric invalidates its captured qualification even when the revision number is
unchanged. A different Opening rubric revision also requires review rather than assuming that
level keys are equivalent. The profile editor displays the current rubric and requires an explicit
level selection or confirmation to update the qualification fingerprint. Unchanged historical
qualifications can remain when editing notes or willingness; those edits do not reconfirm them.
Coverage warnings identify the reviewer and the exact revision mismatch. For example, a
qualification on revision 2 does not automatically cover an Opening pinned to revision 1, even
when the criterion name is unchanged. Same-revision content changes instead ask for explicit
rubric review in the profile.
To qualify for another revision, use the revision selector on the existing qualification. Newer
published/draft notices make available updates visible. Switching clears the asserted level and
fingerprint; review the new rubric and explicitly select the maximum level before saving. No
remove/re-add operation is needed. Profile and Opening pool changes retain separate
optimistic versions from Opening authoring.

## Authority and persistence

`hiring.interviewers.view` and `hiring.interviewers.maintain` govern registry reads and maintenance;
maintenance includes viewing. They are independent of Opening permissions. Criterion viewing is
required for profile/rubric reads and changes. Pool reads require Opening and registry viewing;
selection additionally requires Opening maintenance, but not registry maintenance. Resolving a
selected Opening type preserves its source-view checks. Organization roles bundle these grants
through the existing administration UI. Technical administration and registry membership grant none.

**Register people and add them to this Opening** is one server command, not a registration
sequence followed by a pool save. It requires both registry and Opening maintenance and the pool
version the selection was made against. The registrations, the pool change and their
`interviewer.registered` and `opening.interviewer-pool-saved` audit entries commit in one
transaction or not at all. A stale version or an ineligible person therefore leaves no partial
registration, and the portal keeps the selection, shows the refusal and refreshes the pool for a
retry. Someone registered in the meantime is reused without another registration entry.

`IInterviewersService` separates registry, pool and history operations into corresponding service
files. The aggregate mutates through `UpdateExpertise` and the pool through `ReplaceMembers`;
application services own persistence. The owning Hiring context maps `interviewers` and
`opening_interviewer_pools` with organization keys, tenant save guards and version checks.
Qualifications now use [relational child rows](03-relational-business-state.md); technology and person-ID
arrays have read-only public views. Opaque agent history/checkpoints are unaffected.

Writes commit business state and typed audit snapshots in the same transaction. Duplicate
registrations, foreign/unavailable identities, invalid levels, stale versions and competing
registrations are refused. New qualification assertions must match the current rubric fingerprint.
Opening history retains its pool snapshots: each member's identity, display name and active state,
plus the resulting criterion coverage. Registry profile content (notes, technology labels and
qualification context) stays in the separately paged, attributed profile history, which requires
registry viewing. A pool snapshot follows the live pool read's audience: Opening history readers
who cannot currently view the registry keep the `opening.interviewer-pool-saved` event, actor and
time, but receive no details, so neither membership nor qualification-derived coverage reaches
them. Revoking registry viewing also withholds earlier snapshots; stored audit is unchanged.

Registry identities refer to Personnel records, independently of application-account linking.
The current Hiring model is created directly by the module's initial migration, under the
[pre-v1 database lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).
