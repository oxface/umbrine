# Interview content timing and technology context

Estimated active interview time and descriptive technology context on reusable content and
criterion-level interviewer qualifications. These are planning aids, not automatic proficiency judgments.

## Authoring and qualification context

Questions and practical exercises have nullable positive integer `EstimatedMinutes` (1–1440).
Null means unknown; duration measures active interview work, not elapsed take-home time. It
participates in autosave, publication snapshots, revision copying, proposal previews and audit.
Publishing an otherwise complete item does not require inventing a time estimate.

`TechnologyContext` is optional multiline text (up to 8,000 characters), on both interview content
and individual criterion qualifications. For example, Backend Engineering through Strong can
carry "Node.js; not Python/Java/.NET", while Cloud Engineering can describe Kubernetes (k8s).
These are ordinary editable notes for humans and later assistant suggestions, not controlled tags,
criterion proficiency or deterministic suitability rules. Missing context means unspecified.
Profile-wide technology/specialism notes remain available; criterion-specific context appears
beside the qualification in the registry, Opening pool and audit snapshots. Search includes it.

Technology context is descriptive text, without an organization technology catalogue, ID-based
matching, alias administration, inferred framework equivalence or Growth/Projects integration.
Future modules may contribute experience/proficiency evidence without conflating those claims
with Hiring assessment qualification.

## Persistence and missing metadata

Content text, qualifications and personal exclusions now use [relational storage](03-relational-business-state.md).
Duration and technology context remain nullable columns. Versioned conversation and batch proposals
retain typed JSON documents. Database regressions verify null optional metadata, round trips
and unchanged qualification fingerprints. The current model follows the
[pre-v1 migration lifecycle](../architecture/03-coding-conventions.md#migration-lifecycle).

Descriptive context changes do not change the asserted rubric qualification. Saving context or
unrelated notes therefore retains an unchanged historical fingerprint and does not accidentally
reconfirm a changed rubric. Authority, optimistic checks and attributable audit stay with the
existing content/interviewer services; no extra technology permissions or service remain.

## Native assistance

Single-item drafting receives the current item's context. Bulk drafting accepts optional context
alongside its rubric/kind/count/Background notes. Both use the existing native MAF agent/review
composition. The agent interprets context and explicit limits, proposes content and realistic
timing, and preserves unrelated fields during narrow edits. Apply alone writes business drafts.
There is no fixed-ID admission or string-equivalence rule for technology suitability. Criterion
reference admission, level guidance, exclusions and permissions remain enforced.

Current prompt version is `interview-content-v8`, response schema v5, individual graph v5 and batch
graph v3. Older pending native graphs require a new conversation. Before 1.0 there is no
compatibility promise for data stored by earlier versions. Gloaming owns checkpoint/working-history/
transcript persistence; no additional orchestration is introduced.

## Scope-sensitive timing

Both single-item and batch drafting infer each estimate from reading, the ordinary answer or
discussion, and likely follow-ups. Exercises include implementation/testing work. Optional probe
banks, all rubric levels and the entire section budget must not inflate an individual estimate.
Rough prompt anchors range from 1–3 minutes for a brief distinction/example to 10–20 for substantial
design/debugging, with exercises often needing 15–45. These are guidance, not product limits.
Comparable questions can have equal estimates; artificial variation is not a quality requirement.

New synthetic cases contrast a brief HTTP status distinction (accepted benchmark range 1–4 minutes)
with a concurrent retry/recovery discussion (8–20), and cover timing-only refinement and preservation
of manually set or unknown estimates. The quality judge is `interview-content-quality-v5`; thirteen
single-item and eight batch calibration controls include overestimated brief questions, flat-twelve
batches, reasonable contrasting estimates and an explicit human estimate that must remain unchanged.
The focused paid commands are `pnpm exec nx run repository:evals-regression:interview-content-timing` and
`pnpm exec nx run repository:evals-regression:interview-content-batches-timing` (up to four provider calls each, requiring authorization).
These are synthetic expectations, not measured real-interview calibration.

This compatible prompt change keeps native workflow/session identities and the response schema.
It does not rewrite saved questions or pending proposals. For an existing proposal, request
"Re-estimate each item's active interview minutes from its scope; keep all content unchanged"
and review before Apply. Unrelated edits continue to preserve the current estimate, including null.
