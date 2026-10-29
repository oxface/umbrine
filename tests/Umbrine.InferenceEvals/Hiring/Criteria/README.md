# Criterion evaluation data

`cases.json` contains single-criterion authoring and refinement scenarios. The same native
agent and deterministic/domain-judge evaluators run against them; offline mode evaluates the
saved fixtures without making provider calls. Offline success is not a model-quality result.

Select case IDs with `Evaluation:Case=id1,id2`, or select a set with `Evaluation:Tags=tag1,tag2`
(all tags must match). Cases declare `authoring`/`refinement` and relevant feature tags such as
`preservation`, `partial-scope`, `alternative-scale`, `robustness` and `source-notes`.
For example, `pnpm evals:offline --Evaluation:Tags=source-notes` checks the two PDF-derived
fixtures. Hosted live commands use `--environment Evaluation__Tags=source-notes` instead.

Two synthetic cases adapt problems observed in the founder-supplied .NET and Fullstack/AI PDFs:

| Case | Source observation | Intended behavior |
| --- | --- | --- |
| `source-duplicate-code-quality` | Fullstack repeats None at Basic | Propose a distinct Basic description when explicitly asked; preserve other supplied descriptions and the universal scale. |
| `source-combined-tools-process` | Fullstack combines subjects that .NET separates and supplies an averaging note | Honor the author's combined assessment scope without adopting a source-specific calculation or deriving targets from the Opening title. |

These are rewritten examples, not embedded copies or whole-document import tests. The rubric
quality judge assesses meaning/progression and edit scope. The deterministic evaluator checks
shape and the declared protected fields; it does not establish semantic preservation by itself.
The existing calibration examples include duplicate levels and seniority leakage as negative
controls, but the labels remain proposed controls rather than human-approved gold data.

Cross-criterion matching, reuse versus revision, Opening type associations, file extraction and
bulk reconciliation belong to later flows and are not covered by this single-criterion suite.
The two source-derived cases were added after the recorded live runs in the implementation
guide; they require a targeted live run before claiming provider quality coverage.
