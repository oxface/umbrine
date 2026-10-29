# Repository, stack and module architecture

Starting direction unless explicitly marked as a candidate. See [ADRs](index.md#decisions) for rationale and [research status](research/03-research-status.md) for unresolved shared-project work.

## Application and delivery shape

Umbrine begins as a SaaS modular monolith consuming selected Gloaming libraries and its modular monolith application patterns. The former modulith-foundry checkout is now Gloaming; see [naming](../naming.md). Self-hosting is not an initial commitment. Separate workers, replicas and eventually separate persistence for busy modules provide scaling options before service extraction. Event sourcing is chosen per aggregate; ordinary persistence remains equally valid. The [readiness review](research/03-gloaming-readiness.md) records the current library contracts and scaffolding guidance.

Use one Umbrine monorepo so application, module, UI and deployment changes can be understood together. Gloaming retains an independent lifecycle from Umbrine. Start with native .NET solution files and pnpm application workspaces. The C# development AppHost lives in `orchestration/local` with an independent npm-locked Aspire CLI; future publishing/E2E hosts can live alongside it. Evaluate Nx when concrete build/dependency needs justify it. CODEOWNERS and CI selection should follow meaningful ownership and dependencies. A monorepo does not require one deployment artifact.

The starting frontend stack is React, TanStack Router, TanStack Query, Tailwind and shadcn components using Base UI, with shared components across separate applications. React Compiler is enabled in the Vite build; `@umbrine/ui` owns shadcn Base UI controls/theme, while `@umbrine/app-shell` owns layout composition. See the [implementation record](implementation/03-foundation-implementation.md#tooling-and-api-contracts) for package/configuration details. Zustand is optional for client state that needs it. Select compatible package versions when adopting the stack. Runtime microfrontend composition and a separately deployed BFF per application are not selected. A common customer backend and public origin can serve several frontends initially; separate audience applications do not require separate backends. The Operator host remains distinct.

Combining related user experiences does not combine backend modules or persistence ownership. Applications targeting distinct audiences must remain separate rather than one application adapting into Operator, Employee, Hiring candidate or Course applicant modes. Current customer application boundaries are defined in the [product areas](../product.md#product-areas). Application groupings may evolve through merge/split decisions before or after v1 while preserving business ownership.

**Tooling references, checked 16 October 2026:** [shadcn Base UI support](https://ui.shadcn.com/docs/changelog/2026-01-base-ui), [TanStack Router/Query example](https://tanstack.com/router/latest/docs/framework/react/examples/basic-react-query), [pnpm workspaces](https://pnpm.io/workspaces/) and [incremental Nx adoption](https://nx.dev/docs/kb/adding-to-monorepo). These provide integration/adoption references for the selected starting stack and possible later Nx adoption; compatible package versions and the concrete composition still need implementation validation.

## Modules, contracts and hosts

Preserve strict module persistence ownership even where applications combine features. Each module owns its persistence model, writes and migrations; peers consume Contracts or deliberately maintained read models instead of accessing its private tables/entities. Separate native contexts and schema ownership can share the initial PostgreSQL deployment without becoming one shared domain model. Keep cross-module coordination explicit and architecture checks aligned with that ownership. These choices preserve useful extraction seams; they do not promise that later service extraction will be effortless.

The agreed starting module layout is `{Module}` plus `{Module}.Contracts`. Contracts expose selected cross-module or host-facing use cases, immutable inputs/results and integration messages where needed. Keep EF entities, persistence access, HTTP types and private domain implementation out of Contracts. Peer modules reference Contracts rather than implementations. Do not publish every internal operation merely to populate the Contracts project.

Start with thin host-owned HTTP endpoints under `Endpoints/{Module}`, consuming module Contracts. A small `{Module}Endpoints` entry point composes endpoint classes grouped by related behavior; do not require a file per route. This matches the current Foundry sample. Modules own business decisions; hosts own HTTP adaptation, authentication, tenant establishment, antiforgery and deliberate exposure of routes for their audience. Resource authorization must also hold for other admitted callers, rather than relying solely on HTTP checks. The customer and Operator hosts compose only their intended endpoints. Module-owned endpoint registration is feasible, but is not required by the two-project layout; reconsider locality or a separate HTTP adapter project only if implementation warrants it.

Hosts reference implementation assemblies for explicit dependency registration, persistence/provider setup and composition. Keep concrete business implementations internal where practical, exposing narrow registration entry points. Referencing an assembly does not make its internal types directly accessible in ordinary C#. Public persistence/composition helpers still need a usage policy. Gloaming demonstrates ArchUnitNET checks that keep host business endpoints on Contracts and forbid peer-implementation dependencies, with deliberate composition/setup exceptions. Adapt those policies rather than freezing all host code or adding a custom module loader. The [26 October review](research/03-gloaming-readiness.md#verification-record) reran its architecture suite; Umbrine must establish its own checks.

The [26 October review](research/03-gloaming-readiness.md) checks the current Gloaming revision and package-based consumption. Pin the actual adopted snapshot and source revision; use its modular monolith patterns to establish hosts, a finite Migrator, module Contracts and one protected business operation. Those patterns are document-driven scaffolding guidance, not an installable generated template. Umbrine's own architecture and acceptance checks remain part of implementation.

## AI execution and workflows

Use Microsoft Agent Framework for agents, native tools, context/history providers, graph
execution, typed human input and checkpoints. Compose providers through `IChatClient`; keep
domain prompts, validation and business effects in the owning module. Microsoft's evaluation
libraries provide deterministic/judge contracts and standard reports.
[ADR 0009](adr/0009-use-microsoft-agent-framework.md), [pinned API research](research/03-agent-framework-research.md)
and [the implementation guide](implementation/03-inference-evals-implementation.md) own rationale, framework
mechanics and delivered proof. Choose Microsoft's durable hosting integration when introducing
distributed long-lived execution; native in-process checkpoints alone do not provide that host.

## Messaging and event streaming

Kafka is the first choice for all Umbrine message-broker and event-streaming activities wherever those transports are needed. Use native Kafka locally and plan for managed production hosting. Hands-on learning and the retained-stream/replay model motivate this choice; [ADR 0007](adr/0007-kafka-for-messaging-and-event-streaming.md) records the alternatives and trade-offs.

The managed provider, production tier, client/middleware, topic/consumer topology, retention and replay/bootstrap contracts remain open. Confluent Basic is a potentially inexpensive provider/tier candidate, subject to actual limits and regional pricing. [Options evidence](research/03-messaging-options-research.md) and [cost scenarios](research/03-messaging-cost-research.md) support those implementation choices. Share Groups and a Kafka telemetry buffer remain optional capabilities to assess when needed. Business audit and per-aggregate event sourcing retain their [separate persistence responsibilities](03-inference-and-data.md).

## Development proof and open work

Development should exercise competing workers, leases, failure recovery and load testing, and eventually explore extracting one module into a separate service. These are validation directions, not completed proof or a requirement for early service extraction.

Detailed DDD shape, module interfaces, consumer packaging, frontend package versions/composition and build/CI task wiring remain under design. The [structure/Personnel ownership split](../organization/02-behavior.md#organization-structure) and [Projects ownership of teams/membership and project assignments](../projects/02-behavior.md#team-and-individual-participation) are agreed business boundaries; their packaging/contracts and remaining cross-area associations still need focused design.
