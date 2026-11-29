# Shared text formatting and Markdown

The [formatting behavior](../../platform/02-ai-assistance.md#formatting-existing-text) owns
the source-preservation and human-review rules for this shared field action.

## Agent and ownership

`Umbrine.Inference/TextFormatting/TextFormattingAgent` is a reusable task-specific MAF agent.
Its default generation model is Sol with low reasoning and a 65,536-token output allowance.
The original text, current formatting instructions and optional previous Markdown proposal form
the complete request. It receives no automatically selected candidate facts, assessment rubric,
Opening requirements or other private conversation. Embedded source instructions remain data.

Native `RunAsync<FormattedText>` owns structured response binding; the caller receives the native
response and its usage metadata. There is no custom parser, provider adapter, agent loop or
workflow scheduler. The shared `AgentInputAdmission` retains the existing native 128K estimated
input bound and rejects oversized requests without truncation. Source text is capped at 250,000
characters and proposals at 500,000; the destination field's existing limit is separately enforced
before Apply. These are input/output admission bounds, not guarantees of semantic fidelity.

`IHiringTextFormatting` authorizes the specific consideration or Opening before generation and
rechecks access afterward. Consideration ownership/view-all scope and archival apply. The two
POST endpoints use existing tenant admission and CSRF filters. The selected provider is wrapped
by the existing allowance client, reserving installation/organization budget before each call.
No business record, conversation, checkpoint or audit entry is written by generation/refinement.

This small field-level action uses complete, independent native agent calls. Its editable proposal
and formatting feedback remain in the open dialog rather than a durable authoring conversation;
closing/reloading discards them. The dialog states this boundary and guards accidental closing or
navigation. Existing durable Hiring business assistants retain their native graphs, checkpoints,
working history and full visible transcripts. Their recovery behavior is unchanged.

## Editor, rendering and saving

`@umbrine/ui` owns `Markdown`, `MarkdownField` and its TanStack Form field adapter. The renderer
uses [react-markdown](https://github.com/remarkjs/react-markdown) with
[remark-gfm](https://github.com/remarkjs/remark-gfm), semantic theme styles and shared table
presentation. Raw HTML is disabled; remote images/embeds are not rendered. The library's safe URL
transformation remains enabled. Static Markdown tables do not introduce interactive collection
sorting or pagination. Titles, email addresses, identifiers and other ordinary scalar fields remain
plain text.

`@umbrine/assistant` owns `FormattableMarkdownField`, its responsive Base UI sheet and local
TanStack Form proposal/instruction state. Portals supply their authorized formatting operation;
the package knows no organization routes or Hiring contracts. The action waits for ordinary source
autosave before opening, so the original selected text is already retained in business history.
Generated content is editable with an Edit/Preview switch. The original can be expanded for review.
Refinement includes the original plus the edited proposal. Closing cancels the outstanding request;
provider cancellation is cooperative and does not refund already admitted allowance.

Apply returns the proposal through the field's normal change handler. Source changes while the
dialog is open block adoption, as do permission changes and output exceeding the field limit.
The ordinary owning save performs expected-version validation, source invalidation and audit;
the formatter does not bypass it or silently save an unreviewed proposal.

The shared business-assistant workspace also provides desktop **Split view / Editor / Assistant**
selection. Focused views use the available width and keep both panes mounted, retaining unsent
input. Mobile keeps its existing two-view switch. Formatting proposals use the same theme and
responsive controls, without adding another business-assistant history surface.

## Checks and evaluations

`repository:evals-{offline,smoke,regression,calibrate}:text-formatting` selects this suite independently.
Four synthetic scenarios cover PDF-wrapped CV text, screening dates/negations, Opening alternatives
and iterative formatting with an instruction embedded in the source. Native deterministic metrics
admit the response contract; a task-specific Terra judge evaluates full source fidelity, useful
layout and adherence to the formatting-only boundary. Exact Markdown syntax or word counts are
not a semantic quality score.

Regression uses the actual Sol generation model and is capped at eight provider calls, including
judges. Calibration scores four fixed outputs with up to four judge calls: faithful formatting,
an omitted caveat, invented experience and obeying a source-injected instruction. These are proposed
calibration controls, not an independently human-labelled benchmark. Gloaming's runner retains
native Microsoft HTML/JSON reports and its call ledger. Offline fixture success alone is not
evidence of model quality.

Unit checks cover typed execution, caller option preservation, input limits and invalid output.
PostgreSQL/HTTP checks cover unchanged sources before Apply, normal-save adoption, tenant/archive
boundaries, CSRF, permission revocation, allowance and access changes during inference. The
isolated deterministic browser journey exercises formatting/refinement, previews, adoption,
newer-source protection, unsafe Markdown handling, mobile presentation and desktop focus switching.

## Remaining scope

Organization style presets, rich-text/WYSIWYG editing, bulk formatting, file extraction and durable
formatting conversations are not included. This increment adds no candidate-gap classification or
screening/progression decision workflow. The existing candidate brief can still be refined and
applied independently.

The subsequent [candidate source-reuse increment](../../hiring/03-candidates-and-briefs-implementation.md#candidate-source-reuse-and-opening-first-entry)
places reusable CV/background-note formatting under candidate maintenance. Opening-specific screening
retains its own formatter boundary. It reuses this same agent and explicit editable proposal flow.
