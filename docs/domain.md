# Shared domain vocabulary

Use these terms across Umbrine. Context-specific definitions live with their owning slices; a shared word does not establish shared business ownership or equivalent assessment meaning.

## Language

**Application**:
A user-facing Umbrine experience organized around related work or an audience, such as Growth or the employee application. It may present capabilities supplied by several modules.
_Avoid_: Tool or Portal as a separate architectural concept

**Module**:
An Umbrine backend business implementation with explicit ownership and contracts for its consumers. It may supply behavior in several user-facing applications, and its boundary does not determine commercial packaging.

**Capability**:
A product function made available wherever appropriate in Umbrine, such as performance reviews, mentoring or leave requests. Its availability is distinct from which application presents it.

**Organization**:
The independently administered company or organizational space using Umbrine. A company normally uses one organization but may choose several.

**Slug**:
A readable address name used to find an organization or another addressable business object. It is separate from the object's display name and stable identity. [Organization address rules](platform/02-organizations-and-access.md#organization-addresses) define the first implemented use.

**Address alias**:
A previous slug that continues to lead to the same object after its current address changes. Knowing an address does not grant access to its object.

**Application user**:
A stable Umbrine account that can exist without any organization memberships or belong to one or several organizations. It is distinct from a Personnel record and a login identity.

## Context vocabulary

| Context | Vocabulary |
| --- | --- |
| [Platform](platform/01-domain.md) | Drafts, Handbook, external identities, memberships, administration, permissions and availability |
| [Organization](organization/01-domain.md) | Organization application, organizational units and locations |
| [Personnel](personnel/01-domain.md) | People, jobs, positions, HR assignments, confirmed skill levels, onboarding/offboarding, affiliations/reporting, probation and PIPs |
| [Projects](projects/01-domain.md) | Customer accounts, projects, teams, participation and allocation |
| [Growth](growth/01-domain.md) | Skills, job profiles, experience, roadmaps, mentoring and performance reviews |
| [Hiring](hiring/01-domain.md) | Candidates, assessment definitions, interviews and progression |
| [Time Reporting](time-reporting/01-domain.md) | Reported time, time entries, project-specific reporting articles, weekly targets and overtime |
| [Operator](operator/01-domain.md) | Customer-support sessions and approval authority |

Employee, Personnel and Growth application descriptions live in their [overviews](index.md#slices). An application can display another module's records without acquiring ownership of them. Specific ownership proposals remain marked as proposals in behavior documents.

Hiring assessment criteria and Growth skills have separate meanings. Qualify ambiguous uses of account and role according to the context glossaries.
