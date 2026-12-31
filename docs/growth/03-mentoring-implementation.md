# Mentoring assignments and shared roadmaps

Person-wide assignments provide readership for the [employee–mentor loop](02-first-use-scope.md#employee-and-mentor-development-journey).
Coordinators assign multiple mentors/readers, employees can inspect their participants, and assigned
people can follow saved roadmaps. The [objective-review workflow](03-roadmaps-implementation.md#roadmap-assessor-authority) adds separate roadmap assessor assignments, agreement and completion claims. Formal feedback publication belongs to [native PPR](03-performance-reviews-implementation.md),
and private assistance to the [objective](03-assistance-implementation.md#objective-drafting-and-claim-coverage) and
[planning](03-assistance-implementation.md#planning-and-skill-drafts) workflows. Independent historical
starting-level confirmation remains separate future work.
Self-completion and starting levels retain their provisional meanings.

## Ownership and identity

Growth owns `roadmap_participant_sets` and `roadmap_participants`. A set belongs to an applied
Personnel person within the selected organization, independently of whether they have an account
or roadmap. Assignments govern the person’s active and closed roadmaps; closing or starting a plan
does not recreate or transfer these relationships. Reads and assignment changes never create a roadmap. The participant-set version is
independent of the plan/objective versions, so assignment edits do not conflict with employee work.

A participant records its kind (Mentor or Reader), explicit account ID, linked Personnel person ID
and retained display name. New assignments require another active organization member with an applied,
linked Personnel profile. Both kinds are read-only; neither grants objective approval.
One employee can have several of each, including a person participating in both capacities. Duplicate
assignments of the same kind are idempotent after checking the expected version and current link.

Suspension, unlinking or a changed participant link makes an assignment unavailable. No relationship
transfers to a replacement account or person. The coordinator removes the old assignment and adds
the intended replacement explicitly. Saved assignments and their history are retained until changed;
active membership and the current account/person association determine usable access on each read.

Accepted changes update the set and append attributable full snapshots in one transaction. Optimistic
conflicts preserve the newer set. Removing a participant removes that current relationship, retaining
prior snapshots. The module-owned migration, runtime grants, tenant query filters and save guards cover
both entities. Runtime history remains append-only.

## Permission and resource checks

| Capability | Required relationship | Operations |
| --- | --- | --- |
| `growth.roadmap.manage-own` | Current trusted link identifies the employee | Existing own-roadmap operations and the owner's participant list. |
| `growth.mentoring.coordinate` | Selected organization; initially organization-wide coordination | Minimal employee/candidate identities, assignment summaries, participant changes and assignment history. |
| `growth.roadmap.view-assigned` | Current explicit mentor/reader assignment with matching account/person identities | Assigned roadmap list, saved content/objectives/history and referenced published definitions. |

Every operation rechecks active organization admission. Access's additive direct grants/business roles
supply capabilities; Growth enforces its resource predicates. Technical administration, framework
maintenance, job titles and Personnel HR relationships grant no implicit roadmap access. A coordinator
needs a separate reader/mentor assignment and read grant to open detailed content. Employees inspect
their participants but do not manage those assignments.

Coordination responses expose names, assignment counts/availability and whether a roadmap exists.
They contain no plan, starting-level, objective-title or evidence text. Assigned collections apply
the relationship before search, counts and paging. Objective/history reads also check the requested
employee/roadmap, so a guessed objective address cannot widen access.

Contextual definition reads allow exact published revisions referenced by the saved roadmap, its
objectives or retained business snapshots, including a target profile's explicit skill requirements.
Archiving or publishing a new revision does not invalidate retained references. The shared path
does not expose unrelated publications or framework drafts and needs no catalogue permission.

Saved roadmap notes, supplied evidence and adopted business text follow roadmap readership. Raw
assistant state, unapplied proposals, historical assessment source documents and private HR/formal-review
feedback are outside these contracts. Evidence references do not authorize fetching the referenced
source, and stored URLs are not fetched or represented as verified content.

## Module and HTTP interfaces

Use the existing `IPersonnelDirectory` and `IOrganizationMemberDirectory` for minimal identities and
live membership/link checks. Growth does not query private Personnel or Access tables, nor require
grant-administration authority to populate participant choices. Candidate eligibility is rechecked
on assignment. A participant can be assigned before their read grant exists; the UI explains that
assignment alone is insufficient, without claiming to inspect another user's effective permissions.

| Contract | HTTP prefix under the selected organization's `/growth` | Boundary |
| --- | --- | --- |
| `IMentoringAssignments` | `/mentoring` | Search/page coordination summaries; get a participant set, eligible candidate page and assignment history; change a participant with the expected set version. |
| `IMyRoadmapParticipants` | `/me/roadmap/participants` | Read the current employee's participants using existing own-roadmap admission. |
| `ISharedRoadmaps` | `/shared-roadmaps` | Search/page only assigned employees; read the active workspace or a retained plan by ID, page all assigned-person roadmaps, and read objectives, changes and contextual published definitions. The workspace carries the mentor/reader roster only for a person-wide mentor/reader; a [plan-only assessor](03-roadmaps-implementation.md#roadmap-assessor-authority) receives none. |

The write endpoint uses the existing organization/CSRF boundary. Other-person mutation methods are
absent: `IMyRoadmap` still derives its owner from the actor. Own/shared objective lists reuse the
same projection with different entry-point admission. A not-started shared workspace is a valid
read result. Current minimal-directory joins remain in Growth's consumer code; growing directory
scale should be addressed through paged owning-module contracts rather than private-table joins.

## Portal composition and verification

**Mentoring** provides a coordinator table and overlay participant editor, with deliberate Add/Remove
commands and assignment history. History rows show the change, actor and time; the participant or
assessor snapshot loads only when an entry is expanded, through `.../history/{entryId}` behind the
same coordinator admission. The form uses TanStack Form and the shared paged Combobox;
selection drafts and pending writes use the existing unsaved-change guards. Remove requires a concrete
participant confirmation. Stale changes retain the selection and offer a refresh.

**My roadmap** includes Participants. **Shared roadmaps** shows assigned employees, participation
kinds and a not-started state. The shared workspace follows the existing Overview, Objectives,
Starting levels, Plan, Participants and History tabs. Objectives use cards/table with a contextual
overlay; saved values render as details without editing/completion commands. Shared requirement/gap
and history views reuse the owning roadmap components with separate authorized transport/cache keys.

`RoadmapWorkspace` and `ObjectiveWorkspace` own the common section structure. Both audiences use
`RoadmapObjectives`, `TargetProfile`, `Baselines` and `ProgressEntries`, including state totals,
overdue indicators, collections and contextual panels. The owner adapter supplies TanStack Form
fields, autosave and mutation capabilities; the shared adapter supplies saved values and its
explicit read scope. It mounts no owner mutation hooks or catalogue-selection queries. The
shared scope cannot accept editing capabilities in the workspace interfaces. Server admission
and source-specific cache keys remain distinct from this presentation reuse.

Queries are scoped by account, organization and shared employee. Refused reads hide saved snapshots;
loss of shared access closes the content view, cancels its requests and removes its scoped cache.
A reopened view obtains a fresh authorized workspace before showing cached content.

`GrowthMentoringTests` covers pre-roadmap/unlinked-employee assignment preparation, independent
versions, duplicate/stale/invalid writes, scoped readership, role revocation, removal, suspension,
relinking, filtered paging, retained published revisions, tenant isolation, CSRF and audit rollback.
The browser journey exercises coordinator/employee/reader behavior, desktop/mobile overlay reads and
revocation of an open shared view. The existing Growth suites retain regression coverage of own work.
