# Objective drafting and coverage assistance

Growth owns objective assistance through `IMyObjectiveAssistance`,
`IAssignedObjectiveAssistance` and `ISharedObjectiveAssistance`. Manual planning, submission
and human assessment remain available without inference. The scope follows
[development assistance](02-development.md#ai-assistance); full PPR and Personnel level
confirmation remain separate workflows.

## Sources and privacy

The employee can draft/refine an objective using its saved fields, exact published requirements,
selected target profile and provisional starting levels. Only explicitly selected proposal fields
are adopted. Progress and evidence are never generated or replaced by objective proposals.

Completion assistance analyzes the retained agreement, saved completion description and selected
saved progress entries. It can prepare a description or check each applicable requirement for
written support, gaps, contradictions and insufficient information. Verification questions help a
person assess the work; **written support never verifies that the work happened**.

The designated independent approver has a separate private conversation. It receives the exact
immutable submitted claim and agreement, their published requirements and eligible earlier human
findings. Later unsent employee descriptions or changed current notes are excluded. A suggested
comment can populate the ordinary local decision draft. Findings and acceptance/return still need
an explicit human decision through the existing review operations.

Conversations, instructions and unapplied proposals are private to the current author account and
its retained Personnel link. Every read, turn, refinement and Apply rechecks live ownership or
objective designation/capability. Whole-roadmap readers receive only reports explicitly attached
to the objective, never conversations or unapplied suggested descriptions/reviewer comments. Attached reports retain their analyzed description, notes,
evidence, exact requirement descriptions, attribution and execution provenance. URLs remain
unfetched references. No historical HR assessment record enters a specialist's context.

## Execution and adoption

Microsoft Agent Framework owns native agent execution, typed review/refinement requests, working
history and checkpoints. Growth owns source admission, structured proposals, reference/citation
validation and adoption. Gloaming stores append-only checkpoints, history snapshots and visible
transcripts in the Growth schema. The shared provider and organization allowance remain the only
provider/funding mechanism.

Private conversation writes use a tenant/author-qualified NOWAIT row lock. Provider calls hold no
roadmap or objective row locks. Apply acquires the existing roadmap/objective lock order,
reauthorizes, and compares a fingerprint of the operation's current dependencies. It restores the
native pending request with a client that cannot invoke inference. Selected objective edits,
ordinary completion drafts, optional advisory attachment, private conversation completion and
audit commit atomically. It never requests agreement, submits a claim, creates a human finding or
accepts work. A failed provider turn rolls back its checkpoint/history/proposal changes.

A changed dependency makes a draft check outdated and prevents Apply. Refinement deliberately
captures current saved sources. Submitted-claim checks exclude mutable employee drafts and notes;
a new submission or responsibility change requires a fresh check. Retained reports keep their
original source meaning. Closed roadmaps and accepted/cancelled objectives retain readable reports
but cannot receive new assistant mutations or attachments.

The shared native graph composition retains Hiring's concrete persisted executor types, DTOs,
identities, ports and state keys. Sharing history policy and graph wiring must not invalidate
Hiring's retained checkpoint fixtures.

## Portal and verification

Assist opens within the existing objective overlay. Completion preparation and the specialist
review form offer Check coverage beside the ordinary work. The shared assistant panel retains
private dialogue, proposal history and unsent instructions. Proposals show selectable fields and
an independent Attach coverage option. Applied reports show analyzed sources and outdated state.
Unsaved or failed business edits block execution/adoption until resolved; applying freezes the
relevant form without replacing concurrent manual edits.

`GrowthObjectiveReviewTests.Assistance` covers native resumption, selective adoption, source
changes, specialist privacy, immutable submissions, provider-turn concurrency and exhausted
allowance. Native unit checks cover reference/citation admission and cumulative rubric expansion.
The `growth-objective-assistance` Microsoft evaluation suite includes theory versus practice,
protected draft fields, embedded instructions and unfetched URLs, with a negative judge
calibration control. Run deterministic checks with `pnpm evals:objectives:offline`.
Live semantic grading is separate and requires an explicit bounded provider run; offline fixtures
do not establish model quality. Browser acceptance remains pending.
