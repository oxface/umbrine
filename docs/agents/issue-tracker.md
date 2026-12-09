# Work intake and delivery

GitHub Issues in `oxface/umbrine` hold reports, reporter conversations and resolution links.
The work board holds agreed scope, ownership, dependencies and delivery progress. The owning
repository docs hold durable behavior and architecture decisions. Link between them rather than
mirroring the issue inbox or duplicating a spec in a card.

## Assess intake

- For a report, read the conversation, check the owning slice and look for duplicates. Return a
  disposition, a question or a scoped brief. Keep reporter communication on the issue.
- For a research finding, use its stable ID and confirm ownership and evidence before admitting work.
  Keep private evidence in the approved project location.
- For an internal change, go directly to a scoped brief when the ask is clear. Use a separate spec,
  ticket breakdown or Wayfinding map only when it helps resolve or coordinate decisions.

Intake and triage labels do not authorize implementation or publishing. PRs are for delivery
and review, not intake.

## Scope, hand off and close

1. Record the problem, non-goals, acceptance checks, owning docs and real prerequisites once. Link the
   GitHub issue if there is one. Review the brief before assigning or decomposing it for execution.
2. For authorized PR delivery, commit only the task changes on a topic branch and hand back a draft
   PR as a [review package](owner-collaboration.md#review-package). The maintainer marks it ready
   and merges. Verify the GitHub Actions check `Repository integrity` on the PR's current head;
   verify the merge separately in GitHub.
3. Post the verified resolution on the originating issue and close it when authorized.

### Hermes mapping

- Use board `umbrine` and project `umbrine`. Use Manual Triage for intake, Ready with an assignee
  for approved single-card work, and Todo for real dependencies. Decompose an approved brief only
  when it needs splitting: generated assigned children can become runnable immediately.
- At creation, set `completion_contract: oxface/umbrine` for each PR-delivery card. For a card already
  bound to a particular PR, use the exact PR URL. Use `local-only` for intake or intentionally local
  work, not to bypass validation. Verify the persisted contract and the worker's worktree base
  before dispatch. Check each child separately; it may not inherit its parent's contract.
- Hand back the draft URL and head without marking the card Done or polling for promotion. Supply
  the URL as `metadata.published_pr` at completion. The contract needs repository-required checks
  on the current PR head; it does not mark a PR ready, authorize publishing or perform the merge.

## GitHub operations

Use `--repo oxface/umbrine` from any checkout. Apply [triage labels](triage-labels.md) as needed.

- Read: `gh issue view <number> --json number,title,body,labels,comments --repo oxface/umbrine`.
- List: `gh issue list --state open --repo oxface/umbrine`; add `--label <label>` as needed.
- Publish an approved issue: `gh issue create --title "..." --body-file <file> --repo oxface/umbrine`.
- Label: `gh issue edit <number> --add-label <label> --repo oxface/umbrine`; use `--remove-label`
  to remove it.
- Resolve: `gh issue comment <number> --body-file <file> --repo oxface/umbrine`, then
  `gh issue close <number> --repo oxface/umbrine`.
- For a bare number, resolve whether it is a PR with `gh pr view <number> --repo oxface/umbrine`
  before using `gh issue view <number> --repo oxface/umbrine`.

### Optional planning and GitHub dependencies

Use `gh issue edit <parent> --add-sub-issue <child> --repo oxface/umbrine` for hierarchy and
`gh issue edit <child> --add-blocked-by <blocker> --repo oxface/umbrine` for real prerequisites.
When unavailable, record `Part of #<parent>` or `Blocked by: #<blocker>` in the child body.

When using Wayfinding, link the decision tickets as sub-issues and record each resolved decision on
its map. Use existing `wayfinder:*` labels if available; ask the maintainer before creating labels.
