# Organization and people terminology

Primary-source check, 28 October 2026. These findings clarify terminology; they do not add
organization hierarchy, configurable vocabulary or HR workflow implementation to this slice.

## Departments and business units

Oracle's [enterprise structure overview](https://docs.oracle.com/en/cloud/saas/human-resources/faipb/overview.html)
uses divisions, business units and departments together. Its [organization model](https://docs.oracle.com/en/cloud/saas/human-resources/fapus/hcm-organizations-for-the-us.html)
represents business units and departments as classifications of organizations. This supports
modelling their meanings explicitly rather than treating Business Unit as a universal modern
rename of Department. It is one ERP's model, not a compulsory hierarchy for every company.

Umbrine already uses **organizational unit** as the neutral umbrella. Organization owns unit
and location definitions; Personnel owns dated affiliations/reporting relationships. Projects
owns customer accounts, projects, teams and individual assignments. These relationships need
not form one universal tree. Existing owning-department rules remain agreed behavior; choosing
unit classifications, terminology customization and detailed hierarchy constraints remains design
for the Organization Structure slice.

The next Structure discussion should explicitly explore both departments and business units,
including when each is useful and how they relate. This is a recorded design topic, not a
commitment to require both classifications for every customer organization.

## HR and People Partner

CIPD's [business-partnering factsheet](https://www.cipd.org/uk/knowledge/factsheets/business-partnering-factsheet/)
notes People Partner as a title used by some organizations and describes several partnering
models. Its [HR business partner role](https://www.cipd.org/uk/the-people-profession/careers/roles/hr-business-partner/)
describes partnering with leaders and managers, often for a particular business area; the balance
between strategic and operational work varies with organization size.

The recommendation is to retain **Personnel** for the module and **HR responsibility** for the
existing employee-specific relationship. People Partner can be an organization-authored role or
job title without redefining the entire HR function or changing permissions. A future configurable
display label must preserve the underlying relationship's meaning. No blanket terminology rename
has been selected here.

At the current stage, adopting the **People Partner** title means naming an organization-defined
business role or job title. A role can bundle the relevant permissions, while employee-specific
HR assignments remain explicit and separate. Neither the title nor role membership automatically
makes someone responsible for every employee. Renaming product-wide labels or dividing HR
responsibility into more specialized relationships would require a separate product decision.
