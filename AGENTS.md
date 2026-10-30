# Working in Umbrine

For product behavior, ownership or documentation edits, start at [docs/index.md](docs/index.md)
and read the owning slice. For implementation/setup commands, use
[the foundation guide](docs/architecture/implementation/03-foundation-implementation.md).

For AI agents, tools, context/history, workflow graphs, human input, checkpoints or evaluations,
use Microsoft Agent Framework and Microsoft's evaluation libraries. Read
[the inference guide](docs/architecture/implementation/03-inference-evals-implementation.md) and its linked
[API research](docs/architecture/research/03-agent-framework-research.md) before changing those paths.

## Readability and ownership

- Group related declarations and statements; separate completed logical steps with a blank line.
  In C#, follow IDE2003 after completed control blocks. Keep `else`, `catch` and `finally`
  attached to their preceding block. Add spacing between setup, validation, persistence and
  result construction when it helps expose the flow, even where no analyzer applies.
- Keep frontend entrypoints to composition. Put views, data hooks and transport clients in
  their owning files. The shared app-shell package owns presentation; application account
  state, routes and business behavior stay with the application.
- Modules own migrations and module-specific provisioning. Hosts explicitly compose selected
  setup operations and own infrastructure configuration. Prefer framework facilities for
  generic HTTP/security utilities before adding project utility wrappers.

## Frontend conventions

For portal features or routing changes, follow the [frontend ownership convention](docs/architecture/03-ui-and-calendar.md#frontend-ownership-and-routing):
feature folders own business UI/hooks/transport; thin file routes adapt URL state.

Prefer shared shadcn Base UI components and Tailwind utilities. Extract repeated UI/behavior
into components. Global CSS is appropriate for theme tokens, base styles, shared layout,
custom utilities and third-party integration; use cascade layers to preserve utility overrides.
Use the semantic color tokens in `packages/ui/src/styles/globals.css` so theme changes apply
across portals.

Before v1, local and test data is disposable. Design for the current model; omit legacy data
compatibility, backfills and migration bridges unless explicitly requested. Preserve developer
data during routine work unless its deletion is authorized.

## Verification and review

Name new C# tests `Unit_Behavior_ExpectedResult`. Give new C# enums explicit values starting at 1.

Use the Git index as the user's review ledger. Preserve already staged hunks; assess new agent
changes separately, including later edits to a reviewed file. Apply the staging policy below
without waiting for another staging request. Staging is not authorization to commit or push.

### Review staging policy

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

Run `pnpm format:check`, `pnpm lint` and relevant build/test checks. Automated browser journeys
use Playwright Test with the isolated E2E AppHost. For interactive verification, prepared test
accounts or requested local review with manual sign-in, read the
[browser skill](.agents/skills/umbrine-browser/SKILL.md). Use the pinned npm Aspire CLI and
target the intended AppHost explicitly when more than one exists.
