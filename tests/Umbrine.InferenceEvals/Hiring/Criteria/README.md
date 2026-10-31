# Criterion evaluation data

`cases.json` contains single-criterion authoring and refinement scenarios. The same native
agent and deterministic/domain-judge evaluators run against them; offline mode evaluates the
saved fixtures without making provider calls. Offline success is not a model-quality result.
`RubricSourceExamples` adds the shared `source-detail` case used by this suite and Opening types:
synthetic lower levels plus the founder's detailed architecture Expert example. The complete
composed dataset is hashed, including these shared fixtures.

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
Source-fidelity calibration additionally compares preserved detail, an unsolicited compressed
summary and the same summary when explicitly requested. Quality is judged semantically rather
than through required words or exact copying.

`extend-existing` starts with the founder's shortened Expert description and supplies the original
full paragraph as feedback, without an explicit repair instruction. It checks that the detailed
expectations return while the criterion identity, description and level structure remain intact.
`extended-existing-detail` and `ignored-extension-detail` calibrate the positive result and the
buggy unchanged summary. For a focused live check:

```bash
pnpm evals:smoke --environment Evaluation__Case=extend-existing
pnpm evals:calibrate --environment Evaluation__Case=extended-existing-detail,ignored-extension-detail --environment Evaluation__MaxCalls=2
```

The Opening type suite separately covers `published-extension`, `pending-extension` and
`covered-source`: new draft revision, in-place extension of the observed pending draft, and
plain reuse of already complete content. `obsolete-pending-handoff` is a negative judge control:
a compatible extension must include the full proposed update rather than defer editing. Its judge controls include `false-full-match`, which
must reject plain reuse of the shortened pending draft without acknowledging missing detail.

Cross-criterion matching, reuse versus revision and Opening type associations are covered by the
separate Opening type suite. File extraction and whole-document import are not covered here.
The two source-derived cases were added after the recorded live runs in the implementation
guide; they require a targeted live run before claiming provider quality coverage.
