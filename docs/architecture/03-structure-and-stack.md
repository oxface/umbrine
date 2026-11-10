# Repository, stack and module architecture

Starting direction unless explicitly marked as a candidate. See [ADRs](index.md#decisions) for rationale; [delivery status](../coverage.md) tracks unresolved work.

## Application and delivery shape

Umbrine begins as a SaaS modular monolith consuming selected Gloaming libraries and its modular monolith application patterns. The former modulith-foundry checkout is now Gloaming; see [naming](../naming.md). Self-hosting is not an initial commitment. Separate workers, replicas and eventually separate persistence for busy modules provide scaling options before service extraction. Event sourcing is chosen per aggregate; ordinary persistence remains equally valid. The [foundation guide](implementation/03-foundation-implementation.md) records the current package/adoption and host composition.

Use one Umbrine monorepo so application, module, UI and deployment changes can be understood together. Gloaming retains an independent lifecycle from Umbrine. Start with native .NET solution files and pnpm application workspaces. The C# development AppHost lives in `orchestration/local` with an independent npm-locked Aspire CLI; separate E2E/evaluation hosts exist alongside it; publishing hosts remain future scope. Evaluate Nx when concrete build/dependency needs justify it. CODEOWNERS and CI selection should follow meaningful ownership and dependencies. A monorepo does not require one deployment artifact.

The starting frontend stack is React, TanStack Router, TanStack Query, Tailwind and shadcn components using Base UI, with shared components across separate applications. React Compiler is enabled in the Vite build; `@umbrine/ui` owns shadcn Base UI controls/theme, while `@umbrine/app-shell` owns layout composition. See the [implementation record](implementation/03-foundation-implementation.md#tooling-and-api-contracts) for package/configuration details. Zustand is optional for client state that needs it. Select compatible package versions when adopting the stack. Runtime microfrontend composition and a separately deployed BFF per application are not selected. One customer backend supports separately served frontends; public ingress is a deployment concern. Distinct audience portals do not each require another backend. The Operator host remains distinct.

Combining related user experiences does not combine backend modules or persistence ownership. Applications targeting distinct audiences must remain separate rather than one application adapting into Operator, Employee, Hiring candidate or Course applicant modes. Current customer application boundaries are defined in the [product areas](../product.md#product-areas). Application groupings may evolve through merge/split decisions before or after v1 while preserving business ownership.

**Tooling references, checked 16 October 2026:** [shadcn Base UI support](https://ui.shadcn.com/docs/changelog/2026-01-base-ui), [TanStack Router/Query example](https://tanstack.com/router/latest/docs/framework/react/examples/basic-react-query), [pnpm workspaces](https://pnpm.io/workspaces/) and [incremental Nx adoption](https://nx.dev/docs/kb/adding-to-monorepo). These provide integration/adoption references for the selected starting stack and possible later Nx adoption; compatible package versions and the concrete composition still need implementation validation.

## Modules, contracts and hosts

Modules own domain rules, EF contexts, schemas, migrations and module provisioning. Public Contracts
projects expose permission-aware application operations without HTTP/persistence dependencies.
Hosts explicitly compose selected modules, endpoint adapters, setup and infrastructure. Cross-module
operations use contracts; architecture tests protect the dependency rules.

Gloaming supplies reusable mechanisms through the retained immutable packages and locked versions
described in the [foundation guide](implementation/03-foundation-implementation.md#package-distribution-and-ci).
Umbrine owns admission, authorization, business invariants and consumer integration proof.

## AI execution and workflows

Use Microsoft Agent Framework for agents, native tools, context/history providers, graph
execution, typed human input and checkpoints. Compose providers through `IChatClient`; keep
domain prompts, validation and business effects in the owning module. Microsoft's evaluation
libraries provide deterministic/judge contracts and standard reports.
[ADR 0009](adr/0009-use-microsoft-agent-framework.md), [pinned API reference](implementation/03-agent-framework-api.md)
and [the implementation guide](implementation/03-inference-evals-implementation.md) own rationale, framework
mechanics and delivered proof. Choose Microsoft's durable hosting integration when introducing
distributed long-lived execution; native in-process checkpoints alone do not provide that host.

## Messaging and event streaming

Kafka is the first choice for all Umbrine message-broker and event-streaming activities wherever those transports are needed. Use native Kafka locally and plan for managed production hosting. Hands-on learning and the retained-stream/replay model motivate this choice; [ADR 0007](adr/0007-kafka-for-messaging-and-event-streaming.md) records the alternatives and trade-offs.

The managed provider, production tier, client/middleware, topic/consumer topology, retention and replay/bootstrap contracts remain open. Compare managed tiers using the actual workload and current regional quotes when deployment is selected; historical illustrative prices are not a budget. Share Groups and a Kafka telemetry buffer remain optional capabilities to assess when needed. Business audit and per-aggregate event sourcing retain their [separate persistence responsibilities](03-inference-and-data.md).

## Development proof and open work

Development should exercise competing workers, leases, failure recovery and load testing, and eventually explore extracting one module into a separate service. These are validation directions, not completed proof or a requirement for early service extraction.

Implemented modules and hosts follow the foundation guide; interfaces for future modules remain design work. The [structure/Personnel ownership split](../organization/02-behavior.md#organization-structure) and [Projects ownership of teams/membership and project assignments](../projects/02-behavior.md#team-and-individual-participation) are agreed business boundaries; their packaging/contracts and remaining cross-area associations still need focused design.

## Extraction and resource pressure

Retain the modular monolith. Existing verification OOM incidents concern the shared VM and/or
whole E2E scope, including frontend tooling, browser and containers; they do not establish a
Hiring API memory leak or independent scaling requirement. One measured full preparation journey
peaked at 5.29 GiB for the entire test scope, not one backend process.

Before extraction, measure API RSS/managed heap, allocations, CPU, database waits and workload
concurrency separately in Release mode. Use bounded worker/inference concurrency and narrower
test compositions where measurements justify them. A separate worker is a deployment option
without making Hiring a separate business service.

Revisit service extraction for demonstrated independent scaling, deployment/failure isolation or
team ownership needs. Include remote authorization/Personnel contracts, transaction/outbox
semantics, operational overhead and data ownership in that decision. Splitting processes is not
an established remedy for shared test-host pressure. See [testing and performance](03-testing-and-performance.md).
