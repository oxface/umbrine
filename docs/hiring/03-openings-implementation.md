# Opening preparation and assisted requirements

Implemented 31 October 2026 as the next bounded Hiring slice after
[Opening type authoring](03-opening-types-implementation.md). This increment prepares specific
hiring needs; candidate considerations, pipeline stages and Opening publication
remain subsequent work. The [interviewer pool follow-up](03-interviewer-pools-implementation.md)
adds preparation-level people selection and declared coverage; interview assignments remain later work. It does not publish reusable definitions or advertise a vacancy.

## Manual authoring and sources

Openings have organization-owned immutable identities and opaque fallback addresses, optional
human-assigned codes, optimistic versions, name, description, saved
Background notes, a selected Opening type revision, additional criterion revision references
and Opening-specific requirement settings. The first save can be incomplete and unlinked.
Codes such as `EG4090` appear in lists and the editor header, support search and sorting, and
produce a normalized preferred URL alias such as `eg4090`. Changing or clearing a code retains
all earlier aliases in `hiring.opening_addresses`; an alias cannot be reassigned to another Opening
in the same organization. The opaque address continues to work. Aliases resolve at the application
query boundary for authoring, preparations, blueprints, interviewer pools and candidate links;
relationships and private conversations retain the immutable Opening ID. Codes without usable
ASCII letters/numbers keep the opaque fallback; reserved route/opaque-address prefixes receive
`code-`. The shared form field uses ordinary autosave, version checking and audit. Assistants
preserve the human-assigned code during proposal adoption.

The type picker defaults to the current working revision, including drafts, previews its scope,
and permits an explicit selection of older published revisions. A new type revision is never
adopted automatically.

The selected revision's scope and rubrics are resolved on read. Edits to selected draft definitions
are live inputs. Published revisions remain immutable. Inherited criteria can be explicitly
excluded without altering the type. Additional criteria use the shared paged/debounced criterion
revision picker extracted from the type editor. Duplicate inherited/additional identities resolve
once, with the inherited revision taking precedence unless this Opening explicitly overrides it.
Removing an additional criterion is explicit.

The Definition shows a newer published/draft revision notice beside each selected criterion.
Revision selectors include status and publication/latest-save time, and update references in place.
An inherited criterion stores its optional `RevisionOverride` with the Opening-specific requirement;
its source remains inherited and the reusable type is unchanged. “Use Opening type revision”
clears the override. Additional criteria change their existing reference directly. Targets, notes,
priorities and exclusions survive either action; unknown target keys remain visible for review.
These changes use ordinary autosave, authorization, optimistic/source-version checks and audit.

AI-generated requirements cannot set `RevisionOverride`; adoption preserves the human's existing
selection. A scoped proposal compares its observed type against the unmodified reusable type,
then resolves the Opening's effective rubric under the existing source locks. Overrides do not
change shared definitions or bypass source viewing. The optional revision scalar now lives on the
relational requirement row. `OpeningCriterionRevisionOverrides` remains the earlier metadata-only
change in migration history.

Each criterion has an optional target level key, optional Low/Normal/High emphasis, assessment
notes and an exclusion flag. No target differs from a deliberate None target; priorities do not
calculate scores or progression decisions. A changed scale does not erase an old target. Detached
requirement settings remain visible until deliberately removed and survive assisted adoption.
The source remains authoritative for the rubric, rather than copying a mutable Opening-specific
rubric that could silently change assessment meanings.

The current [relational storage increment](03-relational-business-state.md) keeps Opening fields
in columns and requirements/additional criterion references in tenant-owned child tables. Criterion
rubrics and rating defaults follow the same relational pattern. Transport values copy collections;
no DTO mutation changes tracked state. Source references remain authorized/resolved by Hiring
application services. Earlier JSON mapping migrations remain historical; runtime business reads
and writes use only the relational model. Opaque native history/checkpoints and versioned authoring
proposals/source snapshots retain their document storage.

## Permissions, concurrency and history

`hiring.openings.view` and `hiring.openings.maintain` are independent business permissions registered
with Access. Maintenance includes viewing. Source reads retain their existing criterion/type
viewing boundaries. Technical organization administration does not grant Opening authority.
Lists use shared server pagination, escaped case-insensitive name/code search and sortable name/code headers.
The portal reuses TanStack collection results/cards, pagination, feedback, tabs and global dirty-state
handling. Editor autosave acknowledges submitted values without replacing newer unsaved edits.

A SHA-256 source fingerprint covers the selected type metadata and resolved criterion revisions,
publication states and complete rubric contents. Saved-draft requests check the prior Opening
version and source fingerprint before adopting edits. Apply checks the conversation's captured
fingerprint. Source aggregates are locked in a consistent order with `FOR SHARE NOWAIT` until
adoption commits, so another request cannot modify a source between checking and adoption.
Busy sources and stale content produce the existing conflict response; no partial adoption occurs.
`OpeningSources` is an application source-resolution coordinator, not an aggregate. PostgreSQL
definition-lock queries live in the persistence-owned `HiringDefinitionLocks`, also reused by
Opening type criterion adoption.

Opening creation, saving and assisted adoption produce attributable typed audit snapshots,
including resolved source content and proposal provenance. Private conversation text is separate.
The additive module migration creates `hiring.openings` and `hiring.opening_conversations`;
module provisioning adds restricted customer-runtime grants. Existing developer data is retained.

## Assistant and native persistence

`OpeningDraftAgent` uses MAF native structured output with the configured Terra model, low
reasoning, 32K output capacity and the established 128K input/history admission policy. The
1 November scope increment adds authorized, paged `SearchOpeningTypes`/`ReadOpeningType` and
`SearchCriteria`/`ReadCriterion` native tools. Native function invocation is serial with a
12-iteration ceiling. The planner emits a typed plan with coverage decisions. Subsequent native
graph steps run the shared Criterion drafting steps and assemble its exact typed results.
The parent chooses scope and expectations; it does not generate rubric text. The
[composition guide](03-authoring-composition.md) owns the shared graph and task/session semantics.

Both Opening and Opening type assistants now share criterion suggestion contracts, matching and
matching instructions, the same specialist Criterion agent, catalogue tools, observed-reference admission, pure
suggestion rules and transactional draft adoption under `Criteria/Authoring`. The Opening type
wrapper retains its revise/extend behavior. Opening scope supports Reuse/Create and leaves
shared-rubric revisions in the individual criterion editor. The portal shares its criterion decision
card, rubric preview and editing handoff between the two assistants.

Proposal `Requirements` always contains exactly one expectation per inherited criterion. A null
`Scope` preserves the saved selection and all additional expectations unchanged. An explicit
scope chooses an observed type revision (or null for an unlinked Opening) and pairs each additional
criterion decision with its own Opening expectations. Create suggestions contain complete rubrics;
no fake slug represents a criterion that does not yet exist. Organization scale defaults are
captured in generation input. Domain rules reject duplicate identities/keys, unknown targets,
invalid priorities, excluded additions and shared-rubric edits in this flow.

Read-only tools record exact authorized observations in the private conversation. Apply locks the
proposed type, checks a fresh aggregate version and compares its resolved child rubrics against
the observed snapshot; child draft edits can change without advancing the type version. The
shared criterion adopter locks and rechecks every reused criterion. Creating drafts requires
criterion-maintenance permission; reuse needs viewing. All new drafts, exact revision links,
Opening changes, audit and native review state commit in one transaction. Apply performs no
inference. Applied Create suggestions become Reuse with assigned identities for later refinement.

The additive `OpeningScopeObservations` migration adds two JSONB observation columns and the generation rating scale without
replacing developer data. The new native workflow definition is `opening-authoring-v5`; its latest
conversation query selects the compatible definition instead of attempting to reinterpret older
checkpoint shapes. Older records are retained; no legacy-state bridge is introduced.

The workflow uses the established native agent binding, chat-protocol result adapter, typed review
port and explicit accept/refine/discard graph. Gloaming's EF history, checkpoint and visible
transcript stores participate in the caller's transaction. Conversation locks and owner/tenant
admission match the other Hiring authoring flows. Native state, chosen head, transcript, Opening
changes and audit commit together. Failed inference rolls back provisional native state and
records failure separately. Apply performs no additional model call. Stale proposals are visible
and require regeneration/refinement against the current saved inputs. Each visible proposal retains
the source snapshot used for generation, so historical rubric labels and content stay accurate
after subsequent definition edits.

The composer starts generation when there is no active conversation or the user selects New
conversation. In a conversation awaiting review or already applied, sending further instructions
calls `RefineProposalAsync`, restoring its native checkpoint and agent history with the current
saved Opening, selected source snapshot and previous proposal. Apply adopts the proposal without
inference and leaves a native review request available for another refinement. Discard closes
that conversation; a later send starts a new one. Refinement generates another reviewable proposal
and does not change saved Background notes or automatically apply business changes.

## Specialist handoff, typed state and forms

The [shared authoring composition](03-authoring-composition.md) owns planner contracts, exact
source delivery, native sequential criterion tasks, typed assembly and refinement. All three
workflows use the same Criterion drafting graph; there is no nested drafting tool, hidden result
cache, modified output schema or response-rewriting middleware.

Known proposals and observations map directly as typed complex JSON values with encapsulated
collections; there is no persistence mirror or converting proxy. Scales remain typed JSONB
documents. The metadata-only `DirectAuthoringValues` migration preserves existing JSON columns
and data. Opaque checkpoints,
working history and versioned visible transcript storage remain Gloaming-owned. Current graph
versions exclude older incompatible private conversations without a compatibility bridge.

The three Hiring editors use pinned TanStack Form for editable values and field touched state,
composed through shared Base UI `FormTextField`/`TextField`. TanStack Query retains transport and
700 ms autosave. Save acknowledgements update the saved baseline without replacing newer edits;
Apply/reload intentionally replace values. Incomplete drafts remain permitted, with complete
publication validation owned by the business transition. Collections retain TanStack Table.

## Evaluation and verification

```bash
pnpm evals:openings:offline
pnpm evals:openings:smoke
pnpm evals:openings:regression
pnpm evals:openings:calibrate
pnpm test:e2e --environment Playwright__Test=openings.spec.ts
```

Nine native regression scenarios cover tailored targets across scales, explicit exclusion,
preserved human settings, unspecified expectations, untrusted rubric text, inferred scope with
missing AI Engineering coverage, equivalent draft reuse, no matching type and refinement from
Create to Reuse. The shared native catalogue fixtures exercise tool-enabled generation; production
rules and observed-reference admission validate outputs. The Sol judge assesses semantic coverage,
including the distinction between AI solution engineering and AI-augmented development. Six fixed
calibration controls include correct inference and an incorrect conflation of those two subjects.
Microsoft's JSON/HTML reports and the Gloaming call ledger remain the reporting path. Regression
caps nine parent/tool loops, up to four specialist tasks per evaluation case and judges at 153 calls; calibration caps six judges at six calls.
Offline fixtures make zero provider calls and do not establish model quality.

Verification on 31 October 2026 passed 105 unit tests, 150 integration tests and three architecture
tests, frontend type checks/build, formatting and lint. The isolated Playwright journey covers
manual scope selection, targets/priorities/exclusion, additional criteria, mobile assistant
generation/refinement/adoption, unchanged library definitions and desktop history. Integration
checks also cover source changes/locks, retained proposal sources, native recovery, failure
rollback, permissions and tenant isolation.

The 31 October live regression passed all five scenarios and judge calibration matched all four fixed
controls. The complete development check used 28 provider calls, including the initial calibration
that correctly rejected an inconsistent positive fixture. That fixture's request was corrected to
explicitly ask for its expected assessment notes; the judge was unchanged. Microsoft's native
reports and call ledgers are retained under ignored evaluation artifacts. On 1 November 2026,
the founder confirmed that description generation produced a useful result and was applied.
This confirms that path, not the complete acceptance journey. The review identified inherited
bold control text (corrected by reusing the shared Base UI text field) and the missing
[description-driven scope assistance](02-definitions.md#description-driven-opening-scope).
The follow-up implements type inference and missing-criterion proposals; its founder acceptance
remains pending. The [queued source cases](02-v1-acceptance.md#pending-founder-source-cases)
include missing AI Engineering coverage and a later overlapping/conflicting .NET checklist review.

Before manual review, grant Maintain Hiring openings plus source viewing through the existing
organization role/grant UI. Existing maintainers of criteria/types already have those source read
capabilities. In Hiring navigation choose Openings, create a draft, select a type revision, tailor
requirements and use the assistant. Organization allowance continues to be managed in Workforce.

### Scope follow-up verification, 1 November

All nine live Opening regressions passed with 29 provider calls; the revised Sol judge matched
all six calibration controls using six calls. Reports remain under
`.artifacts/evals/1414feac2706401fada89c381dd8d8ca/` and
`.artifacts/evals/d649598f856a498488891d1a0e7b3edf/`, including Microsoft's native HTML/JSON
and Gloaming's ledger. The three offline suites passed 31 fixtures with zero calls.
The final checks passed 117 unit tests, 164 integration tests and three architecture tests,
all portal builds/type checks, formatting, lint and generated API drift checks. Integration cases
include stale proposed types and child rubrics, revoked criterion maintenance, reuse without
maintenance, captured scale defaults and full business rollback after native resume failure.
The isolated Opening/Opening type Playwright journeys cover manual tailoring, mobile scope
inference, Create-to-Reuse refinement, atomic Apply, follow-up reuse without duplication and
opening the new draft in its criterion editor. Founder acceptance of this expanded flow is pending.

To try the new flow on an existing Opening, start a conversation and ask to suggest an Opening
type and populate assessment scope from its description and management notes. Review the type,
criteria decisions, targets and notes, refine any mismatches, then Apply. AI Engineering should
appear as a proposed draft when building AI-powered solutions is absent from the existing
library; it should reuse equivalent existing coverage otherwise. Open the linked draft for deeper
rubric work and publication. The separate .NET checklist conflict/overlap review remains queued.


### Independent-agent verification, 1 November

The final working tree passed 315 ordinary backend checks (123 inference/unit checks,
167 PostgreSQL/HTTP integration checks, three architecture checks and 22 host-profile checks).
The four isolated Hiring browser journeys passed, including manual authoring, mobile workspace
switching, native checkpoint recovery, criterion extension/adoption, new draft reuse after Apply
and preservation of newer field edits while an earlier autosave response was delayed. All portal
builds/type checks, generated API drift, formatting and lint passed.

The nine live Opening type cases passed in 45 provider calls under
`.artifacts/evals/b0b5d21e0a3940e0903552026908c70e/`. The nine live Opening cases passed in 33
calls under `.artifacts/evals/a683f3a7dfeb4b58a07ed4d40f1bca0c/`. The revised Opening judge matched
all six fixed controls in six calls under `.artifacts/evals/ce73e583228b4176b54908214093cf34/`.
All retain native Microsoft HTML/JSON reports, typed Gloaming ledgers, model metadata and usage
including specialist calls.

The first Opening type run exposed a native response-adapter defect: report conversion reused
the raw parent response instead of the completed specialist payload. That failed run used 44
calls and remains under `.artifacts/evals/800861bfc74b4808967c5645317e898f/`. Offline fixtures now
omit rubric content in the parent transport response, and a focused regression checks exact
specialist content and model metadata through both typed output and native report conversion.
The first Opening run then correctly rejected overlapping new assessment areas (35 calls,
`.artifacts/evals/79b9f04016ed4657a1aea60ede4d6fd7/`); the planner now separates distinct coverage
from project-specific implementation context. Total provider usage including failed runs and
calibration: 163 calls, within the explicitly approved 312-call allowance. This is earlier
verification evidence; the current shared graph and later checks are recorded in the
[composition guide](03-authoring-composition.md).


The existing local Migrator applied `TypedAuthoringConversations` successfully and the rebuilt
local Server returned healthy, preserving developer data. All 31 offline cases passed on the
final working tree, with no pending EF model changes. Native workflow definition changes require
a new Opening or Opening type conversation; existing business drafts and published definitions
remain available. The founder's staged review snapshot was preserved throughout this follow-up.

## Founder acceptance, 1 November 2026

After the shared Criterion composition and persistence simplification, the founder confirmed
that the generated Opening draft was good and the current Opening contained all needed data.
This records acceptance of the description-driven preparation path. Individual manual results
for every refinement, reload, concurrency and proposed-criterion decision check were not reported.
The separate overlapping/conflicting .NET checklist case remains in the
[acceptance queue](02-v1-acceptance.md#pending-founder-source-cases).

Openings currently expose one editable record and attributable history, with a technical
concurrency version. Explicit Opening publication/revision and candidate lifecycle behavior
remain subsequent slices; reusable types and criteria retain their selected revision links.
