# Candidate interview preparation

Implemented 5 November 2026. This is the manual candidate-specific preparation increment from
[assessment behavior](02-assessment.md#reusable-plans-and-candidate-briefs), following
[candidate sources and briefs](03-candidates-and-briefs-implementation.md). It does not imply
completion of interview scheduling, independent feedback or hiring decisions.

## Delivered flow

A visible candidate case has an **Interview preparation** tab when its viewer can also view
the interviewer registry and interview-content library. The preparer assigns available people
from that Opening’s pool to ordered blueprint sections, then selects published questions or
exercises for a particular assigned person. Structural sections can have participants without
library material. The paged, searchable picker shows duration and descriptive technology context.
Selected material opens its exact published revision.

The manual form uses shared Base UI controls, TanStack Form and the shared TanStack Table
collection, including mobile cards. Save is explicit: the user can assemble assignments before
committing them. Shared save/error feedback and the global unsaved-change guard apply. Discard
requires confirmation and restores the last saved preparation. Each successful save appears in
the candidate case’s attributable history.

Selecting someone is preparation data, not an invitation or a permission grant. Existing
creator/view-all case isolation remains in force. The current increment is a preparer-owned
workspace; assigned participants’ case access, individual notes and independent contributions
remain subsequent interview-workspace design. Shared candidate sources and private assistant
transcripts are not republished by this operation.

## Selection and feasibility

Eligibility requires an active Opening-pool participant, a published, unarchived content revision
and at least one section criterion whose exact rubric revision is linked by that material and
covered by that person’s current confirmed qualification. Technology text remains descriptive;
`.NET` in notes does not qualify someone automatically. The picker defaults to the latest published
revision, while an existing selection retains its explicitly chosen immutable revision.

A registered person’s linked application account supplies their personal exact-item exclusions.
An exclusion removes the option for that person, not for every participant. Private exclusion
reasons and ownership data are never returned. An unlinked Personnel identity has no application
account’s exclusion set. Semantic-equivalence avoidance for new assistant selection remains part
of that later inference increment; this manual picker does not claim deterministic paraphrase
matching.

Checks on the saved preparation remain advisory:

- Missing/unavailable participants and qualification gaps.
- Available eligible material with known time below the section allocation.
- Unknown duration counts, kept separate from known minutes.
- Selected time under/over the section budget, and intended criteria without selected material.
- Selected material that has become unavailable, and repeated items across sections.

An item linked to multiple criteria contributes its duration once. Repeated selections across
sections contribute selected time to their first section only. Available time is calculated per
section from distinct current items, not as a globally packable schedule. Unknown estimates are
uncertainty rather than evidence of adequate time. Structural sections have no material-time
requirement. These checks cannot prove that an interview will cover every topic or fit exactly;
conversation depth and follow-ups remain human planning decisions.

The current checks describe the saved preparation, with an explicit prompt to save when the
editable selection differs. No shared questions are generated, changed or published implicitly.

## Persistence and source changes

The Hiring module owns `interview_preparations`, `interview_preparation_sections` and
`interview_preparation_materials`, added by migration
`20261105093540_CandidateInterviewPreparation`. Fixed-shape state uses relational columns/children;
participant IDs and criterion identifiers use PostgreSQL primitive value collections. Ordered
sections retain their blueprint text/budgets and selected published material references. Module
provisioning grants the customer Server access to the new tables.

The preparation has an independent optimistic version. A source fingerprint captures the current
case version, resolved Opening/blueprint, pool qualifications/availability and relevant published
material/exclusions. Save checks both versions inside a serializable transaction and commits
business state and case audit together. PostgreSQL serialization conflicts become normal record
conflicts. Editing preparation does not change the case’s screening/brief version.

A source change retains the saved snapshot and displays a notice. **Use current blueprint and
review selections** explicitly adopts current sections, retaining assignments for matching section
keys and dropping removed sections. Saving then captures the current blueprint and sources.
Existing unavailable selections remain inspectable/removable and produce warnings; the same
reference cannot be newly added or reassigned through the retention exception. Case archive
prevents preparation writes while preserving reads/history.

## Verification and remaining work

The increment has deterministic policy tests and PostgreSQL service tests for persistence/audit,
version/source conflicts, exclusion privacy and tenant/archive refusal. The isolated Playwright
journey exercises named assignments, published selection, explicit save, warnings/history,
mobile layout/discard and refusal to read another author’s case. Verification completed:

- Solution build and portal/E2E type checks passed; generated OpenAPI types match.
- All 226 deterministic unit/policy cases and all 262 PostgreSQL integration cases passed.
  The five preparation integration cases passed again after the final source-removal fix.
- The final isolated desktop/mobile Playwright journey passed, including named audit snapshots,
  saved selection, discard and private-case refusal. Screenshots were visually inspected.
- Formatting, lint, documentation links and EF model/migration consistency checks passed.
- The local finite Migrator completed on 5 November at 09:52 UTC with exit code zero.
  Migration history, the three tables and read access under `umbrine_customer` were checked in
  a read-only transaction. Existing business values were not changed.

A subsequent [resource-pressure investigation](../../orchestration/README.md#shared-vm-verification-resources)
found shared task-limit exhaustion during the verification window, including Aspire thread/process
creation failures. Heavy verification is now explicitly serialized. This supplements the original
startup observations; it does not turn a failed browser attempt into a test pass.

Earlier browser attempts encountered prepared-account startup/sign-in failures, and an initial
assertion used a button selector for a history heading. The selector was corrected; the final
run passed after compilation and other suites finished. No infrastructure reset or timeout
increase was used. This increment makes no inference calls and does not claim founder manual
acceptance.

Next: native MAF-assisted selection using these same eligibility/adoption rules, explicit
candidate/participant context and conversational refinement. Organization/personal method
libraries, participant sharing, scheduling, during-interview notes and independent assessment
remain separate slices. The assistant must not create new shared content implicitly.


Focused commands:

```bash
pnpm test:unit --filter-class Umbrine.InferenceTests.Hiring.Preparation.InterviewPreparationRulesTests
pnpm test:integration --filter-class Umbrine.IntegrationTests.InterviewPreparationTests
pnpm test:e2e --environment Playwright__Test=interview-preparation.spec.ts
```
