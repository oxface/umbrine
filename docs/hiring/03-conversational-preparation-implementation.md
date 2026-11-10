# Conversational authoring and preparation

Organization/personal interview methods, conversational material guidance and source-grounded
candidate-specific discussion guides. [Interview-method rules](02-assessment.md#interview-method-and-personal-style)
own visibility and business behavior.

## Delivered behavior

**Interview methods** in Hiring settings has two independently autosaved instruction fields.
Organization method is readable with interview-content viewing permission and editable with
content maintenance permission. My interview method is scoped to the current signed-in author
and organization. There is no endpoint accepting another author's identity. Organization audit
retains the changed shared profile; personal audit records only its version, excluding private
instruction text. Settings use optimistic versions and the normal unsaved-change/error handling.

Single-question and batch authoring use the same existing content agent, now guided toward a
short opener, conditional deeper/simpler probes and an experience/scenario fallback where useful.
Substantive exercises retain their required deliverables. These are style preferences, not a
mandatory branching script or automatic score. Existing library records are not rewritten.

Preparation can retain **Discussion guide** and optional **Minutes planned for this use** on each
selection. The guide can connect the existing question to permitted reported work and explain
transitions, stopping points and omitted depth. Original material remains inspectable and is
unchanged. Shortening a known estimate requires a nonblank guide; semantic adequacy is reviewed
by the human and quality judge, not a keyword rule. Unknown library duration remains unknown
unless a use-specific estimate is explicitly supplied.

Saved checks use that estimate for selected scheduled time; eligible library inventory retains
its original estimates. Unused selected minutes represent possible follow-ups/transitions and
are not a warning by themselves. Missing criterion linkage, inadequate eligible inventory,
unknown durations and overruns remain distinct advisory checks. A criterion link or a duration
sum cannot prove adequate assessment depth. Backups remain substitutes outside scheduled time.

Manual saves, native proposals and audit snapshots retain both fields. Starting an interview
copies them into the retained session. The workspace shows the discussion guide, with the shared
question available in a collapsible panel; the use-specific estimate drives the topic budget.
Private notes, organizer timing and feedback visibility are unchanged. Explicit asked/skipped
markers remain a later improvement; navigation time does not establish that material was asked.

## Context and persistence

The current author's organization/personal method enters the server-created native input for
single-content, batch-content and preparation workflows. Other attendees' private instructions
are not retrieved. Explicit feedback overrides style defaults while source, authorization and
blueprint constraints remain mandatory. Applying a proposal does not publish the private method.
Settings changes affect a subsequent generation/refinement; they do not silently regenerate or
invalidate already saved business selections.

Existing native MAF graphs, Gloaming checkpoints, working history and visible transcript storage
continue to own execution and recovery. No extra orchestration or workflow adapter was added.
Content prompt is v8 (response schema unchanged); preparation prompt/schema and quality judge are
v2. Additive optional per-use fields preserve the native workflow identity. Content quality judge
is v6. The organization/personal profiles are relational tenant-owned tables; preparation/session
material rows gain scalar guide and nullable duration columns in migration
`20261110120542_ConversationalInterviewPreparation`. No legacy bridge or developer-data rewrite
is part of this increment.
