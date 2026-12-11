# Opening preparation and assisted requirements

Current Opening authoring, source revisions, requirements and native assistance.
[Definition behavior](02-definitions.md) owns the business rules.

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
A save may retain such a target unchanged, but it cannot set or change a target to a key that is
not a level of that criterion's effective rubric (`hiring.opening.target-invalid`): the type
default revision or the Opening's saved `RevisionOverride`. A requirement outside the effective
scope cannot gain a new target. Assisted adoption applies the same check to the adopted draft.
These changes use ordinary autosave, authorization, optimistic/source-version checks and audit.

AI-generated requirements cannot set `RevisionOverride`; adoption preserves the human's existing
selection. A scoped proposal compares its observed type against the unmodified reusable type,
then resolves the Opening's effective rubric under the existing source locks. Validation and the
review snapshot use that effective prospective rubric: the observed type revision with this
Opening's saved revision selections applied. Apply resolves it again under the source locks and
refuses with a conflict, before any change, unless it matches the reviewed snapshot exactly; the
proposal then needs refinement or regeneration. Overrides do not change shared definitions or
bypass source viewing. The optional revision scalar now lives on the relational requirement row.
`OpeningCriterionRevisionOverrides` remains the earlier metadata-only change in migration history.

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

The definition presents requirements as a table with target, priority, inclusion/source status
and revision warnings. Selecting one opens contextual override/notes/rubric editing; adding an
extra criterion uses a bounded panel. Type search uses server matching and continuation inside
the combobox popup. Blueprint section and brief/report finding editors reuse their existing
summary tables with responsive detail panes. These are presentation changes: inherited/reset
behavior, pinned revisions, unassessed findings, source admission and proposal application retain
their existing owning commands. Main record tabs use validated URL state; record identity keys
exclude the selected tab.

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
graph steps run the shared Criterion drafting steps (at most 20 specialist drafts per request)
and assemble its exact typed results.
The parent chooses scope and expectations; it does not generate rubric text. The
[composition guide](03-authoring-composition.md) owns the shared graph and task/session semantics.

Both Opening and Opening type assistants now share criterion suggestion contracts, matching and
matching instructions, the same specialist Criterion agent, observed-reference admission, pure
suggestion rules and transactional draft adoption under `Criteria/Authoring`. The shared criterion
catalogue tools live in the module's `Authoring/Tools`. The Opening type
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
calls `RefineProposalAsync`. While the Opening source fingerprint is unchanged, it restores its
native checkpoint and agent history with the current saved Opening, selected source snapshot and
previous proposal. After a source change, such as an unlinked Opening type or a removed additional
criterion, it starts a fresh native session from the currently resolved Opening only, without the
previous proposal, earlier turns or earlier catalogue observations, so removed rubric text never
reaches the provider again. This includes an Apply that changed the Opening's sources: the
conversation keeps the fingerprint its working history was built from, so its next refinement starts
fresh, while staleness compares the adopted proposal with the current sources. The visible
transcript is retained but not replayed. Apply adopts the
proposal without inference and leaves a native review request available for another refinement.
Discard closes that conversation; a later send starts a new one. Refinement generates another
reviewable proposal and does not change saved Background notes or automatically apply business
changes.

## Specialist handoff, typed state and forms

The [shared authoring composition](03-authoring-composition.md) owns planner contracts, exact
source delivery, native sequential criterion tasks, typed assembly and refinement. All three
workflows use the same Criterion drafting graph; there is no nested drafting tool, hidden result
cache, modified output schema or response-rewriting middleware.

Known proposals and observations map directly as typed complex JSON values with encapsulated
collections; there is no persistence mirror or converting proxy. Scales remain typed JSONB
documents. Hiring's `Init` migration creates these native mappings directly. Opaque checkpoints,
working history and versioned visible transcript storage remain Gloaming-owned. Current graph
versions exclude older incompatible private conversations without a compatibility bridge.

The three Hiring editors use pinned TanStack Form for editable values and field touched state,
composed through shared Base UI `FormTextField`/`TextField`. TanStack Query retains transport and
700 ms autosave. Save acknowledgements update the saved baseline without replacing newer edits;
Apply/reload intentionally replace values. Incomplete drafts remain permitted, with complete
publication validation owned by the business transition. Collections retain TanStack Table.
