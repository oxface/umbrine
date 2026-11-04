# Interviewer registry and Opening pools

Implemented 1 November 2026 after [Opening preparation](03-openings-implementation.md).
The [business rules](02-assessment.md#interviewer-expertise-and-coverage) own registry membership,
qualifications and coverage. Individual candidate interviews and scheduling remain later slices.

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

`IInterviewersService` separates registry, pool and history operations into corresponding service
files. The aggregate mutates through `UpdateExpertise` and the pool through `ReplaceMembers`;
application services own persistence. The owning Hiring context maps `interviewers` and
`opening_interviewer_pools` with organization keys, tenant save guards and version checks.
Qualifications now use [relational child rows](03-relational-business-state.md); technology and person-ID
arrays have read-only public views. Opaque agent history/checkpoints are unaffected.

Writes commit business state and typed audit snapshots in the same transaction. Duplicate
registrations, foreign/unavailable identities, invalid levels, stale versions and competing
registrations are refused. New qualification assertions must match the current rubric fingerprint.
Opening history retains its pool snapshots; profile history is separately paged and attributed.

The `PersonnelInterviewerRegistry` migration replaces the initial membership-based prototype.
It refuses to reinterpret existing application-account IDs as Personnel IDs. A guard stops the
migration if the prototype tables contain records; there is no backfill or legacy-state bridge.
Read-only inspection confirmed both existing local prototype tables were empty before adoption.
No organization, Personnel, criterion or Opening data is reset.

## Verification and manual review

Verification passed the ordinary backend suites, ten final registry integration cases, portal
and shared-package type checks, API drift and model/migration comparison. The existing Opening
preparation browser regression and the final registry journey passed; desktop/mobile screenshots
were inspected. The final journey includes changed-rubric display and explicit reconfirmation.
The local migration was applied and both table access checks passed under `umbrine_customer`.

The backend checks and isolated registry-to-Opening browser journey cover registration
without a login, independent permissions, draft/foreign Personnel refusal, concurrent registration,
qualifications below target, changed rubrics, explicit reconfirmation, willingness, complementary
suggestions, exclusions, separate versions, audit and both tenant-save paths. Browser verification
uses deterministic inference for the existing Opening regression; this registry makes no model calls.

```bash
pnpm test:local
pnpm test:e2e --environment 'Playwright__Grep=Opening interviewer pool|Opening preparation'
```

For manual review, grant Manage Hiring interviewer registry and Maintain Hiring openings, plus
criterion/type viewing, through an organization role. Personnel creation still needs its ordinary
manage permission. Apply the intended Personnel profile first, then open Hiring → Interviewer
registry, register the person and select criterion revisions with maximum assessment levels.

Open an Opening → Interviewers. Compare suggested coverage, select complementary people and inspect
the combined gaps. Pause someone in their profile and verify coverage updates; resume them without
re-registering. Check History and the mobile bottom sheet. After a rubric edit, review and explicitly
confirm its qualification. No AI allowance is needed for these operations.
