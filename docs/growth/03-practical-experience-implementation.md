# Practical experience and XP implementation

The [experience rules](02-development.md#practical-experience) own behavior. Growth stores person-owned
experience independently of roadmaps, with one work context, inclusive dates, frequency,
responsibilities, supplied evidence and per-skill active-use estimates. The public [Help article](../../apps/help/src/features/help/content/en/growth/experience.md)
explains recording, overlap treatment and PPR confirmation.

## Authority and persistence

Own records require the existing live linked-person and own-roadmap admission. Shared experience
requires person-wide mentoring/reader assignment and readership permission. Roadmap-only assessor
assignments do not widen that admission. PPR participants receive only retained sources explicitly
included through the existing review admission; unrelated skills are stripped from each source.
Framework maintenance authorizes explicit XP-policy application. No title, coordinator role or
technical administration grant implies experience access or confirmation authority.

Growth owns experience entries, immutable policy revisions and append-only approved experience
outcomes. Editable entries use relational scalar columns and ordered skill/evidence child rows;
skill references and child ownership use tenant-scoped foreign keys. Approved outcomes and retained
review/audit snapshots keep their immutable documents. Growth's `Init` migration creates the
relational model directly under the shared [migration lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).

Entry saves/archive use optimistic versions and atomic audit; policies use observed
revision and unique tenant/revision insertion. Every accepted entry change retains a full snapshot.
Entry history pages carry only action, actor and time; the record's snapshot, including evidence,
is read one entry at a time from `.../{id}/history/{entryId}` after the same own or person-wide
read admission, and an entry of another record is not found. Runtime roles cannot delete entries or update/delete
policies and approved outcomes. Tenant ownership and finished-review guards cover the new rows.
Module migrations are generated without applying them to persistent developer data.

## Calculation and review reuse

The pure calculator measures calendar-month fractions using actual month lengths, in constant
time per date range. An entry's active-use estimate defines a uniform rate within its dates.
Same-skill overlap takes the maximum rate over intersecting intervals, computed by one sweep over
sorted period boundaries; separate skills accumulate independently. Cost is therefore
O(n log n) in a person's skill estimates, independent of how far back an entry starts; no entry
cap or start-date floor is needed for it. Repeated selected
snapshots of one entry use its highest selected record version, independently of the end date. Calculation rounds displayed totals/XP to
four decimal places only after aggregation. Invalid dates, future work and estimates outside the
period are rejected. Incomplete records do not contribute to totals or PPR source assembly.

Each save persists whether the entry is complete (title, context, frequency, responsibilities and at
least one skill estimate), so totals and source reads filter in SQL. The workspace reads only the
dates and skill estimates of complete, active entries; it never loads evidence or entry text. Its
confirmed XP comes from the latest confirmation per skill (by confirmation time, then review ID),
selected in SQL, so superseded confirmations and their source snapshots are never read.

PPR source inclusion and its new-work availability check pass the review's skill slugs into the
read. Only complete, active entries with an estimate for one of those skills are loaded, with
evidence; out-of-scope entries and their evidence are never read. A matching entry still yields one
source per in-scope skill. Retained confirmations for the review are read the same way, limited to
its skills, and the XP threshold check reads only the latest confirmations of skills being confirmed.

PPR pins the applied policy, snapshots permitted experience, and includes previous approved work
as reusable sources. Source inclusion uses existing source/version freshness rules. Consolidation
explicitly selects source IDs for XP confirmation, individually or through the [bulk preparation preview](03-assistance-implementation.md#ppr-recorded-work-preparation-and-coverage); native validation rejects foreign, unobserved
or wrong-skill references. Contributions and AI proposals cannot choose confirmation. Assistant
adoption preserves existing human XP choices while using the same consolidation save core.

Final approval atomically appends the calculated result, policy and selected experience snapshots.
Later record edits, archiving, policy changes and reviews that retain XP cannot rewrite that result.
Full-level confirmations apply the same explicit inheritance/exception rules as rubric coverage;
excluded lower-level points supply no XP gate. Applicable numeric thresholds must be met by the proposed
or retained approved experience under a comparable conversion rate. The normal human point-coverage
requirements still apply. No separate experience approval workflow or skill-level shortcut exists.

## Interface and verification boundaries

Experience uses shared collections, TanStack Form/autosave, Base UI fields, aggregate detail pages
and child skill-estimate panels. Evidence fields are shared with objective progress. Change
history rows expand to load their retained record. Own and shared experience cache keys come from
one key builder whose own and person scopes are disjoint by construction. Roadmap gap
views distinguish required, claimed and confirmed XP. PPR retains manual contribution and
consolidation alongside its existing private reviewed-draft assistants.

Unit checks cover calendar fractions against a per-month reference, overlapping rates against a
per-boundary reference, distinct skills and source revisions. Disposable integration checks
exercise ownership, policy versioning, source retention, the workspace's narrow reads, latest-only
confirmation reads, skill-scoped PPR source reads, PPR confirmation and XP-dependent level
confirmation. A targeted browser recording covers employee
entry, mentor assessment, manual consolidation, final PPR approval and the employee's confirmed XP.
Real-company acceptance and live-provider usefulness remain deferred.

Project integration, technology profiles/CVs, timesheets, automatic accrual, historical XP conversion
and independent mentor XP approval are outside this slice.
