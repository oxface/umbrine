# Absence classification in time reporting

Evidence checked **17 October 2026** against published first-party product documentation. These are version-bounded observations and design interpretation, not implemented Umbrine behavior, an accounting standard or a market-prevalence survey. Deltek 7.2 is a specific documented version, not a claim about its latest release.

## Observed product patterns

| Product | Documented behavior | What this establishes |
| --- | --- | --- |
| Odoo 19.0 | Its optional Time Off integration generates timesheets from validated leave, defaulting to project **Internal**, task **Time Off**. Both destinations are configurable. [Time off entries](https://www.odoo.com/documentation/19.0/applications/services/timesheets/time_off.html) | Internal project plus classification is a contemporary product pattern. Odoo tasks do not establish Umbrine article semantics. |
| Dynamics 365 Business Central | Timesheets distinguish **Absence** lines with a **Cause of Absence Code** from **Project** lines with project/task numbers. [Use time sheets](https://learn.microsoft.com/en-us/dynamics365/business-central/projects-how-use-time-sheets#create-time-sheets) | A separate absence line type/code is an alternative ERP pattern; an internal project is not universal. |
| Deltek Vantagepoint 7.2 | Default overhead projects include **Vacation**, **Sick Leave** and **Holiday**. Indirect costs collect on overhead projects and are distributed to regular projects using the chosen allocation method. [Overhead Projects](https://help.deltek.com/product/Vantagepoint/7.2/cf_overhead_projects.html) | In this accounting-oriented model, collecting absence costs separately and distributing overhead to other projects are distinct concerns. |
| Oracle Fusion Cloud 26C | Project time uses projects, tasks and expenditure types. After approval, accountants import timecards into Project Costing for costing, accounting, analysis and potentially billing. [Time and Labor with Project Costing](https://docs.oracle.com/en/cloud/saas/project-management/26c/oapjc/how-time-and-labor-works-with-project-costing.html) | Reporting and downstream financial processing are distinct steps. This source does not establish Oracle's absence classification. |

## Interpretation for Umbrine

**The immediate purpose is complete, interpretable reporting.** Under the [completeness rule](02-behavior.md#reporting-coverage-and-completeness), a 40-hour week could contain 32 hours of work and eight hours of absence: all expected capacity is accounted for, while work remains 32 hours. Client/project-work views can exclude absence without losing it from overall coverage. This is an inference from Umbrine's rules.

**The mapping supplies the reporting destination.** Given Umbrine's [project/article rule](02-behavior.md#project-and-article-attribution), the internal project provides organizational context and the article classifies the entry. Mapping an absence category to that pair makes automatic attribution consistent. Preserve the source category and paid/unpaid status; Personnel remains authoritative.

**Accounting is a possible later consumer.** Deltek and Oracle illustrate downstream costing uses. Umbrine's mapping alone specifies no general-ledger accounts, payroll calculations, billing treatment or distribution of absence costs across client projects. Those need separate financial rules; Umbrine [defers invoicing and accounting](02-behavior.md#closed-periods-and-later-adjustments).

The evidence supports contemporary ERP usage, not a required or uniquely modern accounting approach. Recognizable absence alongside work is the useful goal; reporting dimensions vary. [Behavior](02-behavior.md) remains authoritative for Umbrine decisions.
