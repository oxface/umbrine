# Work intake and delivery

[Issue process](issue-process.md) says how an issue moves from a report to a merged change, what
each label means and who sets it. This page holds what is particular to `oxface/umbrine`.

GitHub Issues hold reports, reporter conversations and the work that is agreed or proposed, as
long as it can be public; the maintainer keeps the rest. On the maintainer's machine, an Orca
workspace holds the ownership and progress of one active change. The owning slice's docs hold
durable behavior and architecture decisions: link to them instead of copying a specification into
an issue. Reporting an issue needs neither Orca nor an agent.

## Assess intake

- **Report:** Check the [owning slice](../index.md#slices) and existing issues or pull requests,
  and verify the claim where possible. Keep reporter communication in the issue. This repository
  has no issue forms, so set the state and the category, `bug` or `enhancement`, yourself. Pull
  requests are delivery and review, not intake. The Dependency Dashboard issue belongs to Renovate and
  needs no state label.
- **Need for a change in Gloaming:** Umbrine consumes the Gloaming packages. Request the change in
  `oxface/gloaming` as
  [the issue process](issue-process.md#requests-from-a-consuming-application-to-a-library) says.
  The [Gloaming guide](../architecture/implementation/03-gloaming-adoption.md) covers the
  integration and package updates.
- **Research finding:** Report `ID · suggested decision`, the reason it matters, the evidence
  location, and any decision needed. Verify ownership and the gap against the owning specification
  and tests before proposing work. Scheduled research does not publish or start work; the
  maintainer picks what becomes an issue. Keep private evidence out of the issue.
- **Maintainer request:** Clarify unresolved choices and record settled decisions in the
  [domain docs' owning locations](domain.md).

## Briefs

Name the owning slice and link the specifications and ADRs the work relies on. Umbrine publishes
no packages, so for "breaks consumers" say what changes for its users.
[Before v1](../../AGENTS.md#scoped-coding-guidance), a brief asks for no data compatibility,
backfill or migration bridge unless the maintainer wants one.

Include agreed test seams when relevant. If the work needs splitting, propose independently
verifiable changes and name only prerequisites that genuinely block one.

## Run work

Use one workspace per reviewable change. Check for an existing workspace, branch or pull request
before starting a second one, re-read the live issue, and confirm that it is open, is not a parent
brief and has no open *blocked by* issue. Work that depends on an unmerged pull request waits for
the merge; do not stack pull requests. If work needs a decision or capability, say in its chat what
is blocking it.

## Review and deliver

Deliver in the [steps in AGENTS.md](../../AGENTS.md#delivery), with
[what differs in this repository](../../AGENTS.md#what-differs-in-this-repository). Review the exact
diff against the brief, the owning specifications and the repository standards. Record the verdict,
the checks that ran and any gaps. For security-sensitive changes, run a dedicated security diff
review on the exact candidate. The pull request says only whether it ran; findings go to the
maintainer in the chat, as the [issue process](issue-process.md#security) says.

Hand over the pull request as a [review package](owner-collaboration.md#review-package) and link
the source issue if there is one. A change is done when the maintainer has merged it.

The release pull request is not delivered this way. Marking it ready and merging it is the
maintainer's decision to [publish a release](../architecture/03-release-rehearsal.md#publish-a-numbered-release).

## Tool mappings

**GitHub:** Pass `--repo oxface/umbrine` to GitHub CLI commands. Read back changes to the public
issue or pull request after writing. Record a prerequisite with
`gh issue edit <number> --add-blocked-by <blocker>` and a part of a larger issue with
`gh issue edit <parent> --add-sub-issue <child>`. A failed dependency lookup is not proof of no
blockers.

**Orca:** The Workspace Board shows every active change by status. Set a workspace to In review
when it waits for the maintainer.
