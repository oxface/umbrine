# UI/UX research and component adoption review

Research baseline: `ef3cd60`, before the subsequently approved UI adoption. The recommendations and inventory below describe that baseline. Current implementation is documented in [the shared UI contracts](../../docs/architecture/03-ui-and-calendar.md#contextual-record-editing) and the owning feature guides.

13 November 2026. This report records the research and recommendations before the implementation follow-up. These notes are kept outside the canonical documentation index because they describe an investigation and proposed work, not delivered contracts.

## Findings

There are good additional uses for contextual editing, particularly historical assessments, target profile requirements, skill rubrics and Hiring requirements. Several Hiring screens already have summary tables but render their selected editor below the table; a responsive detail pane would preserve more useful context.

Tabs and searchable dropdowns are already common. The next step should improve their shared behavior and address specific gaps, rather than repeat the same migration everywhere. One concrete selection problem needs attention: the Growth profile requirement picker loads only the first 25 skills and then excludes existing requirements locally, so it can appear to have no choices while eligible skills exist on later pages.

Separate three surfaces: full record pages for substantial authoring, contextual inline panes for simultaneous comparison, and modal sheets for bounded focused edits. The shadcn Sidebar is an application-navigation composition, not the component to use for every right-hand form.

## Reports

<!-- prettier-ignore -->

| Report | Scope |
| --- | --- |
| [Modern UI/UX patterns](patterns.md) | Primary-source guidance and research on tabs/disclosure, pages/panes/dialogs, selection, operational collections, feedback, accessibility, drafts, deep links and human review of AI proposals. Separates standards, design-system guidance, research evidence and our recommendations. |
| [Complete shadcn Base UI component review](components.md) | Component-first investigation of all 66 entries in the current component catalogue, followed separately by the 21 AI Elements patterns and supporting utilities. Each entry records a concrete Umbrine fit, existing coverage or a reason to defer/avoid it. Checks actual dependencies rather than assuming every Base-style component is a Base UI primitive. |
| [Command presentation](actions.md) | Primary and overflow actions, concise labels and icons, accessibility, and the system-wide command inventory. |
| [Code audit and adoption plan](adoption.md) | Specific Growth, Hiring, Personnel, Organization and Operator candidates; existing patterns to retain; combobox findings; shared tab/panel behavior; proposed implementation order and verification tasks. Links to the owning code. |

The [official component catalogue](https://ui.shadcn.com/docs/components) is the catalogue boundary for this review. Future-module examples are labeled as future opportunities, not claims that those flows already exist.

## Suggested first increment

1. Fix remote selection completeness and consistent loading/error/empty behavior, starting with Growth requirements and the Hiring opening-type picker.
2. Establish consistent tab URL/state handling and contextual-panel dismissal, actions and focus behavior.
3. Apply those patterns to historical assessments and editable profile requirements; then compact skill rubrics and Hiring requirements.
4. Evaluate desktop list/detail and resizable panes in blueprint sections and findings editors, preserving their existing tables and assistant workspace.

Useful component additions include Empty, Skeleton, Tooltip, Resizable, appropriately scoped Accordion, and selected AI proposal/source compositions. The exhaustive report also records components with no present fit; availability alone is not a reason to introduce a new workflow or dependency.

No browser sessions or Aspire hosts were started or stopped for this research. No agent orchestration, data model, database content or application implementation was changed. The existing Git review snapshot is preserved; these research files remain unstaged.
