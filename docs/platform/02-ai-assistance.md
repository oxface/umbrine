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

## Conversation visibility

Saved AI drafting conversations are private to their author by default. Permission to read the resulting business record does not itself grant access to its author's drafting dialogue. Submitted or published content follows the owning feature's ordinary readership and assessment-release rules; the saved conversation retains its separate visibility.

Source permissions and assessment-stage boundaries still apply to saved dialogue and its use as context. Explicit conversation sharing and retention require focused design.

## Feature context and decisions

AI can help draft roadmaps, organize evidence, prepare consolidation, identify conflicting feedback and propose CV updates. Growth also requires [completion-claim review assistance](../growth/02-development.md#ai-assistance) for the first release. Assessment, conflict resolution and approval remain human decisions. Consolidation drafts should refer to their contributing feedback. Changed inputs need to be reflected before the result is approved.

Each AI feature defines its source context. Users should be able to inspect it and remove optional material within their permissions. Umbrine controls models, reasoning settings and main system prompts; abstract speed/quality modes are a possible later option. Assessment policy belongs to the organization, with department overrides only if justified. Personal presentation preferences must preserve the underlying conclusions.

Assessor-facing assistance follows the [independent contribution visibility rules](02-shared-conventions.md#independent-assessment-contributions). Contributions hidden from that assessor under the workflow's collection/stage boundary are excluded from its context and derived suggestions. Available prior-stage contributions remain subject to source permissions. Assistance during Growth consolidation or Hiring approver review follows the applicable stage and source permissions as well.

Captured evidence, model suggestions and human judgment remain distinguishable. Generated proposals require explicit human adoption; manual authoring must remain useful when inference is unavailable. Hiring AI does not automatically advance or decline candidates, and performance review business approval remains a human decision.

## Privacy and funding

Context minimization and harness-level pseudonymization are proposed privacy measures, not guarantees of anonymity. [Inference design](../architecture/03-inference-and-data.md#pseudonymization) owns evaluation of aliasing, restoration and retained mappings. Source permissions apply before context selection and also cover derived/extracted text.

[Inference allowance](02-organizations-and-access.md#independent-capability-controls) is explicitly approved through Operator and remains independent of capability activation, commercial entitlement and demo status. [Technical inference controls](../architecture/03-inference-and-data.md#funded-inference) must address concurrent spending and installation ceilings.

## Open questions

Explicit conversation sharing and retention, recovery of earlier generated drafts and the detailed presentation of replacement scope require focused design. Author-private conversation visibility is agreed.

Each feature needs concrete eligible sources, required/optional inputs, provenance and changed-input handling. Organization policy overrides require a demonstrated need. Speed/quality modes, broad assistants, direct multimodal inference and pseudonymization implementation remain undecided or deferred.
