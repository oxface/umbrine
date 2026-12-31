# Growth framework implementation

Growth owns manual and assisted framework authoring and immutable publication.
[Roadmaps](03-roadmaps-implementation.md) consume pinned definitions; [assistance](03-assistance-implementation.md#planning-and-skill-drafts)
saves unpublished skill drafts. Publication does not assess a person or confirm proficiency.

## Ownership and composition

| Owner | Responsibility |
| --- | --- |
| `Umbrine.Growth.Contracts` | Permission vocabulary and DTO operations for skills, tags and target profiles |
| `Umbrine.Growth` | Aggregates, validation, organization-scoped authorization, EF persistence, migrations and transactional audit |
| Customer Server | Thin `/api/organizations/{organizationSlug}/growth` read/write endpoint groups and CSRF enforcement |
| Finite Migrator | Explicit composition of Growth-owned migration and runtime-grant setup |
| `apps/growth` | Dedicated Growth portal, framework collections, rubric/profile editors and vocabulary management |
| Shared UI | Existing collection controls and extracted record/revision-editor mechanics, also consumed by Hiring |

Growth does not reference Hiring implementation or persistence. It follows the delivered revision,
authorization and authoring patterns without introducing a shared assessment aggregate or review
engine. Manual framework operations require no inference.

## Definitions and publication

Skills have stable identities and public slugs, optimistic versions, an editable draft and
immutable numbered publications. Initial proficiency labels are Basic, Intermediate, Advanced
and Expert; maintainers can change the labels, descriptions and number of levels. Levels and
assessable points retain explicit keys and order. Point keys are unique across all levels in a
skill revision, so review coverage cannot conflate distinct expectations. A level includes lower-level expectations by
default; opting out requires an explanation before publication. Optional point-level XP thresholds
are numeric requirements, not experience calculations or confirmations.

Draft saving permits incomplete content. Publication validates the full definition. Starting a
revision copies the last publication without changing it. Authors enter or paste wording directly
into definition fields. Raw import/source text is persisted provenance only: it is not part of the
authoring, published-definition, review-snapshot, assistant-input or history API shapes. Draft
edits never write it and a new revision copies it from the previous row on the server, so it is
preserved across draft edits and revisions. A future raw-source read needs its own explicit
permission rather than reusing definition reads.
File/spreadsheet import UI is not implemented. [Skill drafting assistance](03-assistance-implementation.md#planning-and-skill-drafts)
uses editable rubrics. [Job profile assistance](03-assistance-implementation.md#job-profile-drafts)
proposes wording and published skill requirements. The
[classification assistant](03-assistance-implementation.md#skill-tag-suggestions) suggests existing tags.

Target profiles have their own drafts, publications and optimistic versions. Each requirement
selects one published skill revision and an existing level. Unpublished, foreign-organization,
missing and duplicate skill requirements are refused. Starting a profile revision preserves its
existing references; publishing another skill revision does not refresh them automatically.
Profile reads (authoring detail, published revisions, roadmap, shared-roadmap and job-profile
reads) return each pinned requirement with the exact skill name and level label of its pinned
revision, resolved from the persisted requirement rows in one bounded, tenant-scoped query that
loads no rubric points or source provenance. An unresolvable requirement fails the read rather than
returning a partial list. Write shapes stay label-free; the server never accepts client labels.

The portal provides autosave, save-failure recovery, publication, revision creation and read-only
historical publication views. Save acknowledgement preserves edits made while an earlier save was
in flight. Explicit reload replaces local edits. History loads on request as a page of change
summaries (action, actor and time); expanding an entry reads that one retained snapshot, with its
adopted source wording and requirement context, behind the same framework-view admission. Profile
snapshots carry the skill names and level labels resolved when the change was accepted; published
skill revisions are immutable, so they stay exact without a per-requirement read.

## Lists, forms and skill lifecycle

Growth and Hiring consume the shared `LibraryCollection`/`useLibraryTable` composition in the UI
package: server paging/sorting, state badges, column visibility/order preferences, search, and
responsive record links. Feature hooks own transport, permissions and row actions. Growth skill
rows expose edit and delete/archive/restore actions with shared confirmation dialogs. Sorting and
state filtering execute before database paging; a returned page is never sorted in the browser.

Skill/profile records use the shared QueryContent, RecordTabs, Card, labelled form controls and
save/error recovery patterns. Editor, change history and published revisions have distinct tabs.
Definition components remain separate from lifecycle/query composition. Skill assistance uses the
shared assistant workspace and explicit proposal application boundaries.

Rubric levels use a summary table with contextual editing, explicit move controls and a visible
comparison of level wording, cumulative rules and experience thresholds. Target-profile
requirements have a table and bounded Add/Edit panels; changing a requirement no longer requires
removing it first. Existing revision/level references remain pinned. Requirement rows, the
published-revisions tab and history render the resolved names and labels from the profile read or
snapshot; a newly picked row shows the revision the picker already loaded until the save response
replaces it. Full rubrics load only in the picker and explicit skill views, never once per
requirement. Published-skill search pages
through eligible results and skips pages containing only already included skills. Query failures
have retry feedback rather than appearing as empty results. Record tabs are addressable, while
draft save/conflict recovery remains above them.

Deleting a never-published skill removes its draft children and classifications in one audited
transaction. Published skills require archive/restore instead; stale writes conflict. Archive hides
skills from active discovery and new-selection pickers and blocks authoring until restoration.
Exact published revision reads and existing pinned profile/roadmap context remain available.
The module owns the forward `SkillAvailability` migration and runtime draft-deletion grants.

## Classification

Tags have names, optional dimension groups and optimistic versions. Vocabulary names are unique
within a group irrespective of case. Classification uses tenant-scoped skill/tag associations;
renaming or regrouping tags does not change skill rubrics or profile requirements.

The tag catalogue uses the shared collection table with search, sorting and paging; creation and
editing open one form at a time. Group is an optional label on each tag, not a separate entity.
Deleting a tag requires maintenance authority, CSRF and its observed version. In one transaction,
the operation removes current assignments, advances affected skill versions and retains the
removed vocabulary and per-skill classification snapshots. A stale editor or concurrent assignment
cannot silently restore the deleted tag. Runtime grants permit tag deletion while history stays
append-only; published definitions and target requirements remain unchanged.

Skill filtering matches any selected tag within a group and every selected group. Filtering,
counting, ordering and paging run in the database before response projection. Detail reads load
the active draft/publication and publication numbers without materializing every historical
rubric. Split queries avoid multiplying source text across nested level/point rows.

## Security and retained meaning

`growth.framework.view` permits framework reads; `growth.framework.maintain` permits reads and
writes. Technical administration grants neither. These are organization-wide framework permissions;
they establish neither roadmap readership nor assessment authority. Existing
Access roles/direct grants and live membership checks supply admission and revocation behavior.

The `growth` schema uses native tenant ownership filters, save guards and composite relationships.
Published revision and child mutations are rejected by synchronous and asynchronous save paths.
Runtime credentials cannot rewrite audit history, alter the schema or read migration bookkeeping.
Arbitrary raw SQL remains a privileged boundary. PostgreSQL RLS is accepted for Growth before v1
([ADR 0013](../architecture/adr/0013-row-level-security-for-module-contexts.md)) but not yet enforced.

Each accepted write commits its business mutation and a tenant-scoped, attributed audit snapshot
in one transaction. Adopted wording, rubric point context and explicit profile references remain
available through immutable publications and business history. Classification history retains
the tag labels applied at that time. Snapshots are retained in full, but history pages select only
summary columns; `GET .../history/{entryId}` returns one snapshot of the same skill or profile.

## Representative matrix and assessment shapes

These cases describe supported product behavior, not a spreadsheet import format. Keep employee
names, project details and assessment text private. Authorized historical transcriptions belong in
[personal source records](03-historical-assessment-implementation.md), never repository fixtures.

| Source shape | Umbrine treatment and delivery boundary |
| --- | --- |
| Shared skills referenced from several discipline sheets | One organization-owned skill can appear in several target profiles. Tags aid discovery; neither a worksheet nor a department requires a separate skill copy. |
| Technical and soft-skill requirements for the same seniority | One target profile explicitly selects both sets of skill/level revisions. Its requirements are independent of tag classification. Blank source requirements do not become failed or unassessed results. |
| Four-step proficiency, English labels, binary abilities and non-applicable upper levels | Published skills own their ordered level labels. Maintainers can replace the four defaults or use one demonstrated-ability level. Omit non-applicable levels and preserve qualifications in the source text; do not invent missing language or binary rubrics. |
| Repeated criterion text, formula-derived values or changed names between revisions | Manual setup retains original wording and requires explicit source-to-skill mapping. Renamed, merged or split skills cannot be mapped automatically by label. No spreadsheet import is introduced. |
| XP totals with narrower conditions, such as experience in an alternative technology | Rubric points retain their wording and optional numeric threshold. A scalar threshold alone does not represent every qualification. The [experience workflow](03-practical-experience-implementation.md) records active-use estimates and applies a versioned conversion policy. |
| Required level, assessed level, long comments, prior comments and new experience | Historical source records retain original ratings/narrative, attributed contributions and scoped XP claims; personal roadmaps retain explicit provisional mappings. Native point findings and independent confirmation are not fabricated. |
| Several contributors' conclusions, improvements, changes and movement recommendations | Historical source records retain attributable conclusion sections and unassigned source text. Native consolidation and approval use the separate PPR workflow; Personnel owns resulting job changes. |
| Below-target findings, unassessed items and a positive overall recommendation | Review comparisons retain separate meanings and the target/profile context. A recommendation does not erase a remaining skill gap; counts and summaries do not substitute for the underlying findings. |

## Verification and operating boundary

`GrowthFrameworkTests` covers source preservation, revision/profile pinning, grouped filtering,
optimistic conflicts, invalid references, cross-organization isolation, live permission revocation,
published root/child guards, audit rollback, runtime grants and HTTP/CSRF admission.
`ModuleBoundaryTests` includes Growth's public contracts and private implementation boundary.
The Growth Playwright journey covers authoring/publication, historical revisions, pinned profile
requirements, reader/outsider refusals and desktop/mobile layout on the disposable E2E topology.
These are executable verification paths, not a claim that every acceptance scenario has run.

The AppHost explicitly composes a Growth portal using the existing customer API and identity
boundary. Fresh local/E2E realms include its callback URLs. An already imported persistent local
realm needs its customer client's redirect/logout URLs updated before signing in through Growth;
restarting Keycloak does not replace an existing realm. Preserve developer data and use the
normal identity administration path rather than resetting the realm.
