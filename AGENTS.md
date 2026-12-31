# Working in Umbrine

For product behavior, ownership or documentation edits, start at [docs/index.md](docs/index.md)
and read the owning slice. For implementation/setup commands, use
[the foundation guide](docs/architecture/implementation/03-foundation-implementation.md).

For AI agents, tools, context/history, workflow graphs, human input, checkpoints or evaluations,
use Microsoft Agent Framework and Microsoft's evaluation libraries. Read
[the inference guide](docs/architecture/implementation/03-inference-evals-implementation.md) and its linked
[API reference](docs/architecture/implementation/03-agent-framework-api.md) before changing those paths.

## Readability and ownership

- Group related declarations and statements; separate completed logical steps with a blank line.
  In C#, follow IDE2003 after completed control blocks. Keep `else`, `catch` and `finally`
  attached to their preceding block. Add spacing between setup, validation, persistence and
  result construction when it helps expose the flow, even where no analyzer applies.
- Keep frontend entrypoints to composition. Put views, data hooks and transport clients in
  their owning files. The shared app-shell package owns customer-shell presentation and its
  common session/organization-selection lifecycle. Feature account state, route definitions,
  transport and business behavior stay with the application.
- Prefer shared shadcn components built on Base UI, Tailwind and semantic theme tokens.
  Use TanStack Table for interactive collections and TanStack Form for business-form state
  and validation where appropriate; follow the [frontend composition rules](docs/architecture/03-coding-conventions.md#frontend-behavior).
- Modules own migrations and module-specific provisioning. Hosts explicitly compose selected
  setup operations and own infrastructure configuration. Prefer framework facilities for
  generic HTTP/security utilities before adding project utility wrappers.

## Scoped coding guidance

For backend C# changes, read [src/AGENTS.md](src/AGENTS.md). For portal UI/hooks/routes, read
[apps/AGENTS.md](apps/AGENTS.md); for shared React/UI packages, read
[packages/AGENTS.md](packages/AGENTS.md). The [coding conventions](docs/architecture/03-coding-conventions.md)
own naming, interface/documentation scope, endpoint composition and frontend behavior examples.

Before v1, local and test data is disposable. Design for the current model; omit legacy data
compatibility, backfills and migration bridges unless explicitly requested. Preserve developer
data during routine work unless its deletion is authorized.

## Verification and review

Name new C# tests `Unit_Behavior_ExpectedResult`. Give new C# enums explicit values starting at 1.

Use the Git index as the user's review ledger. Preserve already staged hunks; assess new agent
changes separately, including later edits to a reviewed file. Apply the staging policy below
without waiting for another staging request. Staging is not authorization to commit or push.

### Review staging policy

The Git index as a review ledger and this policy are for local, uncommitted work; they do not apply
to a change delivered as a pull request, where the agent commits all of it.

- Stage documentation immediately, including these instructions. Stage project/package manifests,
  dependency locks, generated code and index files that only re-export symbols.
- Stage routine code that follows an established repository pattern: commands, queries/filters,
  aggregates, straightforward queries/mutations, and UI composed from existing components.
  Stage test fixes/extensions that use existing test patterns. New test patterns stay unstaged.
- Keep complex components/hooks, new abstractions and uncertain changes unstaged. Keep agent/AI
  code unstaged. Engine, ruleset abstractions and ruleset code stay unstaged until their patterns
  are explicitly accepted as established.
- Verified mechanical moves can be staged with their matching deletions when only paths/imports
  change; agent/AI changes still stay unstaged. Keep substantive changes to moved files available
  for review. Never stage a deletion alone when its replacement is being withheld for review.
- When unsure, leave the change unstaged. Do not unstage the user's reviewed work to impose this
  classification. Report the remaining review areas and any mixed staged/unstaged files. The
  complete working tree can pass checks while the review ledger is not independently buildable;
  inspect the actual staged snapshot before an authorized commit.

Serialize resource-heavy verification on a shared machine: run solution builds, Roslyn formatting,
integration suites and Aspire-hosted E2E/evals one at a time. Finish compilation before starting
hosted tests; use `-m:1` for builds and `--no-build` for tests after the matching build. Follow
[shared-machine resource guidance](orchestration/README.md#shared-machine-verification-resources) for pressure
checks and attribution. Preserve unrelated projects and the user's running developer host.

Run `pnpm format:check`, `pnpm lint` and relevant build/test checks. Automated browser journeys
use Playwright Test with the isolated E2E AppHost. For interactive verification, prepared test
accounts or requested local review with manual sign-in, read the
[browser skill](.agents/skills/umbrine-browser/SKILL.md). Use the pinned npm Aspire CLI and
target the intended AppHost explicitly when more than one exists.

## Work intake and review

- Before assessing a report or finding, writing a brief, starting work, or changing an issue's
  labels, read the [Issue process](docs/agents/issue-process.md) and
  [Work intake and delivery](docs/agents/issue-tracker.md).
- For domain and architecture questions, use the
  [multi-context documentation layout](docs/agents/domain.md).
- Before asking the maintainer anything or handing over a change, read
  [Working with the maintainer](docs/agents/owner-collaboration.md): what to ask, how to batch
  requests, and the review package every change carries.

<!-- prettier-ignore-start -->

<!-- shared-delivery:start. Keep this part identical in every repository; additions go outside the markers. -->

## Delivery

These steps are for agents on the maintainer's machine, which runs [Orca](https://onorca.dev).
Everyone else follows `CONTRIBUTING.md`, where there is one. One change is one Orca workspace, one
branch and one pull request, handled by one chat.

1. **Start.** Orca prepares a new workspace with [`orca.yaml`](orca.yaml). Name the branch with a
   semantic prefix (`feat/`, `fix/`, `test/`, `docs/`, `refactor/`, `chore/`) and a kebab-case
   description.
2. **Implement** and run the checks the change needs. When pull request delivery is authorized, push
   and open a draft with `gh`, which is signed in as the `oxface-agents` app. Never use another login.
   If the pull request resolves an issue, include `Fixes #N` in its description. GitHub then links
   the two and closes the issue on merge. The issue's labels are yours to set, as the
   [issue process](docs/agents/issue-process.md) says: `in-progress` now, `in-review` in step 5.
3. **Agent review.** A fresh reviewer in a separate session reviews the change, never the
   implementer's own chat. Start it in the same workspace, with a brief that names the change, the
   exact head and what to check:
   `orca orchestration worker-start --worktree current --agent codex --model gpt-6.3-astra --effort
   high --spec-file <brief>`. Fix the findings and have the same reviewer recheck the new head:
   `orca orchestration send --to dispatch:<id> --subject <title> --body <what changed>`.
   When Codex is at its usage limit, start an Opus reviewer at once instead of waiting, even if
   Opus implemented the change:
   `orca orchestration worker-stop --dispatch <id>`, then `orca orchestration worker-start --task
   <task> --retry-of <id> --agent claude --model claude-opus-5-6 --effort high`.
   The review package names the model that reviewed. When one chat coordinates several workspaces,
   read [how that changes these steps](docs/agents/owner-collaboration.md#in-orca).
   Skip this step only when the pull request changes nothing but the wording of documentation or
   agent instructions, and the maintainer has already approved that wording or rule. Say in the
   review package that the review was skipped. Everything else needs it.
4. **CI.** When the reviewer approved the current head, or step 3 lets you skip the review, check
   that the head contains the current `main`: CI can otherwise test the change merged with an older
   one. If `main` has moved, merge `origin/main` into the branch and push, and check
   [whether the approval still covers the head](docs/agents/owner-collaboration.md#review-package).
   After opening a draft or pushing to one, first wait until `gh run list --workflow CI
   --commit <head>` shows the skipped run this started: GitHub reads `ci / required` from the newest
   run on the commit, and a skipped run that appears after the passing one leaves the check waiting
   until a new head arrives. For the same reason, never move a ready pull request back to draft on
   the same head. Then mark the pull request ready. The same command lists the run this starts; it
   can take a few seconds to appear, and the skipped runs do not count. Wait with `gh run
   watch <run> --exit-status --interval 30`. CI passed when `gh pr checks --required` shows `ci /
   required` passing on that head. When a test fails at random, rerun the failed jobs of the newest
   run (`gh run rerun <run> --failed`) and report the test. For a failure your fix does not clear,
   follow [when to ask](docs/agents/owner-collaboration.md#when-work-waits-for-the-maintainer).
5. **Maintainer review.** Set the workspace to In review (`orca worktree set --worktree active
   --workspace-status in-review`) and hand over the review package in the chat. The maintainer comments
   on the diff in Orca. Fix all notes together.
6. **Merge.** The maintainer approves and merges on GitHub. Watch for the merge in the background
   with `gh pr view <number> --json state` once a minute, then continue with the work that waited
   for it. If it was closed instead, ask. Stop anything the workspace still runs, such as an
   AppHost.

Every new head, whether it fixes a finding, CI or a maintainer's note, needs `ci / required` again
before the next handover. It also needs the agent review again, unless an
[approval covers it](docs/agents/owner-collaboration.md#review-package) or the whole pull request
still meets the conditions in step 3 for skipping it. Push once per round, after any recheck.

<!-- shared-delivery:end -->

<!-- prettier-ignore-end -->

### What differs in this repository

Until [#182](https://github.com/oxface/umbrine/issues/182) adopts the shared CI workflow, read the
CI step with these differences:

- The required check is `Repository integrity`, wherever the steps say `ci / required`.
- The workflow named `CI` is the shared one. It reports `ci / required`, which does not block a merge
  yet. List the runs of the required check with `gh run list --workflow ci.yml --commit <head>`.
- A draft's skipped run does not report under the name of the required check, so it cannot hide a
  passing one. Wait for it all the same before you mark the pull request ready: the runs of a pull
  request cancel each other, and a late draft run would cancel the one you need. Moving a ready pull
  request back to draft cancels its run too.
- On an ordinary pull request, the required check covers only the architecture tests for a backend
  change, and no browser journey ([what it selects](docs/architecture/03-testing-and-performance.md#continuous-integration)).
  Run the affected suites and journeys yourself, in step 2.
