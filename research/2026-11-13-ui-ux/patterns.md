# Task-oriented UI/UX patterns for Umbrine

Research baseline: `ef3cd60`, before the subsequently approved UI adoption. The recommendations and inventory below describe that baseline. Current implementation is documented in [the shared UI contracts](../../docs/architecture/03-ui-and-calendar.md#contextual-record-editing) and the owning feature guides.

Research date: 13 November 2026. This is a research note for discussion, not an adopted product specification or a report that proposed behavior has shipped. It complements the separate shadcn/Base UI catalogue audit: component availability and good interaction design answer different questions.

## Recommendation and evidence boundaries

Keep Umbrine's existing foundations: responsive operational collections, addressable record pages, clearly separated record sections, resumable drafts and explicit business transitions. Improve context, recovery, selection and review before changing the visual vocabulary. A sheet, accordion, command palette or AI chat is useful when it reduces a particular task's effort; being fashionable provides no evidence that it does.

The recommendations below use three distinct kinds of support:

- **Standard:** WCAG requirements, with W3C Understanding documents explaining their scope. WAI-ARIA APG supplies informative interaction guidance, not a separate WCAG conformance certificate.
- **Published guidance:** a design system's intended usage, or first-party practitioner guidance. These document experience and conventions; they do not establish universal causal improvements or Umbrine-specific user preferences.
- **Research evidence:** an original study with its task and population identified. Findings outside ERP need explicit transfer limits.

**Umbrine recommendation** labels the local inference. No user study of Umbrine was conducted for this note, and no task-time improvement is claimed. The sources were opened on the research date; numbered versions are retained where the source itself is versioned.

### Local constraints that shape these recommendations

The owning [shared conventions](../../docs/platform/02-shared-conventions.md) specify desktop-first responsive applications with usable phone viewing/requests/approvals, keyboard support, contextual eligible people selection, incomplete draft saving, explicit submission/approval/publication, and preservation of input on conflicts. The [UI contracts](../../docs/architecture/03-ui-and-calendar.md) already describe shared record tabs, draft state above panels, collection tables with mobile cards, filter/column sheets, unsaved-change protection and account/organization-scoped preferences. The [coding conventions](../../docs/architecture/03-coding-conventions.md#frontend-behavior) select shared shadcn Base UI compositions, TanStack Table and TanStack Form.

The [AI product contract](../../docs/platform/02-ai-assistance.md) defines manual and assisted editing in one workflow, explicit proposal application, stale-input handling, source visibility boundaries and human business authority. These are existing product constraints, not findings invented by external research. This report discusses their presentation only; it does not select agents, models, orchestration, evaluation infrastructure or persistence mechanisms.

The [coverage map](../../docs/coverage.md) distinguishes delivered Organization, Personnel directory/linking/HR assignments, Hiring and manual Growth capabilities from broader future Personnel, Projects and Time Reporting flows. Examples involving absent features below are prospective design illustrations, not implementation claims. Read the [documentation index](../../docs/index.md) for owning behavior before adopting a recommendation.

## 1. Choose the information structure before choosing the container

### Tabs, accordions and visible sections

**Published guidance:** GOV.UK recommends tabs for clearly separated related content that users do not need to see together, including frequent casework. It warns against using them for sequential reading and comparison. Its accordion guidance supports selective disclosure and simultaneous expansion, warns against concealing universally required content, and discourages nested disclosure. [GOV.UK Tabs](https://design-system.service.gov.uk/components/tabs/), [GOV.UK Accordion](https://design-system.service.gov.uk/components/accordion/).

**Practitioner synthesis:** NN/g describes disclosure's tradeoff between compactness and additional interaction. Its tabs guidance distinguishes in-page panels from navigation styled like tabs and highlights the discoverability cost of overflow. These are first-party guidance articles, not controlled experiments establishing a desktop or mobile winner for ERP. [NN/g: Tabs, Used Right](https://www.nngroup.com/articles/tabs-used-right/), [NN/g: Accordions on Desktop](https://www.nngroup.com/articles/accordions-on-desktop/).

**Umbrine recommendation:** select by what users must inspect together.

<!-- prettier-ignore -->
| User task | Starting pattern | Tradeoff and local example |
| ------------------------------------------- | ---------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Switch among stable facets of one record | A small set of clearly named record tabs | Profile/History or Definition/Revisions are plausible. Keep record identity, lifecycle state and important warnings above the panels. Hidden sections remain a discovery cost. |
| Read or edit a connected sequence of fields | Visible headings/fieldsets; a section index for long pages | Avoid a click before every ordinary field group. A prospective absence request should keep dates, coverage and relevant validation comprehensible together. |
| Inspect optional, independent detail | Disclosure/accordion with meaningful summaries | Prior evidence detail or an audit event's expanded metadata can fit. Keep the headline outcome visible. Long titles fit better vertically but expansion moves content. |
| Compare current and target state | Simultaneous comparison or aligned rows | Growth baseline/target/gap and current/proposed content should not require remembering another tab's values. More visible content requires stronger grouping. |
| Complete an unfamiliar dependent process | Explicit steps with an overview and return links | Use only when task dependencies justify sequencing. Repeated expert editing may benefit from a direct editor instead. |

Do not automatically convert every tab bar into an accordion on phones. First evaluate label length, active-section visibility and the ability to resume the same location. A short scrolling tab strip may suffice; a long hierarchy may need section navigation or separate pages. Preserving task meaning matters more than using identical geometry at every width.

**APG interaction contract:** tabs use an active tab in the normal tab sequence and arrow-key movement within the strip. Automatic activation is recommended only when panel display has no noticeable delay; otherwise manual activation avoids loading on every focus move. Accordion headers are buttons associated with their expanded state. [W3C APG Tabs](https://www.w3.org/WAI/ARIA/apg/patterns/tabs/), [W3C APG Accordion](https://www.w3.org/WAI/ARIA/apg/patterns/accordion/).

For Umbrine, open the relevant panel and focus its target when following an error or a section link. Retain editor state independently of panel mounting. A badge indicating an error in a hidden section helps discovery but cannot replace the linked error itself.

## 2. Match page, side panel and dialog to the task

**Published guidance:** Fluent distinguishes inline drawers, which permit simultaneous work with the parent, from overlay drawers, modal by default. Drawers are intended for supplemental context and simple related actions; long or complex flows warrant a more focused surface. It warns about multiple blocking overlays and losing input on dismissal. [Fluent Drawer](https://fluent2.microsoft.design/components/web/react/core/drawer/usage).

**Umbrine recommendation:** treat placement and modality as separate decisions. A right-hand sheet can still block the page. A persistent side pane can be a normal region rather than a modal dialog.

<!-- prettier-ignore -->
| Surface | Prefer when | Cost / stopping rule |
| --------------------------- | ----------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Full record page | The object has its own identity, long text, history, repeated visits, sources, several related items or substantial authoring | Requires a return path and list-state restoration. Appropriate for skill/rubric, profile, assessment and interview authoring. Addressability does not require full-page editing: Growth already opens objective editing in a contextual pane. |
| Inline contextual side pane | Users need to inspect evidence or a selected object while continuing to interact with the main content | Reduces available width. Collapse to one focused surface on narrow screens; preserve selection. Suitable candidate for permitted source preview while drafting. |
| Overlay sheet | A short local operation benefits from retaining a visual relationship to its parent | Parent may be inaccessible during the task. Existing filters/columns fit this scope. Check actual primitive modality rather than assuming the parent remains usable. |
| Modal form/dialog | A bounded, short interruption has a clear completion/cancel outcome | Blocks comparison, competes with virtual keyboards and makes navigation fragile. A small rename/create-tag action can qualify; a multi-section assessment usually does not. |
| Confirmation dialog | A consequential action needs an explicit choice with understandable effect | Repeated routine confirmations create interruption cost. State the record and result: publish, revoke or discard; avoid generic “Are you sure?”. |

Avoid creating a general rule that every Create action opens a sheet. A short creation step can transition to an addressable editor when the record acquires substantial content. Conversely, do not send users through a large record page to change one unambiguous value.

**APG interaction contract:** modal content traps its tab sequence, receives initial focus and normally returns focus to its invoker. Escape closes it, and a visible close/cancel control is strongly recommended. Long structured content can initially focus a heading; an irreversible decision may focus the safer action. [W3C APG Modal Dialog](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/).

For Umbrine, dismissal must integrate the existing unsaved-change controller. Clicking outside, Escape, the close button and record switching must all respect outstanding edits. A source preview or help panel should not unexpectedly throw away the record being edited. Avoid chains of sheet → dialog → picker → confirmation where one focused page can express the task.

## 3. Choose selection behavior from the value's meaning

**APG terminology:** a combobox is an input with an associated popup. It can be select-only or editable; editable variants can accept arbitrary text or restrict values to options. Autocomplete describes suggestion behavior, not a guarantee that free text is a valid business value. [W3C APG Combobox](https://www.w3.org/WAI/ARIA/apg/patterns/combobox/).

**Published guidance:** GOV.UK cautions against selects as a default in public services because some users struggle with them. Radios expose a single choice; its guidance warns against preselecting answers to questions. This does not prohibit a compact select for familiar ERP settings, nor establish a universal option-count threshold. [GOV.UK Select](https://design-system.service.gov.uk/components/select/), [GOV.UK Radios](https://design-system.service.gov.uk/components/radios/).

**Umbrine recommendation:** the user has chosen searchable dropdowns throughout the current system, and `FieldSelect` already implements that preference with Combobox. Preserve it. The table distinguishes interaction semantics; it is not a proposal to reverse that migration. Visible radio/segmented alternatives require a concrete decision that benefits from comparison and should be evaluated locally.

<!-- prettier-ignore -->
| Value/task | Starting control | Details that prevent errors |
| --------------------------------------------- | ------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| A few meaningful mutually exclusive answers | Labeled radio group | Show descriptions where distinctions matter. Preserve “unassessed” separately from low ratings. Do not preselect a judgment merely to make a form appear complete. |
| Short, familiar setting where space matters | Existing searchable FieldSelect | Retain the user's consistent interaction preference, including sort and status choices. Keep a visible label and a complete local option set; remote search infrastructure is unnecessary for a bounded enum. |
| One existing entity from a large eligible set | Searchable restricted-value combobox | Selection commits a stable identity; typing alone does not. Show enough disambiguation, eligibility context and loading/no-match/error states. |
| Free text aided by previous values | Autocomplete allowing free text | Say clearly that an unmatched value is allowed. Do not use it for a person/account reference. |
| Several existing entities | Multi-selection with removable tokens and/or checklist | Keep selected identities visible and individually removable by keyboard. Explain overflow and result limits. For small sets, visible checkboxes can be simpler. |
| Action or navigation search | Command/menu-style action picker | Results do something rather than fill an entity field. It should supplement visible core navigation, not become a prerequisite for discovering features. |

Start with visible alternatives when the choice needs comparison. Add search when users recognize an entity's name, the set is large or grouping alone cannot make discovery manageable. No cited source supplies a universal “five options means radios, six means select” rule; use the actual labels, task and available space.

For the existing contextual people picker, retain the shared convention: explain factual connections, rank useful eligible suggestions and keep allowed alternatives searchable. Searching/filtering must not imply broadened authority. Keep the repository's explicit selection-clearing behavior when filters/search change. “No matching eligible people” differs from “could not load people”; an empty query response should not be presented as an unavailable service. Duplicate names need a permitted secondary identifier, not more decorative avatars.

For asynchronous suggestions, preserve the distinction among entered search text, highlighted option and committed value. Indicate the required search trigger or minimum text if one exists. A delayed response for an older query should not cause the user to commit an unexpected identity. These are local interaction requirements, not a recommendation for a particular transport implementation.

## 4. Collections, list-detail and comparisons

**Published guidance:** Carbon groups search, filters, settings and primary collection actions in the table toolbar. Its table supports sorting, expansion and row/batch operations; batch actions appear once selection starts. SAP's first-party ERP guidance distinguishes list-detail drilldown from supplementary side content and unrelated dashboards. [Carbon Data Table](https://www.carbondesignsystem.com/building-blocks/core/components/data-table/guidelines), [SAP Fiori layout guidance](https://learning.sap.com/courses/ui-development-with-sap-fiori/working-with-sap-fiori-design-guidelines_ab11c169-54de-4f51-87b9-f61c8a5198be).

**Umbrine recommendation:** keep the shared operations collection as the default for record discovery and comparison. Table columns should answer the user's next decision, not reproduce every API property. Give a clear record link, a meaningful name and a compact secondary action location. Do not rely on clicking arbitrary row whitespace as the only way to open a record.

Use a split list-detail layout when a concrete queue task requires repeatedly opening successive records while retaining the list. It is an option to test for future approval/review work, not a new mode to add to every catalogue. Use a contextual pane for supporting information about the current task; use a separately addressable detail route for a substantial object. Keep a way to open a selected record in a full page/new browser tab.

Make collection scope visible:

- Show applied filters and a clear reset path even when the filter editor lives in a sheet.
- Distinguish rows on the current page from all matching records. If cross-page selection is offered, state the actual selected count and scope.
- Define selection behavior after filters, permissions or the result set change. A hidden prior selection should not quietly become a destructive batch target.
- Show partial batch success per record and provide a retry/recovery path. A single “completed” toast should not hide failed items.
- Explain disabled actions when the explanation helps the user proceed. For inaccessible operations, avoid disclosing restricted detail merely to explain their absence.
- Present a limited history response as limited history, not a complete audit search. The local latest-100 endpoint boundary matters more than a polished filter UI.

These scope rules are Umbrine recommendations; they do not imply the current client-side collection array already provides server-side query/paging guarantees.

**APG distinction:** sortable tables can retain native table semantics with real interactive elements in cells. A `grid` is a composite widget with managed directional focus and normally one tab stop; it requires a complete navigation/editing contract. [W3C APG Table](https://www.w3.org/WAI/ARIA/apg/patterns/table/), [W3C APG Grid](https://www.w3.org/WAI/ARIA/apg/patterns/grid/).

TanStack Table does not by itself mean the UI should expose `role="grid"`. Keep ordinary semantics for ordinary operational tables. Consider spreadsheet interaction for a genuine repeated cell-editing task, such as prospective time entry, only when arrow navigation, edit mode, error recovery, clipboard behavior and assistive-technology testing can all be designed. That is a larger product decision than adding editable inputs to rows.

## 5. Make action feedback persistent where recovery matters

**Published guidance:** Fluent reserves toasts for useful but noncritical transient information, directing necessary actions and critical messages toward more persistent surfaces. Carbon distinguishes first-use, no-result and error-management empty states. [Fluent Toast](https://fluent2.microsoft.design/components/web/react/core/toast/usage), [Carbon Empty States](https://www.carbondesignsystem.com/building-blocks/core/patterns/empty-states).

**Standard:** status updates that do not receive focus must be programmatically exposed so assistive technology can announce them. This does not mean moving focus for each save, search or progress update. [W3C: Understanding Status Messages](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html).

**Umbrine recommendation:** use a persistent local status near its owning work and reserve interruption for the task that requires it.

<!-- prettier-ignore -->
| Situation | Useful presentation | Recovery / distinction |
| ------------------------------------ | ------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Draft autosave | Quiet status: unsaved, saving, saved at a time, save failed | The success state must refer to acknowledged content. An older save response must not imply newer edits are saved. Avoid a toast for every pause in typing. |
| Validation after explicit transition | Summary linked to fields plus inline messages | Open any hidden section containing the target. Preserve entered values. Draft warnings and publish blockers should be distinguishable. |
| Concurrent edit | Persistent explanation with current input preserved | Offer inspect/reconcile/reload choices appropriate to the feature; never silently reload over edits. |
| Short reversible action | Immediate local update with a concise optional toast | Offer Undo only where the business operation really supports it. |
| Submission/publication/approval | Durable state change with actor/time and resulting visibility | Draft saved, proposal applied and result published are different outcomes. Show what happened in the record. |
| Long-running assistance/import | Task-specific progress and a return/resume location | Use measured progress only when meaningful; otherwise show an honest indeterminate state. Preserve manual work. |
| Service failure | Error in the failing region with retry/recovery | Do not replace an editable form with a blank global error screen if the input can remain available. |

GOV.UK's error-summary guidance uses matching summary/field wording, links to erroneous inputs and focus to the summary. Apply this after a failed explicit submit, rather than treating each autosave warning as a page-level failure. [GOV.UK Error Summary](https://design-system.service.gov.uk/components/error-summary/).

Use distinct states with an appropriate next action:

- First use: explain what belongs here and show Create only to an authorized author.
- No matches: preserve the query/filters and offer adjustment/reset.
- Nothing requiring action: confirm the queue is clear without implying the organization has no records.
- No access: explain the permitted recovery route without claiming that data does not exist.
- Load failure: identify the unavailable region and offer retry.
- Missing/removed historical reference: preserve the record's understandable historical context within its disclosure rules.

An empty state should be factual. Avoid decorative success illustrations that make “no permission” or “request failed” look like successful completion.

## 6. Density, keyboard behavior and responsive accessibility

**Standards baseline:** WCAG 2.2 contains requirements for keyboard operation, visible focus, contrast, labels, name/role/value and error identification. The selected details below address common ERP pitfalls; they are not a complete conformance audit. [WCAG 2.2 Recommendation](https://www.w3.org/TR/WCAG22/).

<!-- prettier-ignore -->
| Source requirement/guidance | Practical Umbrine implication |
| ------------------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Reflow at 320 CSS px for vertical content, with an exception for content requiring two-dimensional layout | Reflow shell, forms, errors and surrounding controls. A genuine comparison table can have a local horizontal scroll region; the exception does not justify a horizontally scrolling whole application. [W3C Reflow](https://www.w3.org/WAI/WCAG22/Understanding/reflow.html) |
| WCAG 2.5.8 AA: targets at least 24 × 24 CSS px, with specified spacing/equivalent/inline/user-agent/essential exceptions | Audit icon buttons, row menus, chips, clear controls and date cells. This is not a universal 44 px AA requirement. Larger mobile targets can be a usability choice. [W3C Target Size](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum.html) |
| WCAG 2.4.11 AA: focused component must not be entirely hidden by author-created content | Sticky toolbars, save bars, sheets and banners must leave focused content discoverable. Prefer keeping the whole control visible, though that is stronger than this minimum. [W3C Focus Not Obscured](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum.html) |
| Dragging actions need a single-pointer alternative unless an exception applies; keyboard requirements remain separate | Reordering rubric rows or columns needs move controls/menus as well as a drag handle. [W3C Dragging Movements](https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements.html) |
| Previously provided information in the same process should be populated or selectable, with defined exceptions | Returning from review or validation should preserve answers. This criterion does not itself require indefinite draft storage between visits. [W3C Redundant Entry](https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry.html) |

**Umbrine recommendation:** increase useful information per screen by removing repeated decoration and prioritizing columns, not by shrinking every target, label and line of text. A compact density preference is a testable enhancement for repeat desktop work, not a required new global preference system. Preserve room for multiline names, translated labels, validation and keyboard focus.

Keep the existing phone cards for collection tasks where a record summary is sufficient. Cards lose cross-record column alignment; they should not become the only presentation for an inherently comparative task. Keep labeled values, sort/filter access and record actions equivalent across responsive presentations. Mobile approvals need evidence and consequences, not merely a large Approve button.

Keyboard verification should cover a whole task: enter the page, filter, select, open, edit, save, resolve an error and return. Check focus after deletion, sorting and asynchronous updates. Core actions must be available without hover, drag, gesture or undocumented shortcuts. Supplementary shortcuts need discoverability and must not intercept text entry unexpectedly.

Test Light, Dark, System and forced-colors behavior in real flows, including muted metadata, selection, warnings and focus rings. Theme tokens and accessible primitives reduce repeated work but do not prove the composed page is usable.

## 7. Preserve work and a meaningful location

**Published guidance:** GOV.UK's check-answers pattern supports reviewing before submission, changing individual sections and returning with answers populated. It calls for action-specific submission labels. This is guidance for transactions, not a requirement to add a new review page to every routine edit. [GOV.UK Check Answers](https://design-system.service.gov.uk/patterns/check-answers/).

**Standard:** WCAG's error-prevention criterion for qualifying legal/financial transactions and modification/deletion of user-controlled stored data provides alternatives such as reversibility, checking or confirmation. It does not mandate a modal before every save. [W3C Error Prevention](https://www.w3.org/WAI/WCAG22/Understanding/error-prevention-legal-financial-data.html).

**Umbrine recommendation:** a user's draft and their place in the work are part of the experience.

1. Give substantial records stable routes. Represent meaningful record sections, selected detail records and shareable non-sensitive collection state in validated URL state where appropriate.
2. Preserve the list's filters, sort, page and useful scroll position when returning from a record. Browser Back should return to a recognizable previous task context.
3. Keep draft state independent of presentation state. Switching tabs, opening evidence, resizing or moving between list/detail should not reset a valid draft.
4. Keep sensitive notes, prompts, draft text and private search strings out of URLs. Shareability is not permission to leak content into browser history or copied links.
5. Make durable draft recovery factual. “Saved” means acknowledged persistence, while a local unsaved buffer needs distinct language. If recovery is offered, identify the record, save point and scope.
6. Require a deliberate response before abandoning real pending work. Once a save is complete, avoid stale dirty-state prompts. A record without resumable drafts must not claim that navigation is safe because another feature supports autosave.
7. Direct review/error links to the exact relevant section and return users to the review location. Include enough context to distinguish the organization and record; recheck access on arrival.

The exact URL-versus-preference split is a local design choice. Use URL state for something users expect a link or Back to reproduce; scoped preferences for lasting presentation choices; transient state for an unfinished popup. Respect the existing decision not to store search strings or record data in collection preferences.

For consequential publication, use a concise review of the content, recipient/visibility boundary and effects when these are not already clear. Do not introduce an additional approval process merely because the draft was AI-assisted.

## 8. AI-assisted authoring: inspect a proposal, preserve human control

**Research evidence:** the CHI 2019 Human-AI Interaction paper develops 18 guidelines through staged synthesis/evaluation, including 49 practitioners evaluating 20 products. Relevant guidance covers capability/limitation communication, dismissal, correction, uncertainty and explanations. This evaluates guideline applicability and clarity; it is not a randomized test of Umbrine's review UI. [Amershi et al., Guidelines for Human-AI Interaction](https://www.microsoft.com/en-us/research/wp-content/uploads/2019/01/Guidelines-for-Human-AI-Interaction-camera-ready.pdf).

**Research evidence:** a preregistered experiment with 404 participants answering medical questions found that first-person uncertainty language reduced agreement/confidence in a fictional LLM search system and improved participant accuracy; overreliance was reduced, not removed. Other uncertainty wording had weaker, nonsignificant effects. This does not establish the right wording, confidence metric or decision outcome for HR assessment. [Kim et al., FAccT 2024](https://www.microsoft.com/en-us/research/publication/im-not-sure-but-examining-the-impact-of-large-language-models-uncertainty-expression-on-user-reliance-and-trust/).

**Umbrine recommendation, constrained by the existing AI product contract:**

<!-- prettier-ignore -->
| Interaction | Presentation to evaluate | Tradeoff / boundary |
| ----------------------- | ------------------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Request generation | Contextual action on the current draft/field, with clear target scope | Keep manual editing complete and visible. A generic chat transcript should not hide the business record. |
| Review proposed changes | Render structured items and changes where the user can compare them with current content | Side-by-side works only with adequate width; aligned sequential before/after blocks can work on narrow screens. Raw JSON or a prose summary is insufficient for reviewing item removal, order and rating changes. |
| Inspect basis | Permitted source references, versions, relevant excerpt/context and known missing evidence | A source reference helps inspection; it does not prove that the proposal follows from it. Never expose stage-hidden contributions or private drafting conversations. |
| Apply | A clearly scoped “Apply to draft” action and visible resulting draft state | Preserve the distinction from save, publish and approve. Granular application is useful only when item dependencies remain valid and the owning workflow supports it. |
| Reject or refine | Dismiss, edit or ask for a scoped revision without losing manual work | Make whole-draft replacement a visible scope choice. A second mandatory AI-specific approval stage adds friction without satisfying the existing workflow. |
| Inputs changed | Persistent stale-proposal explanation identifying the changed scope | Offer reviewed reconciliation or regeneration according to the feature. Do not silently replace intervening edits or imply stale evidence is current. |
| Inference unavailable | Specific failure, retry where appropriate, intact manual editor | Do not present ordinary manual completion as blocked by the assistant. Distinguish quota/policy unavailability from a temporary operation failure when the user can act differently. |

Communicate uncertainty at the point where it changes review: missing source, conflicting evidence, unassessed criterion, inferred mapping or stale input. Avoid a decorative “92% confident” badge unless its quantity is defined, validated for the relevant task and useful to users. That restriction is an inference from the need for interpretable evidence; the cited study does not prove that all numerical uncertainty displays are harmful.

Do not collapse four different facts into one AI badge: who supplied the source, what evidence exists, what the model proposed and what the human adopted. In Growth, an unassessed item must remain distinguishable from negative assessment; in Hiring, proposal quality must not visually masquerade as a hiring decision. Keep adopted content's provenance available without flooding ordinary authoring with technical model metadata.

A promising layout to test is a normal business editor with a contextual proposal/evidence pane on wide screens, plus a clear focused review view on narrow screens. Keep ongoing private conversation available as a supporting interaction. Neither a permanent chat sidebar nor universal AI sparkles are established requirements.

## 9. Practical application order and validation questions

These are recommendations for subsequent design work, not an implementation backlog approved by this research task.

<!-- prettier-ignore -->
| Priority | Apply first | Why / what would justify more work |
| -------- | --------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 1 | Save acknowledgement, conflict preservation, transition wording and persistent failures | Losing work or mistaking save for publication directly defeats existing product rules. Verify against real delayed-save, failed-submit and navigation scenarios. |
| 2 | Selection semantics and collection scope | People, skills, revisions and batch targets need correct identity and visible scope. Verify duplicate names, changed filters, no results and slow responses. |
| 3 | Record structure and surface choice | Remove unnecessary nested hiding and give substantial editors a stable address. Test whether evidence and target comparisons require simultaneous viewing. |
| 4 | Proposal review and stale-input presentation in existing assisted journeys | Check whether users can explain what changed, what remains uncertain and what Apply does. Keep deferred Growth assistance distinct from shipped manual capability. |
| 5 | Optional density, split list-detail and expert shortcuts | Adopt only when observed repeated tasks justify them. They introduce state, focus and responsive complexity. |

Use realistic tasks with employees, mentors, interviewers and administrators as the relevant slice permits. Include an occasional user and a repeat operator: their familiarity and decision needs differ. Compare an existing flow with a small concrete alternative rather than asking which screenshot looks modern.

Useful research tasks include:

- Find a published skill, inspect its rubric/history, start an edit and return to the original filtered list.
- Build or update a roadmap objective while checking baseline/target information; explain which completion state is self-claimed versus confirmed.
- Review an assisted Hiring proposal, identify a missing/unsupported claim, preserve a manual edit, apply a bounded change and explain who can see the published result.
- Select the intended person among duplicate names using relevant relationship context; handle a filter change without submitting a hidden previous selection.
- Trigger a validation failure in another record section and recover without losing values.
- Resume after a save failure or concurrent edit; explain what is persisted and what still needs attention.
- Complete an appropriate phone request/approval with evidence, keyboard-only desktop editing and zoomed layout.

Observe task completion, wrong-record/incorrect-selection events, lost work, missed hidden errors, ability to describe save/apply/publish consequences, recovery success and unnecessary backtracking. Record time only alongside correctness and task scope. No fabricated baseline, success percentage or universal option-count/density target is supplied here.

## 10. Decisions the evidence does not settle

- Whether a specific Growth/Hiring screen is too long or too fragmented without observing its real use.
- A universal tabs-to-accordion breakpoint or the ideal number of tabs/fields/options.
- Whether list-detail would outperform the existing collection-to-record workflow for a particular Umbrine queue.
- Whether users need persistent density controls, command search, cross-device preferences or saved views beyond current scope.
- An optimal numerical confidence display for HR judgments, or a guarantee that explanations eliminate overreliance.
- A reason to change the selected Base UI/shadcn/TanStack stack or replace existing shared patterns wholesale.

External patterns provide useful constraints and candidate solutions. Adoption should preserve Umbrine's ownership, privacy, draft and human-authority rules, with the concrete task and observed failure deciding the control.
