# AI assistance and human authority

## Product role

AI assistance is a core product capability required for the first deployed release, including the first usable Hiring and Growth workflows. Workflow design assumes most users will use AI, at least to prepare drafts. Assisted preparation belongs in the design of relevant business journeys from the outset. The [release scope](../release-scope.md#required-ai-workflows) records the required workflows, including Hiring interview preparation and assessment drafting, and their completion-review status.

## One authoring workflow

Each feature with AI assistance has one authoring workflow. Users can enter the complete content manually, ask AI for a draft, or combine manual edits with AI assistance on the same business content. They can refine proposals through further prompts, notes and feedback before explicitly applying the selected proposal to their editable draft.

Manual authoring is a complete path, including when inference is available. Generation and refinement are optional actions within authoring. A proposal's arrival does not apply it or replace the user's edits automatically.

After preparing the content, users follow the owning feature's normal submission, publication or approval process, regardless of how the content was drafted. Applying a proposal and making that business decision are separate actions; this model does not introduce an additional AI-specific approver. The [release scope](../release-scope.md#required-ai-workflows) selects which features require AI assistance.

## Structured drafting

AI drafting covers structured business records and their related items as well as text. For example, an employee's development gaps can supply context for an editable roadmap draft containing objectives, suggested activities and evidence expectations. [Release scope](../release-scope.md#required-ai-workflows) records the required drafting and review-assistance workflows. Additional AI use cases require separate scope decisions.

Users review and edit the prepared content, then explicitly submit it through the owning feature's normal process. The [shared draft rules](02-shared-conventions.md#drafts-and-validation) apply, including incomplete content, transition-time validation and the separation between saving a draft and submitting it. Each feature retains its business rules and permissions.

## Iterative drafting and refinement

Drafting supports a conversational cycle: request a draft, inspect it, explain what is wrong or clarify a changed intention, and request a revised or regenerated draft. Repeat the cycle as needed, using the current draft and the user's feedback. For example, after seeing a proposed roadmap, the employee can say that they want to focus on different work and ask for a regenerated proposal.

Refinement can target selected parts, preserving user edits outside that scope. Users can also request regeneration of the whole draft. Generated changes remain proposals for review and human adoption through the owning feature's normal draft and business-transition rules.

Users can leave an unfinished drafting conversation and resume it on a later visit alongside the saved draft and earlier feedback. Continuing the conversation uses the current draft and remains subject to the workflow's source permissions and assessment-visibility rules.

## Saved authoring context

The first authoring flow accepts pasted notes into an editable **Context** field alongside the
business draft. Users can write and edit that context manually or ask AI to
organize it for review and application. Preserve the original notes through edit history when
adopting a cleaned-up version; formatting must not silently discard qualifications or invent
requirements. A second always-visible copy of the same notes is not required.

Context is saved with its owning record and follows its defined readership. It is distinct from
the author's private chat, which is not automatically copied into a shared field. Business
history must retain adopted context changes without exposing private conversation content.
Context follows the owning feature's draft, revision and publication rules.

### Formatting existing text

An explicit **Format with AI** action can organize saved text as readable Markdown. It preserves
facts, wording, qualifications, dates, numbers, examples, links and source language; formatting
does not request summarization or new business content. Users can refine or manually edit the
proposal, preview it and explicitly Apply it to the owning field. The owning form's ordinary
save, authorization, audit and dependent-source rules still apply. Generation never silently
rewrites source material while preparing a brief or another business draft.

The initial action is available for consideration CV text and screening notes, plus Opening
description and Background notes. Edit/Preview remains usable without inference. Formatting
preferences can be supplied for the current request; organization-wide formatting presets remain
later work. The [implementation record](../architecture/implementation/03-text-formatting.md)
describes the shared agent, rendering and deliberately transient field-level proposal.

Each drafting feature selects the structured records and permitted context it needs. For
example, question authoring can use a criterion/rubric and its context; plan authoring can use
the selected Opening type revision, Opening-specific requirements and their context. Approved
definitions and explicit targets remain authoritative; background notes do not silently amend
them. Track the actual selected input versions so changed inputs can mark dependent proposals
stale and support regeneration without replacing human edits or historical results.

Attachments and extracted text remain optional sources under the [source contract](02-data-and-content.md#inference-sources).
They can later feed the same context/authoring flow; they do not require a separate file-first
business process. The first [Hiring criterion implementation](../hiring/03-criterion-authoring-implementation.md)
now persists editable Context and its history; broader authoring operations remain subsequent work.

### Context edits, feedback and restarts

On 29 October 2026 the founder confirmed that refinement produces an editable proposal without
changing saved Context; Context changes require an explicit edit. The detailed lifecycle below
remains a working proposal. Keep the saved Context, the current editable business draft and the
instruction for this generation distinguishable. Conversation history
helps interpret a refinement; it does not supersede the current saved content or permissions.

- **Edit Context** changes the saved background explicitly. Users can append new notes, replace
  text themselves, or request a reconciled version that removes contradictions and duplication.
  An AI reconciliation is a proposal to inspect and apply; it does not silently append or rewrite
  the saved field. Adopted versions remain in business edit history.
- **Refine** uses the latest context and current draft, the requested scope and the author's
  continuing conversation. Feedback is a turn instruction by default. A lasting change can also
  be proposed as a separate Context edit, with explicit adoption. Asking for a shorter paragraph
  need not become permanent background for later generators.
- **Start a fresh conversation** uses the latest saved Context, current draft and selected
  permitted sources without depending on old chat. It does not clear the draft or revert to
  the first notes. Revisions of published content begin in the owning feature's editable draft.

The editor can present Context changes and draft changes together and apply the reviewed
selection in one action. Distinguishing their scope does not require another approval stage.

For example, Context initially says “target .NET 8.” After inspecting a proposal, the author
requests “use .NET 10 and preserve the description I just edited.” That instruction governs this
proposal. The assistant should also offer a reconciled Context changing the target to .NET 10;
adopting that edit makes it available to later question/plan generators. Keep the original .NET 8
notes in edit history rather than appending contradictory requirements to every prompt. If the
author declines the Context update, show that the request is a one-turn override and that future
fresh generations still use the saved .NET 8 background.

Capture the input versions used for each proposal. If the draft, Context or selected source
changes during generation, mark the proposal stale and require a reviewed reconciliation or
regeneration before application. Applying a proposal never silently overwrites intervening
human edits. A full regeneration may propose broader changes, but still requires explicit
adoption. Saving a draft or Context does not publish either one.

The first [Hiring implementation](../hiring/03-criterion-authoring-implementation.md) delivers
saved Context, private conversation resumption, scoped proposals and stale-application checks.
AI Context reconciliation and broader source selection remain subsequent work. The native
session/checkpoint foundation owns continuity; business versions and explicit application
remain the owning feature's responsibility.

## Conversation visibility

Saved AI drafting conversations are private to their author by default. Permission to read the resulting business record does not itself grant access to its author's drafting dialogue. Submitted or published content follows the owning feature's ordinary readership and assessment-release rules; the saved conversation retains its separate visibility.

Source permissions and assessment-stage boundaries still apply to saved dialogue and its use as context. Explicit conversation sharing requires focused design. v1 retains saved conversations indefinitely; an operator purge is future work designed together with Hiring candidate erasure ([persistence](../architecture/implementation/03-agent-persistence-implementation.md#retention-and-erasure)).

## Feature context and decisions

AI can help draft roadmaps, organize evidence, prepare consolidation, identify conflicting feedback and propose CV updates. Growth also requires [completion-claim review assistance](../growth/02-development.md#ai-assistance) for the first release. Assessment, conflict resolution and approval remain human decisions. Consolidation drafts should refer to their contributing feedback. Changed inputs need to be reflected before the result is approved.

Each AI feature defines its source context. Users should be able to inspect it and remove optional material within their permissions. Umbrine controls models, reasoning settings and main system prompts; abstract speed/quality modes are a possible later option. Assessment policy belongs to the organization, with department overrides only if justified. Personal presentation preferences must preserve the underlying conclusions.

Assessor-facing assistance follows the [independent contribution visibility rules](02-shared-conventions.md#independent-assessment-contributions). Contributions hidden from that assessor under the workflow's collection/stage boundary are excluded from its context and derived suggestions. Available prior-stage contributions remain subject to source permissions. Assistance during Growth consolidation or Hiring approver review follows the applicable stage and source permissions as well.

Captured evidence, model suggestions and human judgment remain distinguishable. Generated proposals require explicit human adoption; manual authoring must remain useful when inference is unavailable. Hiring AI does not automatically advance or decline candidates, and performance review business approval remains a human decision.

## Privacy and funding

Context minimization and harness-level pseudonymization are proposed privacy measures, not guarantees of anonymity. [Inference design](../architecture/03-inference-and-data.md#pseudonymization) owns evaluation of aliasing, restoration and retained mappings. Source permissions apply before context selection and also cover derived/extracted text.

[Inference allowance](02-organizations-and-access.md#independent-capability-controls) is explicitly approved through Operator and remains independent of capability activation, commercial entitlement and demo status. [Technical inference controls](../architecture/03-inference-and-data.md#funded-inference) must address concurrent spending and installation ceilings.

## Open questions

Explicit conversation sharing, recovery of earlier generated drafts and the detailed presentation of replacement scope require focused design. Author-private conversation visibility is agreed; conversation retention and purge are settled for v1 [above](#conversation-visibility).

Each feature needs concrete eligible sources, required/optional inputs, provenance and changed-input handling. Organization policy overrides require a demonstrated need. Speed/quality modes, broad assistants, direct multimodal inference and pseudonymization implementation remain undecided or deferred.
