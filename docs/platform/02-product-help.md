# Product help and workflow guidance

## Global Help delivery

The Help frontend supplies one public reader and searchable catalogue, reachable from every customer portal.
People can browse workflows across Organization, Personnel, Employee, Projects, Time Reporting,
Hiring and Growth in that same place;
module groupings and filters organize the guides. Help does not depend on selecting an organization.
Contextual question-mark controls link to that common destination and the relevant article/section.

This is a separate frontend from Growth objective assistance and the delivered
[Growth assignment model](../growth/02-development.md#roadmap-assessor-simplification).
`apps/help` owns public routes and the common Markdown corpus. It reuses the shared reader,
heading transform, controls and theme. Canonical article addresses are `/{module}/{article}`
with stable section anchors, such as `/growth/planning#help-baseline`. The corpus includes
getting-started guides, organization structure and Handbook maintenance, Personnel affiliations,
employee leave, project setup, and the reporting cycle from submission to closure and corrections.
The shell exposes the same Help destination on customer and workforce sign-in/selection screens.
The public portal has no session, organization lookup, API proxy or backend readiness dependency.
Hosted browser acceptance remains pending; extend the experience from user feedback.

Umbrine supplies this product guidance. It is distinct from the customer-authored
[Handbook](../employee/01-overview.md) and from architecture/setup documentation for developers.
Help describes delivered workflows and labels future capabilities explicitly. Publishing help
does not grant permissions, assign business responsibilities or perform a workflow action.

## Reading and contextual entry

Provide a Help entry in every customer application's shared shell, including before organization
selection. All entries reach the same global reader and catalogue, using the normal theme,
responsive layout and accessible shared components. Articles have clear workflow titles,
an article index and an on-page contents list. Start with a simple searchable article index;
a separate search service, documentation deployment and customer authoring interface are outside
this slice. Long guides are split by task rather than becoming one large form or accordion.

Business pages expose a small question-mark control beside the page or section heading.
Its accessible name and focus/hover label identify the subject, such as **Help with objective
assessment**. The initial control opens the relevant article and section in a new tab, preserving
the source page's current edits. Its label announces the new tab. A brief
in-place explanation can be added when feedback calls for it. It must remain useful with a
keyboard and on touch screens.
Avoid adding an indistinguishable icon to every field; use field-level help for concepts that
need their own explanation, such as starting levels or the development planning window.

Contextual destinations are explicit article/section identifiers supplied by the owning feature,
not inferred from titles or URL substrings. Full-page Help supports direct links, cold loads,
same-page section navigation and browser back/forward. Preserve stable targets when headings
are renamed or translated. Missing articles or anchors have a useful recovery path to the Help
index. A page's unsaved-change guard continues to govern navigation; reading a quick reference
must not discard the current form, side-panel edits or private assistant conversation.

## Article content and ownership

Write articles as repository-owned `.md` files in the shared Help corpus, organized by locale and
owning application or shared topic under `apps/help/src/features/help/content/en/`. Business modules own the accuracy of their guides; users browse
one catalogue. UI labels remain in the normal translation resources; article prose is not stored
as arrays of translated strings in component code. English remains the initial language, with
the shared locale/fallback policy applying when other article languages are introduced.

Each workflow article explains:

- The desired outcome and the participant responsible for each step.
- Required organization membership, Personnel links, relationships and business permissions.
- The actual navigation and commands, including what saving, applying, submitting and deciding mean.
- Observable statuses, return/resubmission paths and common reasons an action or person is unavailable.
- What the workflow establishes and its limits, especially human acceptance versus confirmed proficiency.
- Related workflows through stable links rather than repeated, diverging setup instructions.

The global slice starts with Organization invitations/membership and permission roles,
Personnel applied profiles/account links, Growth framework/targets/starting levels,
mentor/readership/assessor setup, roadmap history/planning/objectives, agreement/completion,
coverage and assistant privacy, plus the existing Hiring preparation/interview/assessment journey.
The shared components
accept application-owned articles and links; there is no fixed topic enumeration or article count.
New workflow pages follow the same contextual-link pattern.

Articles use generic examples rather than live customer data. Viewing a guide does not require
the business capability it explains; following a link to a protected operation still does.
Do not embed private assistant dialogue, HR information, credentials or tenant-specific grants
in the static help bundle. Keep customer-facing and workforce-only guide discovery separate.

## Acceptance

- Open **Help** from any customer portal, including without an organization selection, and reach
  the same catalogue containing all delivered modules' workflows.
- Use a page's question-mark control to reach the relevant guide/section in that global reader.
- Follow account setup, mentoring and objective review with two ordinary linked accounts,
  using the documented commands and explicit business permissions. The coordinator assigns assessors once per roadmap; admitted users work with objective titles.
- Understand who may make a decision, whether another assessor must also act, and what AI coverage means.
- Read and navigate guides on desktop/mobile with keyboard focus and accessible control labels.
- Detect missing/duplicate article identifiers, broken contextual destinations and invalid internal
  links during verification. Test actual heading targets, including renamed/duplicate headings,
  cold navigation and the application's scroll container.
- Keep help aligned with changed behavior in the same implementation change; unfinished behavior
  remains clearly labeled rather than being presented as available.

[Frontend help composition](../architecture/03-ui-and-calendar.md#markdown-workflow-help)
records the renderer recommendation, engine comparison and source references.
