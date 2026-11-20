# Delivery status and remaining scope

This is the current coverage map. Owning specifications define behavior; implementation documents
explain mechanisms. An implemented feature still needs its applicable manual and production proof.

| Slice | Current delivery boundary | Next evidence or scope |
| --- | --- | --- |
| Foundation / Organization | Accounts, organization slugs/aliases, invitations/email worker, memberships, grants/roles, shared shell and portals | Azure/Entra, deployment, recovery and production operations remain unverified; organization hierarchy is future scope |
| Product Help | [Public Markdown portal](platform/02-product-help.md), cross-module search/topic filters, stable article/section links and shared header/contextual controls | Hosted desktop/mobile and cross-portal browser acceptance pending; grow guides from user feedback |
| Personnel | Independent person records/drafts, account linking, responsible-HR assignments, history and [probation with a supporting Growth review](personnel/03-probation-implementation.md) | Founder and mentee probation acceptance remains open. Onboarding/offboarding, PIPs and absence workflows remain specified |
| Hiring | Standalone assisted interviewer loop, Opening workflow templates, stage-scoped interview preparation and approval, and confirmed-hire handoff to Personnel | [Interviewer-loop acceptance](hiring/02-v1-acceptance.md) and [workflow pilot acceptance](hiring/02-recruiting-workflow-proposal.md#acceptance-for-this-slice) remain open |
| Operator | Separate workforce identity/host, organization lookup and installation/organization inference policies | Organization activation/suspension, production directory/authority setup, customer support and commercial entitlements remain future work |
| Growth | [Framework](growth/03-framework-implementation.md), [roadmaps/objective review](growth/03-roadmaps-implementation.md), [mentoring](growth/03-mentoring-implementation.md), [historical sources](growth/03-historical-assessment-implementation.md), [experience/XP](growth/03-practical-experience-implementation.md), [native PPR](growth/03-performance-reviews-implementation.md) and [private assistance/coverage](growth/03-assistance-implementation.md) | Desktop/mobile regression covers the development/PPR loop, bulk XP preparation, report freshness and approved results. Bounded live coverage evaluations/calibration provide evidence for those checks; usefulness across all assistants remains unestablished. Real-life acceptance is deferred until a suitable case is available, such as the founder's own roadmap. [First-use scope](growth/02-first-use-scope.md) retains the unimplemented release requirements and DEV/REV/PRB acceptance cases |
| Projects | Agreed accounts/projects, teams, staffing/allocation and project excellence | Module implementation remains future work |
| Time Reporting | Agreed reporting, overtime, deadlines/month closure and corrections | [Business acceptance](time-reporting/02-v1-acceptance.md); implementation remains future work |
| Employee Portal | Navigation, personal work and Handbook ownership specified | Dedicated portal and business flows remain future work |

## Hiring acceptance boundary

The founder has accepted several individual authoring/preparation results. The complete real-world
interview → assessment → publication/copy flow remains open until an actual interview is available.
The overlapping/conflicting .NET versus fullstack/AI checklist scenario is also pending manual
acceptance. Synthetic tests/evals are useful evidence, not a substitute for those uses.

## Cross-cutting readiness

- [Architecture](architecture/index.md) owns identity, isolation, business audit and delivery mechanisms.
- [Testing and performance](architecture/03-testing-and-performance.md) owns test scope, resource
  attribution and bounded native k6 workflows. Initial synthetic measurements are available;
  production capacity and latency SLOs remain unestablished.
- [Operations](architecture/03-operations.md) owns production hosting/recovery. Local OIDC, containers
  and successful test runs do not establish Azure/Entra or managed-broker readiness.
- Kafka remains the selected transport direction. Concrete production topology, retention, client
  integration and replay/side-effect contracts remain design work, not implemented messaging coverage.
- [Business content](platform/02-data-and-content.md) owns imports, exports, provenance and retention.

Do not retain completed handoffs, dated implementation plans or test-run diaries as current
requirements. Preserve adopted decisions in their owning specification or ADR; Git retains history.
