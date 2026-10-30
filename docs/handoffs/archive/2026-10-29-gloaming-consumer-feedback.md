# Historical Gloaming consumer feedback

Archived 29 October 2026. This preserves the earlier first-consumer feedback, including its
then-current requests and extraction proposals. It is not the current worklist and does not
establish that every historical item was delivered, accepted or closed. The active request is
[the native MAF library implementation handoff](../2026-10-29-gloaming-agent-persistence.md).
Only that focused document should be forwarded for the current delivery.

The historical content below was prepared before that replacement:

Prepared 27 October 2026 for the Gloaming library and application-patterns team.
Delivery of this historical document was not confirmed; do not infer it from archival.
Updated 29 October with native test hosting and AI persistence/reuse proposals below.

Umbrine consumed Gloaming revision `7f11c59a1e1c00ac5438e8a02c3a39116cbcf70d`
through NuGet packages, without source ProjectReferences. The first slice exercises native
cookie/OIDC authentication, actor/tenant establishment, organization admission, PostgreSQL
persistence and transactional audit. No library API blocker was found in this bounded use.

The request is to incorporate the following lessons into the application bootstrap guidance
and any future generated template, so consumers start with them. Package distribution is an
observed integration issue. The tooling/layout choices below are explicit owner preferences
for this .NET/React/Vite stack, not claims that every application needs the same frontend.
At the inspected revision, `modular-monolith-patterns/` is scaffolding guidance rather than
an installable template.

## 1. Make package distribution work on a clean CI runner

**Observed:** the local release tooling creates unique snapshot versions. A consumer's pinned
version cannot be recreated by simply rerunning that command. Independently packing the same
source with a fixed version also produced different NuGet archive hashes because ZIP timestamps
changed, although entry contents were identical. That breaks a committed lock-file hash when
the rebuilt archives are restored from a fresh cache.

**Requested:** publish immutable versioned packages to a suitable feed, or retain the exact
archives as versioned CI artifacts. Document source revision, package versions, source mapping
and any read credentials. Public nuget.org publication is not required. If rebuilding from
source is supported as a distribution path, guarantee reproducible archives with a fixed
toolchain and prove a locked restore against them on independent clean builds.

**Historical consumer workaround:** the former `prepare-gloaming.mjs` cloned the pinned
source into scratch storage and packs consumer version `1.0.0-umbrine.7f11c59`.
`normalize-nuget.py` (since removed) canonicalizes unsigned ZIP metadata, after
which two independent builds of all 24 libraries had matching hashes. A locked restore from
an initially empty package cache passed. This is a temporary consumer bridge, not an upstream
published version. Never rewrite signed or already published archives.

## 2. Supply the development tooling with the scaffold

Include pinned tools, usable configuration, editor settings, root commands and CI checks
together. Running the formatters over the initial scaffold should leave it unchanged.

| Area | Requested starting behavior | Umbrine reference |
| --- | --- | --- |
| Formatting | Prettier for frontend/source configuration; CSharpier for C#/project XML; Roslyn IDE2003 for blank lines after control blocks. Give generated files an explicit policy. | [Prettier](../../../.prettierrc.json), [CSharpier manifest](../../../dotnet-tools.json), [root commands](../../../package.json) |
| Lint/deprecations | Oxlint with its type-aware component and `typescript/no-deprecated`; keep C# compiler/analyzer warnings enforced. | [Oxlint config](../../../.oxlintrc.json) |
| Commit messages | Lefthook plus conventional commit validation, accepting capitalized Dependabot subjects. | [Commitlint config](../../../commitlint.config.mjs) |
| Review snapshots | Validate staged blobs, including partially staged files, without formatting or re-staging the user's index. Workspace dependency links must resolve to staged package sources too. Checking working-tree files by staged filename does not validate the commit. | [Hook](../../../lefthook.yml), [snapshot helper](../../../eng/check-staged.mjs) |
| Install policy | Use build-script approval settings supported by the pinned package-manager version. For this pnpm 12 setup, use `allowBuilds`; the old `onlyBuiltDependencies` setting was ignored. | [Workspace policy](../../../pnpm-workspace.yaml) |

Preserve this exact commitlint rule, including its disabled capitalization check:

```js
export default {
  extends: ["@commitlint/config-conventional"],
  rules: {
    // Capitalization does not change the meaning of a conventional commit.
    "subject-case": [0],
  },
};
```

Use current APIs in examples. The installed React declarations deprecate `FormEvent`;
submit handlers use `SubmitEvent<HTMLFormElement>`. Type-aware lint catches deprecations
that TypeScript's ordinary type check does not report.

## 3. Generate frontend contracts from native .NET OpenAPI

Start with native backend OpenAPI generation and generated frontend types/client support,
rather than handwritten copies of response/request DTOs. Umbrine uses `openapi-typescript`
and `openapi-fetch`, retaining its own TanStack Query cache and mutation boundaries.

Declare stable operation names, route parameters and response/problem metadata. Our tenant
middleware consumed `{organizationId}`, but handlers originally omitted that parameter;
native OpenAPI consequently omitted it too. Generated-client compilation exposed the gap.
Exclude browser login/logout redirects from the JSON client contract.

Build-time generation must work without live PostgreSQL, cloud services or runtime secrets.
Umbrine follows native `GetDocument.Insider` detection for mock-server generation while keeping
normal startup configuration mandatory. Generated output is reviewed; CI checks it for drift.
See [server composition](../../../src/Umbrine.Server/Program.cs),
[endpoint metadata](../../../src/Umbrine.Server/Endpoints/Access/OrganizationEndpoints.cs) and
[generation helper](../../../eng/generate-api.mjs).

## 4. Keep orchestration and frontend serving explicit

- Keep the **C# AppHost**. Put local orchestration under `/orchestration/local`, with its own
  npm-locked Aspire CLI even when application packages use pnpm. Document both installation
  steps; a root pnpm install does not install this separate CLI. Install workspace dependencies
  once, then disable per-resource installation when starting the Vite resource.
- Use SDK-style AppHost projects in the main solution when C# editor/project support is
  required. Use standard launch profiles, explicit runnable project references and typed
  `Projects.*` metadata. Mark shared orchestration library references with
  `IsAspireProjectResource="false"`. Preserve secret IDs, volumes and public endpoints during
  file-based/project conversions. With CLI 13.6.4, a central `Aspire.Hosting.AppHost` version
  of `[13.6.4]` builds but fails startup version parsing; use `13.6.4` with dependency locks.
- Use one rooted `aspire.config.json` for the default AppHost and a shared `.vscode/launch.json`
  for editor selection, with explicit project paths for alternative/E2E hosts. Keep SDK runtime
  profiles in each project's `Properties/launchSettings.json`; avoid redundant local selection
  configs. SDK-style AppHosts still need their NuGet locks when the consumer uses locked restore.
- Give each portal an application-specific resource name such as `organization-portal`,
  and update readiness commands with it. Split infrastructure, backend/portal and identity
  wiring into shared project files; put local/E2E differences in named profiles so additional
  applications can be added explicitly.
- With Aspire 13.6.4, `AddViteApp` already owns an `http` endpoint. Its HTTPS certificate
  integration upgrades that endpoint's scheme. Configure its port with `WithEndpoint("http", ...)`
  and reference that endpoint for portal links, OIDC callbacks and invitation origins. Do not
  add a second `WithHttpsEndpoint`: Vite binds only one listener, leaving the other advertised
  URL unusable. Validate the dashboard advertises one HTTPS URL per portal and sign in through
  each public origin. See [portal wiring](../../../orchestration/shared/CustomerApplications.cs).
- Leave room for sibling Azure publishing and E2E AppHosts. E2E must isolate database,
  identity/key storage and ports from developer resources. Extract shared wiring when those
  hosts exist; avoid creating empty hosts in the initial scaffold.
- For this frontend choice, let Vite serve the SPA and proxy API/auth/OIDC callback routes.
  Remove backend static-file middleware and `MapFallbackToFile("index.html")`. Preserve the
  public frontend Host when proxying so native OIDC builds the correct callbacks. Same-origin
  proxying retains cookie/OIDC and antiforgery protection. Production needs its own serving
  and ingress configuration; Vite development proxy settings are not a deployment model.
- Make local identity, PostgreSQL and key storage persist across restarts. Keep issuer/callback
  URLs stable or deliberately reconcile identity-provider configuration. A directory move
  should not accidentally select new volumes and appear to lose data. Umbrine's existing
  volume names are migration-specific and should not be copied into a general template.
- Document `eng/` as repository engineering: enduring test/codegen helpers alongside any
  temporary package-bootstrap scripts, with a clear removal path for the latter.

References: [orchestration](../../../orchestration/README.md),
[AppHost](../../../orchestration/local/Umbrine.Local.AppHost.csproj),
[Vite proxy](../../../apps/organization/vite.config.ts), [engineering inventory](../../../eng/README.md).

## 5. Use native EF configuration and explain the security seams

Prefer individual `IEntityTypeConfiguration<T>` classes over a long inline `OnModelCreating`.
Keep them with their owning module. Our extraction produced no pending EF model changes;
see [Access context](../../../src/Modules/Access/Umbrine.Access/Persistence/AccessDbContext.cs).

Keep migration credentials separate from restricted runtime credentials. Module setup owns its
schema/table grants; local login/password provisioning is bootstrap infrastructure rather than
business access administration. Avoid duplicating login provisioning across future modules;
production infrastructure can own credentials while modules retain their grant definitions.
Access needs a global pre-admission registry, but runtime least privilege applies to every module.
Prefer one restricted customer login per trusted host, rather than automatically creating a login
per module in the same process. Retain separate setup and worker credentials. Compose complete
secret-bearing connection strings in orchestration and run one connectivity probe per distinct
runtime connection; modules still own EF setup, migrations and table grants.

Modules register stable permission definitions at composition; validate their catalog at startup
without automatically creating user grants. Central admission/grant administration does not own
all business resource predicates. Keep fine-grained checks and permitted queries in the owning
module until an external relationship engine has a concrete justification.

Use native ordered `IExceptionHandler` registrations for module-specific HTTP mappings,
returning false for unowned errors, followed by a generic HTTP fallback. Keep these adapters
beside the module's host endpoints and preserve HTTP-free business assemblies. Unexpected
server failures must retain native diagnostics; .NET 10 suppresses handled exceptions by default.

Keep browser localization in one frontend source: native API problem types carry stable codes,
permission definitions carry keys, and typed audit payloads carry facts. Frontend adapters own
error/permission/event wording. Email templates are the explicit backend localization exception.
Shared record tabs and audit timelines should keep business payload parsing in their owning
application, with draft state above panel mounts and compact header menus on mobile.

Pinned shadcn CLI versions do not freeze remote registry output. Our generated tab styles used
orientation flags absent from the installed Base UI 1.9.0; adapt to its `data-orientation`
contract and prove the actual layout in a browser. Menu group labels require native group
composition. These were consumer integration fixes, not Gloaming library defects.

Prove provider SSO by removing application cookies and retaining the IdP session before a
fresh challenge through each portal. Two localhost ports share cookies and do not alone prove
SSO. Distinct-host logout/revocation and production federation need separate validation.


Demonstrate persistent Data Protection with Azurite locally and a separate production storage
configuration. Customer replicas share a keyring/application discriminator; environments and
the future Operator host use separate rings. Ephemeral test keys should be an explicit test
choice. Production access permissions/key wrapping remain deployment responsibilities.
See [customer keyring setup](../../../src/Umbrine.Hosting/CustomerDataProtection.cs).

Explain tenant candidate, admission and operation authorization separately. In Umbrine, the
route candidate becomes request-scoped tenancy only after active membership is checked for
the authenticated application user; protected module operations also check current authority.
Global account operations are explicitly tenantless. The global pre-admission registry and
future tenant-owned business contexts have different isolation needs. This is consumer policy:
do not bake Umbrine's GUIDs, membership model or technical/business permissions into Gloaming.
See [resolver](../../../src/Umbrine.Server/OrganizationTenantResolver.cs) and
[implementation explanation](../../architecture/implementation/03-foundation-implementation.md#identity-admission-and-accountable-writes).

Include a real authorization-code OIDC logout example. Only retaining claims was insufficient
for our provider's RP-initiated logout. We retain the ID token in the encrypted authentication
ticket, reading it from the token-endpoint response for code flow; access/refresh tokens remain
unstored. Keep this within native ASP.NET Core authentication composition.

Include a native invitation-recipient proof example that separates provider claims from explicit account binding. Umbrine now deliberately emulates email proof for its configured local issuer in Development only, with Keycloak verification disabled; production Entra mapping remains deferred. Reject ambiguous claims and never link accounts/Personnel merely by email. Persisted realm imports need an explicit settings update rather than a data reset.

Use Gloaming's existing generic audit envelope with consumer-owned typed/versioned JSON payloads, rather than a growing nullable history DTO. The action/version whitelist and readable history contract belong to the module. No audit-library change was required.

The template should demonstrate transactional outbox enqueue with business changes and audit, followed by a separately selected worker. Umbrine's Access module now uses the already pinned PostgreSQL outbox/dispatcher and optional worker hosting packages with a consumer SMTP publisher; no library blocker or new broker adapter was needed. A server and worker share native Data Protection to protect retained email tokens, while using separate producer/dispatcher database grants. Configure invitation-link origins explicitly. Queue confirmation differs from SMTP acceptance; delivery remains at least once. See [the invitation implementation](../../architecture/implementation/03-invitations-implementation.md) for composition, suppression, retries and limits.

The first tenant-owned Personnel module also adopted the existing ownership filters/save guards and typed transactional history without a library change. Future scaffolds should prove equal-ID cross-tenant isolation and denied history reads, and keep generic login creation in host infrastructure while modules own grants. A second frontend consumes shared generated API, auth/session and customer-shell packages, with route/business state and cache instances retained by each application. See [Personnel composition](../../personnel/03-people-implementation.md).

## 6. Make the initial scaffold prove its own setup

Extend the existing bootstrap/structure/entity-work/verification guidance with the above
defaults and concrete checks. For this stack, a clean consumer should pass:

1. Frozen pnpm and separate npm installs, plus .NET tool restore and locked NuGet restore.
2. Formatting and type-aware lint/deprecation checks; valid conventional commits, including
   a capitalized Dependabot example, pass while malformed messages fail.
3. Backend build/native schema generation, generated-client drift check and frontend build,
   in that dependency order.
4. PostgreSQL checks through the finite Migrator and restricted runtime role, including
   rollback, tenancy/admission and append-only audit permissions.
5. An actual browser login/callback/protected operation/logout flow through the chosen proxy;
   API tests using test authentication do not establish this integration.
6. A restart preserving developer data and the signed-in cookie; an isolated fixture proving
   hooks inspect staged content even when the working tree differs.

The 29 October verification record reports 148 ordinary .NET checks and 15 isolated Playwright
browser journeys across three portals, plus format/lint and contract checks. Earlier tooling
verification covered staged-content fixtures, including a staged workspace dependency. React Compiler
transforms were also verified for app, shell and shared UI source. Earlier execution also proved restart
persistence and two-build archive reproducibility. The dedicated E2E AppHost has been exercised
locally; remote CI and Azure deployment have not been executed. The [consumer CI](../../../.github/workflows/ci.yml) and
[verification record](../../architecture/implementation/03-foundation-implementation.md#verification-and-next-slice) give the
current boundaries; these results do not certify every Gloaming capability.

## 7. Incorporate consumer review refinements into scaffold guidance

These are owner-requested refinements and patterns demonstrated by Umbrine, rather than
additional Gloaming library defects. Keep the useful defaults without importing application
business policy into the library.

| Concern | Requested scaffold behavior | Umbrine reference |
| --- | --- | --- |
| Reusable frontend shell | A private pnpm workspace package owns presentation/slots/styles. Share session loading/account context in an auth-specific package and customer welcome/sign-out composition in a separate shell export; keep routing, business behavior and query-client instances with each application. Avoid putting the entire application in `main.tsx`; use individual views and focused data/session hooks. | [Shell](../../../packages/app-shell/src/AppShell.tsx), [entrypoint](../../../apps/organization/src/main.tsx), [views](../../../apps/organization/src/features/organizations/directory/OrganizationsView.tsx), [hooks](../../../apps/organization/src/features/organizations/details/useOrganization.ts) |
| React Compiler | Enable the stable compiler in development and production. Vite React plugin 6+ uses `reactCompilerPreset` with `@rolldown/plugin-babel`; the earlier inline Babel option is gone. Target the installed React major, cover linked workspace source and verify transformed output. | [Vite configuration](../../../apps/organization/vite.config.ts), [React installation guide](https://react.dev/learn/react-compiler/installation) |
| Shared controls | Provide a private pnpm `@umbrine/ui` source package based on shadcn's Base UI registry, with matching monorepo `components.json` aliases, pinned generation tooling and shared Tailwind theme tokens. Explicitly include shared component source in Tailwind scanning. Prefer generated Base UI controls and Tailwind semantic utilities/variants over custom controls and component CSS; include the configured icon-library dependency. Reuse them in actual application views; keep app-shell layout separate. | [Package guide](../../../packages/ui/README.md), [shared configuration](../../../packages/ui/components.json), [application configuration](../../../apps/organization/components.json), [shadcn monorepo guide](https://ui.shadcn.com/docs/monorepo) |
| Browser E2E | Use native `Aspire.Hosting.Testing` from xUnit-MTP to own a sibling C# E2E AppHost and run Playwright Test as a finite resource. The host owns disposable database, identity realm, key storage and bootstrap. Share resource wiring, not developer data. | [Playwright config](../../../playwright.config.ts), [native host test](../../../tests/Umbrine.AppHostTests/HostedBrowserTests.cs), [E2E AppHost](../../../orchestration/e2e/Umbrine.E2E.AppHost.csproj), [shared topology](../../../orchestration/shared/UmbrineTopology.cs) |
| Lifecycle ownership | Select the exact AppHost, let native testing own startup/disposal and use isolated dynamically assigned endpoints. Preserve developer stack/data during E2E. The earlier custom JavaScript launcher/lock recipe has been superseded. | [Native host tests](../../../tests/Umbrine.AppHostTests), [lifecycle instructions](../../../orchestration/README.md) |
| Local PostgreSQL tooling | Include pgAdmin through Aspire for local development; discover its endpoint through the dashboard. Disposable browser-test stacks do not need it. | [Infrastructure wiring](../../../orchestration/shared/Infrastructure.cs) |
| Migration ownership | The finite Migrator coordinates explicit module setup entry points. Modules own their migrations and schema-specific role/grant SQL; infrastructure setup remains with hosts. Avoid a growing host switchboard of module internals. | [Thin Migrator](../../../src/Umbrine.Migrator/Program.cs), [Access setup](../../../src/Modules/Access/Umbrine.Access/Persistence/Setup/AccessDatabaseSetup.cs) |
| Database readiness | Prefer the native Aspire Npgsql integration over bespoke schema-query health classes. Probe actual runtime connections/credentials; sharing a physical database does not itself require a check per schema. Migration completion and integration tests prove schema/permission setup separately. | [Server registration](../../../src/Umbrine.Server/Program.cs) |
| Endpoint organization | Put host HTTP adapters in `Endpoints/{Module}`, with one small `{Module}Endpoints` composition entry point and related account, organization and membership routes grouped into classes. Keep shared admission/filter conventions on the composed route group; do not require a file per endpoint. | [Access composition](../../../src/Umbrine.Server/Endpoints/Access/AccessEndpoints.cs) |
| Shared HTTP concerns | Put generic antiforgery validation with host HTTP infrastructure rather than inside one module's endpoint class. Use native local-URL validation instead of repeated custom `IsLocal` predicates; only introduce shared wrappers when framework facilities do not suffice. | [HTTP filter](../../../src/Umbrine.Server/Http/ValidateAntiforgery.cs), [return URL handling](../../../src/Umbrine.Server/Endpoints/Access/AccountEndpoints.cs) |
| Account encapsulation | Establish the request's current account explicitly once; guard reads and prohibit arbitrary public property assignment. | [CurrentAccount](../../../src/Umbrine.Server/CurrentAccount.cs) |
| Tenant identifiers | Document that Gloaming `TenantId` is opaque. Umbrine now resolves editable public slugs and retained aliases to immutable internal IDs after active-membership admission; the existing resolver seam is sufficient, with no library API change. Normalization, namespace claims, redirects and alias lifecycle belong to the consumer. Do not introduce a library GUID constraint or equate a mutable URL with tenant identity. | [Admission resolver](../../../src/Umbrine.Server/OrganizationTenantResolver.cs), [address implementation](../../architecture/implementation/03-foundation-implementation.md#organization-address-resolution) |
| Logical whitespace | CSharpier does not infer logical statement groups. Configure IDE2003 and enforce it through Roslyn style checks; add concise agent guidance for semantic grouping. Keep `else`, `catch` and `finally` attached to preceding blocks. | [Editor policy](../../../.editorconfig), [agent guidance](../../../AGENTS.md), [format commands](../../../package.json) |
| Engineering-script lifecycle | Remove superseded one-off scripts, retain active verification/codegen helpers, and document the package bridge's removal condition. Umbrine replaced `browser-smoke.js` with Playwright Test; the Gloaming bridge remained required by CI at that checkpoint; the later delivery replaced it with retained immutable archives. | [Engineering inventory](../../../eng/README.md) |

The workspace package must be visible to Git, formatting and lint without accidentally
including its nested `node_modules`. A fresh-context review also found that a snapshot hook
can silently read unstaged shared-package code through pnpm workspace symlinks; the helper now
redirects those links into the exported index. CSharpier bypasses ignore rules for explicit
file arguments, so the helper applies the staged `.csharpierignore` policy before invoking it;
generated EF migrations keep native formatting. An isolated Git fixture checks both directions:
a staged deprecated export fails despite an unstaged fix, and clean staged code passes despite
an unfinished working-tree export.

Requested return handoff: identify the addressed items, changed pattern/template locations,
source revision, usable package version/feed or artifact location, and clean-consumer checks
actually run. Separate library fixes, scaffold defaults and explicitly deferred deployment work.

## 29 October: optional native MAF checkpoint persistence adapter

Source inspection at sibling revision `494bbcc` found no Microsoft Agent Framework dependency
or native `ICheckpointStore` implementation. Existing event-feed projection checkpoints serve
a different protocol. Umbrine now supplies a shared EF `ICheckpointStore<JsonElement>` adapter,
used by Hiring; native MAF owns graph/session serialization and request correlation. The
[agent persistence increment](../../architecture/implementation/03-agent-persistence-implementation.md) expands this candidate
with native EF history, a visible transcript and thin lifecycle helpers before forwarding.

Consider an optional MAF/PostgreSQL integration package after another workflow confirms the
storage seam. It could own schema installation, append-only native payload storage, parent/session
indexing and transaction integration. Keep organization/conversation ownership, permission checks,
head selection and business decisions in the consumer. Do not introduce a second workflow engine.

A real restoration test found that `jsonb` reordering breaks nested native chat-history metadata
readers even with the outer out-of-order-metadata option enabled. Preserve native payload order
with PostgreSQL `json` (or another opaque order-preserving format). Include a real PostgreSQL
round-trip/resumption test rather than only testing serializer output. This is proposed library
feedback, not a blocker or an existing Gloaming capability.

## 29 October: reuse priorities after criterion authoring

The following separates extraction candidates from guidance. Inspected sibling source remains
`494bbcc0f93b02af5fce85dec92659bddd7b053f`; Umbrine still consumes the earlier pinned packages
described above. Several original scaffold recommendations already appear in that sibling's
`modular-monolith-patterns/dotnet-react-vite.md` and module guides. These additions focus on newer
consumer evidence rather than claiming those earlier recommendations are all missing.

| Candidate | Recommended destination and timing | Boundary |
| --- | --- | --- |
| Native MAF EF checkpoints | Implemented in shared Umbrine infrastructure and verified with PostgreSQL. Candidate for an optional EF/MAF integration after this consumer review. | Native `ICheckpointStore`, order-preserving text payloads, parent/session indexes, append-only grants and caller transactions. No replacement graph engine or implicit Umbrine ownership model. |
| EF-backed model history | Implemented and used by customer criterion authoring; another database provider still needs verification. | Native `ChatHistoryProvider` and provider session state referencing immutable working-context snapshots. Earlier heads cannot read later snapshots. No claim of exactly-once model invocation. |
| Visible conversation/turn persistence | Shared versioned payload envelope and append-only storage are implemented. The Hiring adapter and artifact renderer remain product-owned; confirm another drafting flow before generalizing their shape. | User-visible instructions, milestones and exact proposal versions survive model-history reduction. Authorship, permissions, adoption and retention remain consumer policy. |
| Native workflow lifecycle helper | Implemented as a thin shared utility; consider keeping it with the optional MAF integration. | Preserve generic input types, call native start/resume, drain events and answer the selected native pending request. The consumer authorizes/selects the head and rebuilds the graph; MAF owns execution. |
| Evaluation infrastructure | Share a documented recipe now; extract a helper package only after another consumer confirms the required surface. | Native MAF cases and Microsoft evaluation/reporting, deterministic checks, calibrated judge, finite paid budgets and version tags. Keep business datasets, judge criteria and thresholds with the feature. |
| Per-call allowance interception | Guidance now; retain Umbrine's funding policy here. | A native `DelegatingChatClient` can reserve before each physical call. Organization grants, installation ceilings, trials, settlement and staff administration are product policy. |
| Portal controls and feedback | Frontend scaffold guidance, using existing private pnpm packages as examples. A separate shared frontend package family would be a deliberate Gloaming scope choice. | Base UI/Tailwind controls, typed TanStack Query metadata for activity/errors, shared unsaved guards, server collections and assistant presentation; application routing, permissions and typed proposals remain app-owned. |

The checkpoint adapter should support a consumer-selected schema/mapping and explicit setup,
with transaction participation that does not silently open an independent commit. A library can
provide mapping/setup helpers; the selected module/host still composes provisioning and grants.
The existing event-feed projection checkpoints are not a substitute for MAF checkpoint storage.

The [persistence implementation](../../architecture/implementation/03-agent-persistence-implementation.md) records the source,
transaction composition, PostgreSQL proof and remaining limits. This supersedes the earlier
proposal to defer the history provider until after the checkpoint-only handoff. A visible timeline
now retains stable entry IDs and prior proposal contents, independently of context snapshots.
Current history uses complete immutable snapshots; incremental message storage, retention,
pruning, older-conversation browsing and production durable hosting still need design.

For new collection guidance, share bounded request/result contracts and controls while leaving
admitted queries, reusable domain filters, stable sort tie-breakers and projection with the module.
Offset pages are not snapshots; a future cursor API should expose its different semantics.
Use the [criterion pagination implementation](../../hiring/03-criterion-authoring-implementation.md#pagination)
and the [shared assistant package](../../../packages/assistant/README.md) as examples, rather than
introducing universal repositories or a business workflow superclass.

These are handoff proposals, not delivered Gloaming APIs. No sibling repository was modified.
