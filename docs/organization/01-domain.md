# Organization vocabulary

The Organization application presents customer administration and structure. It is distinct from the Organization entity defined in the [shared vocabulary](../domain.md).

## Language

**Organization application**:
The customer-facing workspace for organization administration, organizational structure and Handbook content management, distinct from Employee Portal, Personnel and internal Operator.

**Organizational unit**:
A subdivision such as a department or business unit within an organization. Its containment relationships are distinct from work locations, project participation and individual reporting relationships.

**Location**:
A named place used by the organization to describe where work or people are based.

Teams are defined in [Projects vocabulary](../projects/01-domain.md). People and reporting relationships are defined in [Personnel vocabulary](../personnel/01-domain.md); admission and availability terms in [platform vocabulary](../platform/01-domain.md).

## Organization and people terminology

Organizational unit is the neutral umbrella. Departments and business units are not universal
synonyms: explore both classifications and their relationships in the future Structure slice.
Organization owns unit/location definitions, Personnel owns dated affiliations and reporting
relationships, and Projects owns customer accounts, projects, teams and assignments.

Personnel remains the module name; HR responsibility remains an explicit employee-specific
relationship. People Partner is an organization-defined responsibility or job title. Access roles can bundle
its business permissions; recording a title alone grants neither permissions nor responsibility for every employee. Renaming a title does not
change permission identifiers or the meaning of the relationship.
