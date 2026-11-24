# Organization vocabulary

The Organization application presents customer administration and structure. It is distinct from the Organization entity defined in the [shared vocabulary](../domain.md).

## Language

**Organization application**:
The customer-facing workspace for organization administration, organizational structure and Handbook content management, distinct from Employee Portal, Personnel and internal Operator.

**Organizational unit**:
A subdivision such as a department or business unit within an organization. Its containment relationships are distinct from work locations, project participation and individual reporting relationships.

**Department**:
An organizational unit typically responsible for a function, such as Finance or Engineering.

**Business unit**:
An organizational unit typically responsible for an operating division or line of business.

**Unit lead**:
The person accountable for an organizational unit during a dated assignment. The displayed title can reflect the organization's terminology, such as Department Manager or Head of Consulting.

**Location**:
A named place used by the organization to describe where work or people are based.

Teams are defined in [Projects vocabulary](../projects/01-domain.md). People and reporting relationships are defined in [Personnel vocabulary](../personnel/01-domain.md); admission and availability terms in [platform vocabulary](../platform/01-domain.md).

## Organization and people terminology

Organizational unit is the umbrella for departments and business units. Either kind can stand
alone or sit under another unit. Organization owns unit/location definitions and unit lead
schedules. Personnel owns person identities, dated affiliations and reporting relationships.
Projects owns customer accounts, projects, teams and assignments.

Personnel remains the module name; HR responsibility remains an explicit employee-specific
relationship. People Partner is an organization-defined responsibility or job title. Access roles can bundle
its business permissions; recording a title alone grants neither permissions nor responsibility for every employee. Renaming a title does not
change permission identifiers or the meaning of the relationship.
