# Frontend feature structure and TanStack routing research

Checked 30 October 2026 against official documentation and the architecture authors' own
sources. This records evidence and a recommendation; it does not record a completed
reorganization or an accepted full Feature-Sliced Design adoption. No business behavior,
routes, packages or build configuration changed during this investigation.

## Finding and recommendation

Use feature-oriented organization within each portal: application composition in `src/app`,
thin route adapters in `src/routes`, business screens, hooks and requests together under
`src/features/<business-feature>`, and `src/shared` only for actual reuse within that portal.
Keep existing cross-portal UI, authentication, shell, localization and transport ownership
in their [shared packages](../implementation/03-foundation-implementation.md#delivered-boundary).
This is an Umbrine recommendation based on the sources below, rather than a React mandate.

TanStack Router **recommends file-based routing for React applications**, including an
ordinary Vite SPA. Its [route-tree documentation](https://tanstack.com/router/latest/docs/routing/route-trees)
says file and code routing share the same core features and recommends file routing because
it needs less configuration. This recommendation belongs to Router itself.
[TanStack Start](https://tanstack.com/start/latest/docs/framework/react/overview) builds on
Router and adds full-stack rendering/server capabilities; those are not prerequisites
for Router's file conventions.

## What is established and what is not

React's [archived file-structure FAQ](https://legacy.reactjs.org/docs/faq-structure.html)
explicitly leaves folder organization to applications. It describes grouping by feature or
route, grouping by technical file type, and colocation of files that change together. That
page is historical guidance, not an actively maintained React 19 architecture standard.
The current [React SPA setup guide](https://react.dev/learn/build-a-react-app-from-scratch)
supports Vite and identifies TanStack Router as one routing option; it explains that routes
can be configured through code or files. It does not prescribe an application-wide feature
folder hierarchy.

The maintained [Bulletproof React project-structure guide](https://github.com/alan2207/bulletproof-react/blob/master/docs/project-structure.md)
provides a concrete feature-oriented model: application composition, feature-specific
components/hooks/API code, and shared infrastructure. It recommends only adding necessary
subfolders and composing features at the application level. Its guidance favors direct
imports over blanket feature barrels. This is the author's maintained architecture
guidance, not an official React specification or an adoption survey.

Therefore, feature folders are an established contemporary approach with primary-source
examples. These sources do not establish which layout is statistically the most common.
There is no evidence here for claiming one universally preferred React folder tree.

## Feature folders versus full Feature-Sliced Design

[Feature-Sliced Design's layer reference](https://feature-sliced.design/docs/reference/layers)
defines a specific methodology: App, Pages, Widgets, Features, Entities and Shared, with
Processes deprecated. Unneeded layers may be omitted, but layer semantics and dependencies
remain defined. Ordinarily, a slice may import slices only from lower layers; App and Shared
have special treatment. Merely creating `features` and `shared` directories does not adopt
those rules.

Its [slice/segment reference](https://feature-sliced.design/docs/reference/slices-segments)
groups slices by product meaning and segments by technical purpose, and requires public
APIs for slice boundaries. Umbrine can borrow the cohesion principle without adopting the
whole layer taxonomy, public-API requirement or strict FSD definition of a feature. For
example, `features/criteria` can own a complete business capability with list, editor,
revision history and its API hooks; action folders such as `authoring` or `revisions` can
appear when that area needs them. Calling this feature-oriented organization avoids
promising full FSD compliance.

## TanStack route files in a React/Vite SPA

The [file-routing API](https://tanstack.com/router/latest/docs/api/file-based-routing)
defaults `routesDirectory` to `./src/routes` and `generatedRouteTree` to
`./src/routeTree.gen.ts`; both paths are configurable. The generated tree supplies the
router's route/type connections. The [manual React setup](https://tanstack.com/router/latest/docs/installation/manual)
imports that tree into `createRouter` and registers the router's type. Moving existing
`createRoute` declarations into a directory named `routes` alone does not enable generation.

The [file-routing guide](https://tanstack.com/router/latest/docs/routing/file-based-routing)
supports directories, dotted filenames and a mixture. It does not require a directory for
every URL segment. Directory grouping is useful for broad route families; dotted names can
avoid a tall hierarchy for a few deeply nested URLs. Feature code can live outside this
route tree and be imported by route adapters.

Under the default [naming conventions](https://tanstack.com/router/latest/docs/routing/file-naming-conventions):

| File or token | Meaning |
| --- | --- |
| `__root.tsx` | Root route at the configured routes directory root |
| `account/route.tsx` | Route for `/account`, equivalent in location to `account.tsx` |
| `account/index.tsx` | Index route matching `/account` exactly |
| `account/profile.tsx` | Route for `/account/profile` |
| `account.profile.tsx` | Dotted alternative for the same route hierarchy |
| `$organizationSlug` | Dynamic path segment |
| `_authenticated` | Pathless layout; adds no URL segment |
| Trailing `_` | Opt out of otherwise inferred parent nesting |
| Leading `-` | Exclude a file/directory from route generation |

`route.tsx` is thus a supported Router convention, not a TanStack Start-only entrypoint.
It describes the directory's route; `index.tsx` describes an exact index match. Route
hierarchy also controls component nesting, so URL-shaped directories need deliberate
layout decisions. In particular, today's Hiring editor and revision routes are siblings
under the root. A migration must preserve that rendering relationship rather than
accidentally render a revision inside the editor.

## Proposed ownership shape

The following is an illustrative convention, not a demand to create empty folders:

```text
apps/<portal>/src/
  main.tsx
  app/
    providers.tsx
    router.tsx
    ApplicationShell.tsx
  routes/
    __root.tsx
    index.tsx
    ... thin route modules, grouped where useful
  features/
    criteria/
      CriteriaView.tsx
      CriterionView.tsx
      api.ts
      useDefinitionLibrary.tsx
      authoring/
      revisions/
    opening-types/
      OpeningTypesView.tsx
      OpeningTypeView.tsx
      api.ts
  shared/
    ... named portal-local concerns with real consumers
  routeTree.gen.ts
```

`app` assembles providers, portal account/navigation behavior, router and shell composition.
`routes` adapts typed path/search parameters, route-level loading and layout/error decisions
to feature entrypoints. Features own business screens and their state/requests. Start small
inside each feature and introduce technical or action subfolders when they make related
work easier to find. Generic controls still belong to `@umbrine/ui`; presentation shell
contracts stay in `@umbrine/app-shell`. A folder move does not transfer domain ownership.

Prefer composition over arbitrary imports into another feature's internal editor or state.
When two capabilities share a business concept, identify its owner and a narrow interface
before promoting code to `shared`. Generic-looking code with only one business consumer can
stay beside that consumer. These are proposed Umbrine boundaries, informed by the cohesion
and dependency guidance above; they do not require an extra state library or new backend
architecture.

## Build integration and trade-offs

The official [Vite installation guide](https://tanstack.com/router/latest/docs/installation/with-vite)
uses `@tanstack/router-plugin/vite`, before the React plugin, with `target: 'react'` and
`autoCodeSplitting: true`. It also recommends excluding the generated tree from formatter
and linter rewrites. File routing adds generated-source conventions and build tooling in
exchange for removing manual parent/child registration and enabling automatic route chunks.

[Automatic splitting](https://tanstack.com/router/latest/docs/guide/code-splitting) requires
file routing and a supported bundler plugin; the generation-only CLI does not supply it.
Code routing remains supported and can use explicit lazy routes. The
[automatic-splitting guide](https://tanstack.com/router/latest/docs/guide/automatic-code-splitting)
documents static transformation and export restrictions: exporting route component/loader
properties from the route module can prevent splitting. Keep route modules narrow and
verify emitted chunks; adopting file names alone is not proof of a smaller initial bundle.

Standalone type checks need a fresh generated tree. The
[manual setup](https://tanstack.com/router/latest/docs/installation/manual) generates it
when Vite dev/build runs, whereas Umbrine currently runs `tsc --noEmit` before `vite build`
and also exposes a separate `check`. **Inference:** simply adding the plugin leaves clean
checkout checks vulnerable to missing or stale route types. A migration must make generation
available before those checks, or otherwise establish and verify a fresh checked-in tree.
Do not rely on a previously running dev server. The
[Router CLI](https://tanstack.com/router/latest/docs/installation/with-router-cli) exposes
`tsr generate`, but its documentation primarily recommends it for unsupported bundlers;
an auxiliary standalone generation task would supplement the Vite plugin, not replace its
splitting transforms.

For Umbrine, prefer a one-shot `tsr generate` before standalone checks and before the
existing typecheck/build sequence, with the plugin remaining responsible for Vite watching
and transforms. This is a project integration recommendation rather than the CLI guide's
default supported-bundler recipe. The official
[CLI implementation](https://raw.githubusercontent.com/TanStack/router/main/packages/router-cli/src/generate.ts)
simply constructs `Generator({ config, root })` and awaits `generator.run()`; the
[generator package](https://raw.githubusercontent.com/TanStack/router/main/packages/router-generator/src/index.ts)
also publicly exports `Generator` and configuration helpers. A custom generation script
could call that API, but would add configuration/exit-handling code that the CLI already
owns. A committed generated tree still needs freshness verification after route changes.
Resolve compatible tooling versions and the same generator version for both generation
paths; independently published TanStack packages need not share one version number.
Verify standalone checks from a clean generated-output state without starting Vite first.

[Vite's TypeScript guide](https://vite.dev/guide/features.html#typescript) confirms that
Vite transpiles TypeScript without type-checking. Changing command order must retain an
explicit type check, including for independent portal/editor checks and CI.

The practical gains are local business context, smaller composition files and less manual
route wiring. Costs are move/import churn, generated output, route-name conventions, and
the need to prevent incorrect layout nesting and feature-to-feature dependencies. These
are engineering assessments, not measured Umbrine performance gains. Feature organization
and route generation are separable changes; adopting one does not technically require the
other.

## Local evidence and limits

Inspected the working tree on 30 October 2026 at base commit
`fe21fcf79aa7116f4cd6b54d661f2caa61329c83`, including the user's staged Opening type
increment. The four portal manifests pin React `19.3.1`, Vite `8.3.5` and
`@tanstack/react-router` `1.170.46`; they use `tsc --noEmit && vite build` and separate
`tsc --noEmit` checks. Hiring's `src/router.tsx` uses `createRootRoute`, `createRoute`
and `root.addChildren`, while its Vite configuration has no router plugin. These are dated
source observations, not proof of a later checkout's configuration.

External links above were checked on 30 October 2026 against moving official `latest`
documentation, the current React guide, archived React FAQ and Bulletproof React `master`.
They establish supported approaches and author recommendations, not a tested plugin/package
compatibility matrix for Umbrine's pins. No installation, application migration, bundle
measurement or browser journey was performed. Implementation should pin compatible router
tooling and verify a clean generation/typecheck/build plus existing navigation, permissions,
URL/search state, draft persistence and unsaved-change protection.
