# Conversational authoring and preparation

The 10 November increment applies the agreed [method and preparation rules](02-assessment.md#interview-method-and-personal-style),
informed by the [worksheet comparison](03-interview-worksheet-review.md). It preserves the existing
library → Opening blueprint → candidate preparation → private interview evidence boundaries.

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

## Verification boundary

Policy checks cover scoped duration admission and spare-time semantics. PostgreSQL cases cover
settings permissions, author/organization isolation, independent versions, private audit payloads
and retained interview material. The isolated browser journey covers settings autosave, manual
adaptation and retained session behavior alongside the existing desktop/mobile interview flow.

Synthetic evaluation additions cover conversational candidate entry, explicit shortened use,
intentional spare time and a reusable question opener. Fixed positive/negative judge controls
cover fabricated candidate facts, leaked private instructions and dishonest scope claims.
Native Microsoft HTML/JSON reports and Gloaming call ledgers remain the evidence format.
Verification results and paid-call totals are recorded after execution; fixture validity alone
is not model-quality evidence. The private worksheet and developer candidate records are not
inputs to these new live evaluations.

### Completed model checks

The separately approved synthetic run used **22 of at most 24 provider calls**. Terra generated
on its production low-reasoning/32,768-output-token settings; Sol judged with low reasoning and
4,096 output tokens. Each case ran once, serially, with zero transport retries and a 900-second
request timeout. No worksheet, candidate or company content was sent.

| Native report set | Check | Calls | Result |
| --- | --- | --- | --- |
| `aa15028acb014886aaf5fc9224319c86` | Candidate-grounded conversational preparation | 4 | Admission and quality passed |
| `5e0fb62143f843c491022fdc229c131f` | Explicit three-minute scoped use | 4 | Admission and quality passed |
| `8aa1b0cb1d0e4602a4c378f908e32b3c` | Intentional spare selection time | 4 | Admission and quality passed |
| `60760cdda8004dfcae1efd5e891b9546` | Initial four fixed judge controls | 4 | Both negatives rejected; both intended positives also rejected |
| `bf30b8bc3c1b4bee9584110fd60a58cb` | Corrected four fixed judge controls | 4 | All expected verdicts matched |
| `892773226f154bd8a5313c6b28925e41` | Reusable conversational question | 2 | Contracts, timing, preservation and quality passed |

The intended-positive controls initially omitted a required inventory warning; one also stopped
before meaningful mechanism/testing probes. Their fixtures were corrected rather than weakening
the judge. Initial failures remain retained. The first multi-case command was refused at cost
admission before provider calls; individual runs then tracked actual usage against the same total.
This is focused model verification, not a complete paid suite or statistically established
calibration. Microsoft native HTML/JSON and Gloaming ledgers live under `.artifacts/evals/`.

The complete affected offline suites passed: eleven preparation and eight question cases, with
zero provider calls. Solution and Hiring portal builds, portal/E2E type checks, 272 unit cases,
18 frontend cases, three architecture cases and all 298 PostgreSQL integration cases passed.
The explicit checkpoint-fixture capture test was not selected; no integration case was skipped.

The complete isolated desktop/mobile Playwright journey passed in 2m21s, with no failed or
skipped browser cases. It verifies settings autosave/reload, the manual three-minute adaptation,
retained guide/budget, original-question access, shared clock control, private notes and the
no-repeated-save regression. Screenshots were visually inspected. The monitored 8 GiB/no-swap,
1000-task/two-CPU scope peaked at 5.53 GiB; VM-wide availability stayed above
8.30 GiB. No scope OOM, task refusal or pressure stop occurred;
native completion and inactive/successful scope state were checked.

Two earlier browser runs remain recorded as failures: an obsolete spare-time assertion and a
fixture-creation 400 before the journey began. The assertion now checks spare time separately
from the retained inventory warning. The sign-in helper now waits for the authenticated UI before
capturing its API token, avoiding competing first-session requests minting different antiforgery
cookies. The successful run completed all later steps; none was silently accepted from an
incomplete run. Temporary test resources were cleaned up, unrelated projects were preserved and
the developer database was not changed by these checks. New changes remain unstaged and the
owner's existing index is unchanged. Founder acceptance on existing local records remains pending.

For manual acceptance, set optional Interview methods, then generate/refine content and candidate
preparation. Review the concise opener, conditional probes, guide and proposed use-specific time
before Apply. Start a session from that saved preparation to inspect its retained guidance and
budget. Existing sessions retain their original snapshots; existing library content is edited
only through normal authoring/adoption.
