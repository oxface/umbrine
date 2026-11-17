# Umbrine product

Umbrine is a planned company-operations SaaS for software product companies and IT services/outsourcing companies, adaptable to other organizations. Its initial product direction covers company-side hiring, employee development, mentoring and performance reviews, supported by people and project context. The repository includes the platform foundations and a working interviewer-focused Hiring slice, which is open for real-world acceptance. The [delivery map](coverage.md) distinguishes implemented behavior from broader planned capabilities.

## Purpose and priorities

The current priority is essential platform/organization and basic people support, followed by company-side Hiring and then Growth, under the [v1 priority and scope pass](release-scope.md#v1-priorities-and-scope-definition). The founder already uses Folio's hiring support and wants to exercise roadmap and performance-review workflows with their own data and mentees. A person should be able to understand their development needs, plan activities, record practical experience and evidence, and receive an approved assessment through a repeatable review process.

[AI assistance](platform/02-ai-assistance.md#product-role) is a core product differentiator and a first-release requirement, including the first usable Hiring and Growth workflows. Design assumes most users will use AI, at least for drafting, as part of their regular work. Drafting includes [structured business records and related items](platform/02-ai-assistance.md#structured-drafting) as well as text. [Release scope](release-scope.md#required-ai-workflows) records the required workflows and remaining feature-depth choices; additional use cases require separate scope decisions.

A minimal people and projects capability should come early. It should record people, internal and customer projects, project memberships and project roles. Mentoring relationships can span project assignments and belong to the development workflow. Broader [staffing and allocation](projects/02-staffing-and-allocation.md) can follow later; its foundational business direction is recorded, with focused design still outstanding.

[Auditability and full business history](platform/02-shared-conventions.md#business-audit) are cross-cutting product priorities for all business objects and processes.

The founder is a software engineer who also serves as team lead and architect on some assignments and works with managers. Their own development roadmap, mentoring and experience across those responsibilities provide regular product feedback. These experiences and the employer's current processes supply examples; grading systems and approval rules should remain configurable.

Within Growth and Employee Portal, the [employee–mentor objective/completion loop](growth/02-first-use-scope.md#employee-and-mentor-development-journey) remains the initial concrete journey. The [agreed Growth immediate-use goals](growth/02-first-use-scope.md) also include an end-to-end performance review and a probation simulation with the founder's current mentee. Those three journeys remain [required for the first release](release-scope.md#agreed-core-workflows); the first-use document records their feature boundary, required supporting setup and proposed simulation. The employee–mentor loop includes required [AI support for reviewing completion claims](growth/02-development.md#ai-assistance).

The initial pilot is the founder testing the application with help from agents. External customer trials are expected later, likely when much or all of v1 is implemented. Those trials use the agreed demo-organization flow, with inference allowance explicitly granted by the founder through Operator. An early recruited-customer pilot is not a prerequisite for the first implementation slices. Self-registration and self-service creation of regular organizations are required under the [first-release foundation scope](release-scope.md#foundation-for-the-first-useful-workflows).

## Adoption

Engineering/development managers and mentors are likely initial champions. People/HR or company leadership are expected to support broader adoption. These describe expected adopters, not additional approval requirements for registration.

Customers can adopt selected capabilities alongside existing systems without migrating unrelated company operations. Each chosen workflow must make its required supporting data and dependencies explicit. [Shared ownership and capability controls](platform/02-organizations-and-access.md#independent-capability-controls) apply throughout gradual adoption; exact core contents and commercial bundles remain undecided.

## Product areas

| Area | Purpose |
| --- | --- |
| [Platform](platform/01-overview.md) | Shared organization, access, availability and interaction behavior |
| [Employee Portal](employee/01-overview.md) | Organization/application navigation and personal work |
| [Organization](organization/01-overview.md) | Customer organization administration, capability settings and structure management |
| [Personnel](personnel/01-overview.md) | People management, employment relationships and restricted HR information |
| [Projects](projects/01-overview.md) | Project/customer context and dated participation |
| [Growth](growth/01-overview.md) | Development, mentoring and approved reviews |
| [Hiring](hiring/01-overview.md) | Company-side interview coordination and assessment, informed by Folio |
| [Time Reporting](time-reporting/01-overview.md) | Project/article reporting of work and absence, project review, overtime authorization and monthly finalization |
| [Operator](operator/01-overview.md) | Internal Umbrine administration and authorized customer support |

Application boundaries describe user experiences; they do not settle backend module boundaries or commercial packages. [Domain vocabulary](domain.md) defines the shared concepts, and each area documents its own ownership and dependencies.

## Expansion opportunities

- CVs and customer-specific profiles, curated from project work, skills, achievements and approved review outcomes. CVs are employee-curated outputs; the [technology-experience direction](growth/02-development.md#technology-knowledge-and-experience) describes additional reusable source material. Detailed design is deferred.
- [Project Excellence](projects/02-project-excellence.md): advisory reviews of project practices, including security and AI adoption, with evidence, findings and follow-up improvements.
- Broader recruiting coordination and candidate-facing Hiring capabilities beyond the initial assessment workflows.
- Learning, courses and certifications, potentially for external users.
- Service desk workflows.

Learning/courses/certifications and Service desk have the lowest priority given their limited current value relative to the expected work.

These are expansion opportunities, not requirements for the first release. Application names and final module boundaries remain open.

Compensation, payroll, accounting and finance are outside the initial scope. Finance, payroll and accounting have no current delivery commitment; any future inclusion requires a separate scope decision.

A general workflow builder, general report builder, cross-application search, broad document-management system and automatic external business-data synchronization are not selected. Detailed exclusions live with their owning slices.

## Delivery context

Deployment will wait until the [agreed release baseline](release-scope.md) is complete, covering practical administration and useful business flows including mentoring, performance review and probation. Observable completion checks remain under review. The [selected immediate-use priorities](growth/02-first-use-scope.md) guide focused design without making implementation order a product commitment or establishing a smaller deployed release.

Umbrine will consume Gloaming's reusable .NET libraries and modular monolith application guidance. The [architecture slice](architecture/index.md) owns technical direction; [naming](naming.md) records the former Rootbolt/modulith-foundry names. Folio's retained implementation is reference material for [Hiring integration](hiring/02-v1-scope.md).

The [delivery map](coverage.md) distinguishes implemented foundations, Hiring acceptance and future product scope. Hiring feature work is complete for the current interviewer loop; real-world acceptance remains open before expanding it.
