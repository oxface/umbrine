# Documentation guidance

Start at [index.md](index.md) when reading or editing documentation. Select the relevant slice and level there; read its local index for ownership, dependencies and open questions.

## Editing

- Keep purpose, audiences, scope and main journeys in `01-` documents; business behavior/rules in `02-`; implementation mechanisms and technical evidence in `03-`.
- Keep shared vocabulary in [domain.md](domain.md), context terms in the linked local glossaries, and meanings free of implementation details.
- Give each rule one authoritative home. Summaries link to that home; presentation in an application does not transfer module ownership.
- Preserve the distinction between agreed direction, working proposals, candidates, deferred scope and dated external/implementation evidence. Check the selected source revision before treating an earlier inspection as a current guarantee.
- Record consequential trade-offs in the owning slice's `adr/`, with independent four-digit numbering. Link each ADR from the slice index. Mark reconstructed rationale as inferred when it is not documented; retain unknown reasoning as an open question.
- Update the shared/local indexes when moving or adding documents. Keep open questions in their owning documents and update [coverage.md](coverage.md) with links rather than duplicate question lists.

## Retention

Keep current specifications, accepted future scope, setup/API references and ADRs. Remove completed
handoffs, temporary plans and execution diaries after moving any unique durable rule to its owner.
Do not replace them with another dated cleanup or status report.

## Verification

After restructuring, verify that every source decision, unique constraint, unresolved question and useful evidence reference has a destination or an explicit supersession. Check local links/anchors and the level/ownership boundaries. Keep the user's staged review snapshot unchanged; documentation edits stay unstaged unless staging is explicitly requested.
