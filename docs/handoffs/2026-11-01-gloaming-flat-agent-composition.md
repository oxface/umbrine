# Umbrine → Gloaming: iterative graph composition guidance

1 November 2026. Consumer feedback; no library implementation change is requested.

Umbrine's Criterion, Opening type and Opening assistants now share the same native Criterion
executor composition. Planners emit typed coverage decisions; shared drafting steps return
rubrics, which a graph step assembles before human review. Gloaming checkpoint/history/transcript
stores remain in use with the caller's transaction and selected-head checks.

The first implementation embedded the reusable graphs through MAF 1.26.0 `BindAsExecutor`, with
three nesting levels for planner → batch → criterion. During the existing restored-conversation
compaction test, the disposable database reached 991 MB and the seventh-turn assertion took more
than three minutes. This was total database size, not an isolated checkpoint-table measurement.

A follow-up isolated only one nesting level, with the flat Criterion batch bound as a child.
All 26 restored turns completed in about 23 seconds total for the two test cases, but the Opening
type's largest checkpoint reached 1,733,938 JSON characters and exceeded the small fixture's
524,288-character regression ceiling. This is materially better than three levels; it still
retains history independently of chat compaction. The consumer keeps flat composition for iterative authoring.

Pinned MAF `WorkflowHostExecutor` retains an internal `InMemoryCheckpointManager` and serializes
that manager into parent checkpoint state. Repeated nested execution therefore accumulates child
checkpoint histories inside parent histories. We replaced nesting with reusable executor groups
that add native edges to one owning `WorkflowBuilder`. There is one native execution/checkpoint
manager, while sessions, typed graph state and native human ports retain their usual handling.

Suggested guidance: demonstrate flat executor composition for shared steps in iterative graphs;
explain that reusing an agent factory, reusing graph steps and nesting an entire workflow are
separate decisions. Avoid recommending nesting solely for code reuse. Native sub-workflows can
still be useful; checkpoint storage/retention deserves a representative long-running test.
Do not prune or reinterpret opaque native JSON in a generic persistence package to hide this.

The [consumer composition record](../hiring/03-authoring-composition.md) owns current details and
verification. No external team message has been sent.

Direct EF mapping also works without consumer `*Data` mirrors. EF 10 rejects public
`IReadOnlyList<T>` complex collections despite a mutable backing field. Umbrine maps the private
`List<T>` field directly and ignores only the read-only collection view; `HasJsonPropertyName`
preserves its wire/storage name. Proposals and catalogues themselves are mapped directly. Both
save-path guards pass nested-change tests with the retained Gloaming packages. No package change
or opaque-payload interpretation is needed for this pattern.
