# Growth framework implementation

The first Growth increment supplies manual framework authoring and publication. Roadmaps,
starting-baseline confirmation, mentoring, practical-experience assessment and formal PPR remain
subsequent work under the [first-use scope](02-first-use-scope.md). Definition publication does
not assess a person or confirm proficiency.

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
engine. No inference dependency is needed for this manual framework increment.

## Definitions and publication

Skills have stable identities and public slugs, optimistic versions, an editable draft and
immutable numbered publications. Initial proficiency labels are Basic, Intermediate, Advanced
and Expert; maintainers can change the labels, descriptions and number of levels. Levels and
assessable points retain explicit keys and order. A level includes lower-level expectations by
default; opting out requires an explanation before publication. Optional point-level XP thresholds
are numeric requirements, not experience calculations or confirmations.

Draft saving permits incomplete content. Publication validates the full definition. Starting a
revision copies the last publication without changing it. Manual source text is saved verbatim;
the portal does not infer, summarize or rewrite pasted wording. File/spreadsheet imports and
assisted framework structuring are not implemented.

Target profiles have their own drafts, publications and optimistic versions. Each requirement
selects one published skill revision and an existing level. Unpublished, foreign-organization,
missing and duplicate skill requirements are refused. Starting a profile revision preserves its
existing references; publishing another skill revision does not refresh them automatically.

The portal provides autosave, save-failure recovery, publication, revision creation and read-only
historical publication views. Save acknowledgement preserves edits made while an earlier save was
in flight. Explicit reload replaces local edits. History loads on request and retains adopted
source wording and requirement context.

## Classification

Tags have names, optional dimension groups and optimistic versions. Vocabulary names are unique
within a group irrespective of case. Classification uses tenant-scoped skill/tag associations;
renaming or regrouping tags does not change skill rubrics or profile requirements.

Skill filtering matches any selected tag within a group and every selected group. Filtering,
counting, ordering and paging run in the database before response projection. Detail reads load
the active draft/publication and publication numbers without materializing every historical
rubric. Split queries avoid multiplying source text across nested level/point rows.

## Security and retained meaning

`growth.framework.view` permits framework reads; `growth.framework.maintain` permits reads and
writes. Technical administration grants neither. These are organization-wide framework permissions;
they do not establish future employee/mentor roadmap readership or assessment authority. Existing
Access roles/direct grants and live membership checks supply admission and revocation behavior.

The `growth` schema uses native tenant ownership filters, save guards and composite relationships.
Published revision and child mutations are rejected by synchronous and asynchronous save paths.
Runtime credentials cannot rewrite audit history, alter the schema or read migration bookkeeping.
Arbitrary raw SQL remains a privileged boundary; PostgreSQL RLS is not selected by this increment.

Each accepted write commits its business mutation and a tenant-scoped, attributed audit snapshot
in one transaction. Source text, rubric point context and explicit profile references remain
available through immutable publications and business history. Classification history retains
the tag labels applied at that time.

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
