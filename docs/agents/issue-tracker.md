# GitHub issue tracker

Issues and specs live in GitHub Issues for `oxface/umbrine`. Use the GitHub CLI and pass
`--repo oxface/umbrine` to issue commands so they target this repository from any checkout.

## Issue operations

- Publish a spec or ticket with `gh issue create --title "..." --body-file <file> --repo oxface/umbrine`.
- Read a ticket with `gh issue view <number> --json number,title,body,labels,comments --repo oxface/umbrine`.
- List issues with `gh issue list --state open --repo oxface/umbrine`. Add `--label <label>` as needed.
- Apply or remove [triage labels](triage-labels.md) with `gh issue edit <number> --add-label <label>` or `--remove-label <label>`.
- Post the resolution with `gh issue comment <number> --body-file <file>`, then close it with `gh issue close <number>`.

## Parent issues and dependencies

- Attach a child with `gh issue edit <parent> --add-sub-issue <child> --repo oxface/umbrine`.
  On older CLI versions, use
  `gh api --method POST repos/oxface/umbrine/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>`.
- Add a blocker with `gh issue edit <child> --add-blocked-by <blocker> --repo oxface/umbrine`.
  On older CLI versions, use
  `gh api --method POST repos/oxface/umbrine/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`.
- Obtain a numeric database ID with `gh api repos/oxface/umbrine/issues/<number> --jq .id`.
  Count open blockers with
  `gh api repos/oxface/umbrine/issues/<child> --jq .issue_dependencies_summary.blocked_by`.
- If GitHub sub-issues or dependencies are unavailable, record the relationship with
  `Part of #<parent>` or `Blocked by: #<blocker>` at the top of the child issue body.

## Pull requests as a triage surface

**PRs as a request surface: no.**

GitHub shares issue and PR numbers. For a review referencing a bare number, check
`gh pr view <number> --repo oxface/umbrine`, then use `gh issue view` if the number is an issue.

## Wayfinding operations

- Store the map as a GitHub issue labeled `wayfinder:map`. Link its tickets as sub-issues and label
  them `wayfinder:research`, `wayfinder:prototype`, `wayfinder:grilling` or `wayfinder:task`.
- In map order, pick the first open child with zero open blockers and no assignee. Claim it with
  `gh issue edit <number> --add-assignee @me --repo oxface/umbrine` before starting work.
- Resolve the ticket with a comment and close it. Add a summary and a link to the map's decisions.
