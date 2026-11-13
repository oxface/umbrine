# Command presentation across Umbrine

Research date: 13 November 2026. Baseline: working tree at `ef3cd6067254a4c79da59bc306248a87e03fea98`, including the preceding UI adoption. This report proposes presentation changes; it does not change business transitions or claim browser validation.

## Recommended contract

Every business command should have a familiar Lucide icon and a short visible verb label. Keep the principal action visible beside its form/list heading or in its panel footer; put secondary record/list commands in an end-aligned `…` menu. This is a product recommendation for Umbrine. The icon does not replace the label, permission check, reason input or confirmation.

Use the installed shared shadcn Base UI Button and Dropdown Menu. Upstream documents icon/label menu items, separators and destructive variants; Base UI supplies the menu behavior and keyboard navigation. Neither library decides the importance of a business command. [shadcn Button](https://ui.shadcn.com/docs/components/base/button), [shadcn Dropdown Menu](https://ui.shadcn.com/docs/components/base/dropdown-menu), [Base UI Menu](https://base-ui.com/react/components/menu).

Carbon recommends menus for less frequent or advanced options and meaningful ordering/grouping. PatternFly describes overflow for constrained toolbars and rows, with short direct labels. These support the hierarchy, but PatternFly's specific advice against menus for two or fewer actions is advisory and may differ from Umbrine's requested consistency. Avoid manufacturing secondary actions solely to justify a menu. [Carbon Menu guidelines](https://www.carbondesignsystem.com/building-blocks/core/components/menu/guidelines), [PatternFly overflow guidance](https://github.com/patternfly/patternfly-org/blob/main/packages/documentation-site/patternfly-docs/content/components/overflow-menu/overflow-menu.md).

1. **Visible primary:** Create/Add, Save/Apply, Publish/Complete and the next normal lifecycle step. Use one filled primary per local task. Keep explicit Cancel/Close beside a focused form's Save/Apply when it dismisses that form.
2. **Overflow:** Refresh/reload, discard local changes, archive/restore, remove/delete, revoke/suspend, and auxiliary record navigation. Order ordinary operations first, destructive operations last after a separator. Show only authorized/applicable commands; preserve existing unavailable/pending behavior.
3. **Visible recovery:** Keep Retry next to its failed load/save and Review sources beside a blocking source warning. A command needed to recover the current task should not require searching a general menu.
4. **Visible task controls:** Keep search/filter triggers, active-filter removal, pagination, sort controls, selection and interview clock/navigation visible. These are controls for doing the task, rather than miscellaneous record commands. Menus are for commands; structured inputs/reasons stay in the existing panel/dialog/form opened by a menu item.
5. **Scope:** A record menu acts on that record, a row menu on its row, and a list menu on the collection. Use an accessible contextual name such as `More actions for {{name}}`, not a page full of indistinguishable `More` buttons. An empty menu should not render.
6. **Presentation exceptions:** Familiar structural affordances such as Close (`X`), expand, copy and narrow row reordering can retain an icon-only trigger when visibly understandable, with a localized accessible name and tooltip. Menu items still show text. Record-name links, tabs and select options are values/navigation, not commands that need decorative action icons.

For menus, preserve native button semantics, Enter/Space activation, focus management and expanded state by composing Base UI rather than adding a clickable div. The WAI menu-button pattern describes those semantics and keyboard behavior. Decorative SVGs should be hidden from assistive technology; icon-only triggers need their own name. The latter two points are implementation recommendations. [WAI Menu Button pattern](https://www.w3.org/WAI/ARIA/apg/patterns/menu-button/).

## Labels and icons

Use the shortest label that remains unambiguous in context. A menu's record context can remove redundant nouns; a create action normally retains the noun. Do not abbreviate important business meaning: `Discard changes`, `Remove HR` and `Cancel objective` describe different effects from `Cancel`.

<!-- prettier-ignore -->
| Intent | Suggested label | Lucide icon | Normal location |
| ------------------------------ | ------------------------------------------ | ------------------------------------------------- | -------------------------------------------------- |
| Create a record | New person / New criterion / New objective | `PlusIcon` | Primary heading action |
| Add an existing child | Add requirement / Add candidate | `PlusIcon` / `UserPlusIcon` | Visible in owning collection |
| Persist explicit edits | Save | `SaveIcon` | Primary form footer |
| Apply profile/proposal | Apply profile / Apply | `CheckIcon` | Primary review footer |
| Publish official result | Publish | `SendIcon` | Primary record action |
| Create revision | Revise | `FilePenLineIcon` | Primary when next lifecycle step |
| Complete interview/objective | Complete | `CheckIcon` / `CircleCheckIcon` | Primary |
| Start / reopen | Start / Reopen | `PlayIcon` / `RotateCcwIcon` | Primary when applicable |
| Retry failed operation | Retry | `RotateCwIcon` | Beside failure |
| Read latest server state | Refresh | `RefreshCwIcon` | Overflow; visible for error recovery |
| Replace unsaved edits | Discard changes | `Undo2Icon` | Overflow, existing guarded confirmation |
| Reload type/blueprint basis | Reload basis | `RefreshCwIcon` | Overflow, preserve effect-specific confirmation |
| Archive / restore | Archive / Restore | `ArchiveIcon` / `ArchiveRestoreIcon` | Overflow |
| Remove child / delete record | Remove / Delete | `Trash2Icon` | Overflow, destructive when appropriate |
| Edit / inspect | Edit / View | `PencilIcon` / `EyeIcon` | Record link or contextual menu |
| Account/person relation | Link account / Unlink account | `LinkIcon` / `UnlinkIcon` | Link primary; unlink secondary |
| Access/membership change | Share / Revoke / Suspend | `Share2Icon` / `UserMinusIcon` / `UserRoundXIcon` | Share primary; withdrawal secondary |
| Clear search/filter | Clear filters | `FilterXIcon` | Visible active-filter/recovery control |
| Columns/view settings | View settings | `SlidersHorizontalIcon` | List toolbar or collection overflow |
| Previous / next | Previous / Next | `ChevronLeftIcon` / `ChevronRightIcon` | Visible navigation |
| Dismiss focused form | Cancel / Close | `XIcon` | Secondary footer/structural close |
| Review missing/current sources | Review sources | `FileSearchIcon` | Visible contextual warning |
| Copy output | Copy | `CopyIcon` → `CheckIcon` | Visible beside output |
| AI proposal | Generate / Refine / Apply | `SparklesIcon` / `SparklesIcon` / `CheckIcon` | Visible in assistant task; fresh/discard secondary |

These are proposed mappings, not names required by upstream APIs. Keep complete labels in `@umbrine/i18n`; do not compose English fragments or infer business meaning from the icon name.

## Concrete migration decisions

<!-- prettier-ignore -->
| Surface | Keep visible | Move into scoped overflow / refine |
| ----------------------------- | ----------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------- |
| Shared list controls | Search, Filters, active filters, sort, paging, New record | View settings/columns when space warrants; Reset preferences inside settings |
| Shared record save status | Autosave status; Retry on failure | Discard changes/normal Reload. Preserve autosave; do not introduce redundant Save buttons |
| Organization details | Save name/address, Send invitation, Accept invitation, New role | Refresh details; membership Suspend; per-role administration. A solitary Edit can stay a record link/button |
| Personnel profile | Apply profile, Assign HR, Link account | Unlink account, Remove HR, ordinary Refresh. Link/unlink reason and identity review remain in their existing flows |
| Growth framework | New skill/profile/tag, Publish/Revise, Add level/requirement | Skill archive/delete/restore; tag delete; requirement remove; reload/discard. Reorder stays directly available where frequent |
| Growth historical assessment | New record, Record, Add skill/participant/conclusion | Correction opens a reason panel; child removal and history can be secondary. Preserve Record versus correction semantics |
| Growth roadmap | New objective, Start/Complete/Reopen, Add progress/evidence | Cancel objective opens reason input; Remove baseline/requirement/progress belongs to that child; ordinary Refresh secondary |
| Hiring record editors | New record, Publish/Revise, Add requirement/criterion/material | Archive/restore and Reload basis. Existing discard confirmation stays intact |
| Hiring preparation/screening | Save preparation, Record review, Record decision | Discard/reload; secondary source refresh; clear assignments scoped to the assigned row |
| Hiring interview workspace | Clock, question navigation, notes, main assessment, Complete | Existing `InterviewSessionTools` is a useful model. Consider promoting assessment from its menu when it is the active task |
| Hiring reports | Complete/Publish, Revise, Copy, blocking Review sources | Source cleanup belongs beside the affected warning; avoid hiding required repair in a distant record menu |
| Hiring content library | New question as principal if that is normal; New exercise remains visible when equally frequent | Exclusions, excluded/archive/restore/remove secondary. Existing `InterviewContentActions` already has icons and grouping |
| Operator allowances | Edit limits; Save; recovery Retry | Revoke in editor overflow, opening the existing reason/confirmation; ordinary Reload secondary |
| Shared assistant / formatting | Generate/Refine, Apply proposal, formatting Apply, recovery | New conversation and Discard proposal/formatting are secondary; preserve distinct apply/publish steps and unsent-text guards |
| Shell/global navigation | Organization/app/account/theme controls | Add missing icons to actual Retry/Manage/Sign out commands. Keep value-selection options and destinations semantically appropriate |

Existing models worth reusing: [InterviewSessionTools](../../apps/hiring/src/features/interviews/InterviewSessionTools.tsx), [InterviewContentActions](../../apps/hiring/src/features/interview-content/editor/InterviewContentActions.tsx), the shared [Dropdown Menu](../../packages/ui/src/components/dropdown-menu.tsx) and [RecordPanel](../../packages/ui/src/components/record-panel.tsx). Highest fan-out text-only fixes are [HiringSaveControls](../../apps/hiring/src/features/shared/HiringSaveControls.tsx), [Growth EditorStatus](../../apps/growth/src/shared/EditorStatus.tsx), [CollectionPagination](../../packages/ui/src/components/collection-pagination.tsx), [QueryContent](../../packages/ui/src/components/query-content.tsx) and [AssistantPanel](../../packages/assistant/src/index.tsx).

Keep shared presentation in `@umbrine/ui`, common session/navigation in `@umbrine/app-shell`, assistant presentation in `@umbrine/assistant`, and permission/transition/confirmation data in the owning feature. A small presentational overflow trigger is plausible; a global registry of business commands, generic permission engine or automatic primary-action ranking is unnecessary. These ownership decisions follow [frontend conventions](../../docs/architecture/03-coding-conventions.md#frontend-behavior), [portal guidance](../../apps/AGENTS.md) and [package guidance](../../packages/AGENTS.md).

## Source inventory

The following inventory scans every TSX file under all five `apps/*/src` trees and `packages/{ui,app-shell,assistant}/src`. Each row lists the opening lines of explicit Button, InputGroupButton, AlertDialogAction/Cancel, DropdownMenuItem, native button and summary nodes. Dynamic lists occur once at their template line. Wrapped consumers are listed where their explicit command markup lives; primitive forwarding internals are included for completeness and must not receive fabricated icons. Native summaries are disclosure controls, not automatically overflow candidates. Select/combobox options, tabs, Toggle Group mode choices and ordinary links are outside this command inventory.

This is an exhaustive source scan for those explicit elements at this baseline, not an assertion that every hit is a business command or that every button should move into a menu. Line references will drift with implementation. Use the migration table above to classify each file's local command group.

### `apps/organization/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [features/organizations/details/OrganizationAddressForm.tsx](../../apps/organization/src/features/organizations/details/OrganizationAddressForm.tsx) | 61, 68 |
| [features/organizations/details/OrganizationGeneral.tsx](../../apps/organization/src/features/organizations/details/OrganizationGeneral.tsx) | 62, 69 |
| [features/organizations/directory/OrganizationsView.tsx](../../apps/organization/src/features/organizations/directory/OrganizationsView.tsx) | 107 |
| [features/organizations/invitations/InvitationView.tsx](../../apps/organization/src/features/organizations/invitations/InvitationView.tsx) | 63 |
| [features/organizations/invitations/InvitationsPanel.tsx](../../apps/organization/src/features/organizations/invitations/InvitationsPanel.tsx) | 48, 92 |
| [features/organizations/membership/OrganizationMembers.tsx](../../apps/organization/src/features/organizations/membership/OrganizationMembers.tsx) | 114, 127, 131 |
| [features/organizations/permissions/BusinessRoleEditor.tsx](../../apps/organization/src/features/organizations/permissions/BusinessRoleEditor.tsx) | 141 |
| [features/organizations/permissions/BusinessRolesPanel.tsx](../../apps/organization/src/features/organizations/permissions/BusinessRolesPanel.tsx) | 34, 63, 86 |
| [features/organizations/permissions/RoleMembers.tsx](../../apps/organization/src/features/organizations/permissions/RoleMembers.tsx) | 67, 107 |

### `apps/personnel/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [features/people/editor/PersonAccountPanel.tsx](../../apps/personnel/src/features/people/editor/PersonAccountPanel.tsx) | 127, 140, 162, 221, 225 |
| [features/people/editor/PersonProfilePanel.tsx](../../apps/personnel/src/features/people/editor/PersonProfilePanel.tsx) | 79, 100 |
| [features/people/editor/ResponsibleHrPanel.tsx](../../apps/personnel/src/features/people/editor/ResponsibleHrPanel.tsx) | 88, 113, 148, 159, 169 |
| [features/people/library/PeopleList.tsx](../../apps/personnel/src/features/people/library/PeopleList.tsx) | 81, 84, 98, 109, 122, 134, 188, 249 |
| [features/people/library/PeopleView.tsx](../../apps/personnel/src/features/people/library/PeopleView.tsx) | 53 |

### `apps/growth/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [features/assessment-history/AssessmentActions.tsx](../../apps/growth/src/features/assessment-history/AssessmentActions.tsx) | 21, 72 |
| [features/assessment-history/AssessmentChanges.tsx](../../apps/growth/src/features/assessment-history/AssessmentChanges.tsx) | 60, 79 |
| [features/assessment-history/AssessmentConclusions.tsx](../../apps/growth/src/features/assessment-history/AssessmentConclusions.tsx) | 39, 101 |
| [features/assessment-history/AssessmentContent.tsx](../../apps/growth/src/features/assessment-history/AssessmentContent.tsx) | 106, 127, 214, 230 |
| [features/assessment-history/AssessmentHistoryView.tsx](../../apps/growth/src/features/assessment-history/AssessmentHistoryView.tsx) | 71 |
| [features/assessment-history/AssessmentReadiness.tsx](../../apps/growth/src/features/assessment-history/AssessmentReadiness.tsx) | 51, 67, 83 |
| [features/assessment-history/HistoricalSkillEditor.tsx](../../apps/growth/src/features/assessment-history/HistoricalSkillEditor.tsx) | 90, 106, 178, 283, 299, 335 |
| [features/assessment-history/HistoricalSkills.tsx](../../apps/growth/src/features/assessment-history/HistoricalSkills.tsx) | 90 |
| [features/framework/FrameworkActions.tsx](../../apps/growth/src/features/framework/FrameworkActions.tsx) | 24 |
| [features/framework/FrameworkHistory.tsx](../../apps/growth/src/features/framework/FrameworkHistory.tsx) | 102 |
| [features/framework/ProfileRequirementPicker.tsx](../../apps/growth/src/features/framework/ProfileRequirementPicker.tsx) | 154 |
| [features/framework/ProfileRequirements.tsx](../../apps/growth/src/features/framework/ProfileRequirements.tsx) | 71, 101 |
| [features/framework/ProfilesView.tsx](../../apps/growth/src/features/framework/ProfilesView.tsx) | 47 |
| [features/framework/SkillLevelEditor.tsx](../../apps/growth/src/features/framework/SkillLevelEditor.tsx) | 124, 146, 168 |
| [features/framework/SkillLifecycleDialog.tsx](../../apps/growth/src/features/framework/SkillLifecycleDialog.tsx) | 71, 75 |
| [features/framework/SkillRubric.tsx](../../apps/growth/src/features/framework/SkillRubric.tsx) | 64, 73, 99, 104 |
| [features/framework/SkillView.tsx](../../apps/growth/src/features/framework/SkillView.tsx) | 113 |
| [features/framework/SkillsView.tsx](../../apps/growth/src/features/framework/SkillsView.tsx) | 21, 41 |
| [features/framework/TagCollection.tsx](../../apps/growth/src/features/framework/TagCollection.tsx) | 69, 79 |
| [features/framework/TagForm.tsx](../../apps/growth/src/features/framework/TagForm.tsx) | 107, 111, 116 |
| [features/framework/TagsView.tsx](../../apps/growth/src/features/framework/TagsView.tsx) | 66, 77, 174, 178 |
| [features/framework/useSkillsList.tsx](../../apps/growth/src/features/framework/useSkillsList.tsx) | 55, 69 |
| [features/roadmap/Baselines.tsx](../../apps/growth/src/features/roadmap/Baselines.tsx) | 71, 91, 141, 232 |
| [features/roadmap/ObjectiveActions.tsx](../../apps/growth/src/features/roadmap/ObjectiveActions.tsx) | 31, 38, 53, 107 |
| [features/roadmap/ObjectiveEditor.tsx](../../apps/growth/src/features/roadmap/ObjectiveEditor.tsx) | 101 |
| [features/roadmap/ProgressEntries.tsx](../../apps/growth/src/features/roadmap/ProgressEntries.tsx) | 76, 97, 110, 123 |
| [features/roadmap/RoadmapHistory.tsx](../../apps/growth/src/features/roadmap/RoadmapHistory.tsx) | 60, 103 |
| [features/roadmap/RoadmapObjectives.tsx](../../apps/growth/src/features/roadmap/RoadmapObjectives.tsx) | 115, 127, 249 |
| [features/roadmap/RoadmapView.tsx](../../apps/growth/src/features/roadmap/RoadmapView.tsx) | 52, 80 |
| [features/roadmap/SkillMapping.tsx](../../apps/growth/src/features/roadmap/SkillMapping.tsx) | 138, 220 |
| [features/roadmap/TargetGaps.tsx](../../apps/growth/src/features/roadmap/TargetGaps.tsx) | 78 |
| [shared/EditorStatus.tsx](../../apps/growth/src/shared/EditorStatus.tsx) | 34, 40 |

### `apps/hiring/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [features/candidates/AddCandidateToOpening.tsx](../../apps/hiring/src/features/candidates/AddCandidateToOpening.tsx) | 49, 186, 204 |
| [features/candidates/CandidateIdentityMatches.tsx](../../apps/hiring/src/features/candidates/CandidateIdentityMatches.tsx) | 83 |
| [features/candidates/CandidatesView.tsx](../../apps/hiring/src/features/candidates/CandidatesView.tsx) | 22 |
| [features/candidates/RegisterCandidateForOpeningForm.tsx](../../apps/hiring/src/features/candidates/RegisterCandidateForOpeningForm.tsx) | 165 |
| [features/candidates/StartConsideration.tsx](../../apps/hiring/src/features/candidates/StartConsideration.tsx) | 98, 116 |
| [features/considerations/CandidateBackgroundSource.tsx](../../apps/hiring/src/features/considerations/CandidateBackgroundSource.tsx) | 94 |
| [features/considerations/ConsiderationView.tsx](../../apps/hiring/src/features/considerations/ConsiderationView.tsx) | 249 |
| [features/considerations/brief/CandidateBriefFindings.tsx](../../apps/hiring/src/features/considerations/brief/CandidateBriefFindings.tsx) | 107, 203 |
| [features/considerations/brief/CandidateBriefWarningEditor.tsx](../../apps/hiring/src/features/considerations/brief/CandidateBriefWarningEditor.tsx) | 34, 86 |
| [features/considerations/brief/CandidateBriefWarningsSummary.tsx](../../apps/hiring/src/features/considerations/brief/CandidateBriefWarningsSummary.tsx) | 72 |
| [features/considerations/preparation/InterviewPreparationView.tsx](../../apps/hiring/src/features/considerations/preparation/InterviewPreparationView.tsx) | 98, 107, 137, 196, 200 |
| [features/considerations/preparation/PreparationMaterialCard.tsx](../../apps/hiring/src/features/considerations/preparation/PreparationMaterialCard.tsx) | 62, 98 |
| [features/considerations/preparation/PreparationMaterialPicker.tsx](../../apps/hiring/src/features/considerations/preparation/PreparationMaterialPicker.tsx) | 94 |
| [features/considerations/preparation/PreparationSection.tsx](../../apps/hiring/src/features/considerations/preparation/PreparationSection.tsx) | 204 |
| [features/considerations/screening/ScreeningDecisionForm.tsx](../../apps/hiring/src/features/considerations/screening/ScreeningDecisionForm.tsx) | 82, 88 |
| [features/considerations/screening/ScreeningDecisionPanel.tsx](../../apps/hiring/src/features/considerations/screening/ScreeningDecisionPanel.tsx) | 85 |
| [features/criteria/defaults/CriterionDefaultsView.tsx](../../apps/hiring/src/features/criteria/defaults/CriterionDefaultsView.tsx) | 84, 93, 102, 116, 132 |
| [features/criteria/editor/CriterionDefinition.tsx](../../apps/hiring/src/features/criteria/editor/CriterionDefinition.tsx) | 36, 99, 163 |
| [features/criteria/editor/CriterionHistorySnapshot.tsx](../../apps/hiring/src/features/criteria/editor/CriterionHistorySnapshot.tsx) | 27 |
| [features/criteria/editor/CriterionView.tsx](../../apps/hiring/src/features/criteria/editor/CriterionView.tsx) | 86, 94 |
| [features/criteria/library/CriteriaView.tsx](../../apps/hiring/src/features/criteria/library/CriteriaView.tsx) | 21 |
| [features/interview-content/batches/InterviewContentBatchAssistant.tsx](../../apps/hiring/src/features/interview-content/batches/InterviewContentBatchAssistant.tsx) | 71 |
| [features/interview-content/batches/InterviewContentBatchPreview.tsx](../../apps/hiring/src/features/interview-content/batches/InterviewContentBatchPreview.tsx) | 45 |
| [features/interview-content/batches/InterviewContentDraftReview.tsx](../../apps/hiring/src/features/interview-content/batches/InterviewContentDraftReview.tsx) | 45, 52, 102, 117 |
| [features/interview-content/editor/InterviewContentActions.tsx](../../apps/hiring/src/features/interview-content/editor/InterviewContentActions.tsx) | 102, 108, 118, 132, 137, 158, 162, 190, 194 |
| [features/interview-content/editor/InterviewContentCriterion.tsx](../../apps/hiring/src/features/interview-content/editor/InterviewContentCriterion.tsx) | 104, 147 |
| [features/interview-content/editor/InterviewContentDefinition.tsx](../../apps/hiring/src/features/interview-content/editor/InterviewContentDefinition.tsx) | 48 |
| [features/interview-content/editor/InterviewContentItemView.tsx](../../apps/hiring/src/features/interview-content/editor/InterviewContentItemView.tsx) | 120, 128 |
| [features/interview-content/library/InterviewContentExclusionsView.tsx](../../apps/hiring/src/features/interview-content/library/InterviewContentExclusionsView.tsx) | 87 |
| [features/interview-content/library/InterviewContentLibraryView.tsx](../../apps/hiring/src/features/interview-content/library/InterviewContentLibraryView.tsx) | 34, 42 |
| [features/interview-content/library/InterviewContentView.tsx](../../apps/hiring/src/features/interview-content/library/InterviewContentView.tsx) | 22, 35 |
| [features/interviewers/InterviewerExpertiseForm.tsx](../../apps/hiring/src/features/interviewers/InterviewerExpertiseForm.tsx) | 86, 93 |
| [features/interviewers/InterviewerQualificationEditor.tsx](../../apps/hiring/src/features/interviewers/InterviewerQualificationEditor.tsx) | 63, 156, 168 |
| [features/interviewers/InterviewerRegistration.tsx](../../apps/hiring/src/features/interviewers/InterviewerRegistration.tsx) | 91 |
| [features/interviewers/InterviewerRegistryView.tsx](../../apps/hiring/src/features/interviewers/InterviewerRegistryView.tsx) | 30 |
| [features/interviewers/OpeningInterviewerPool.tsx](../../apps/hiring/src/features/interviewers/OpeningInterviewerPool.tsx) | 97, 115 |
| [features/interviewers/PoolMembers.tsx](../../apps/hiring/src/features/interviewers/PoolMembers.tsx) | 93 |
| [features/interviews/CaseInterviews.tsx](../../apps/hiring/src/features/interviews/CaseInterviews.tsx) | 98 |
| [features/interviews/InterviewAgenda.tsx](../../apps/hiring/src/features/interviews/InterviewAgenda.tsx) | 56, 87 |
| [features/interviews/InterviewClock.tsx](../../apps/hiring/src/features/interviews/InterviewClock.tsx) | 120, 132, 168 |
| [features/interviews/InterviewContextFromBrief.tsx](../../apps/hiring/src/features/interviews/InterviewContextFromBrief.tsx) | 45, 149 |
| [features/interviews/InterviewMaterialDetails.tsx](../../apps/hiring/src/features/interviews/InterviewMaterialDetails.tsx) | 31 |
| [features/interviews/InterviewNotesEditor.tsx](../../apps/hiring/src/features/interviews/InterviewNotesEditor.tsx) | 45, 61 |
| [features/interviews/InterviewQuestionPanel.tsx](../../apps/hiring/src/features/interviews/InterviewQuestionPanel.tsx) | 56, 69 |
| [features/interviews/InterviewReferenceEditor.tsx](../../apps/hiring/src/features/interviews/InterviewReferenceEditor.tsx) | 65, 116 |
| [features/interviews/InterviewSessionTools.tsx](../../apps/hiring/src/features/interviews/InterviewSessionTools.tsx) | 51, 58, 70, 76 |
| [features/interviews/InterviewSharing.tsx](../../apps/hiring/src/features/interviews/InterviewSharing.tsx) | 59 |
| [features/interviews/InterviewWorkspace.tsx](../../apps/hiring/src/features/interviews/InterviewWorkspace.tsx) | 258, 273, 347, 356 |
| [features/interviews/reports/InterviewReportCopyActions.tsx](../../apps/hiring/src/features/interviews/reports/InterviewReportCopyActions.tsx) | 43 |
| [features/interviews/reports/InterviewReportFindings.tsx](../../apps/hiring/src/features/interviews/reports/InterviewReportFindings.tsx) | 168 |
| [features/interviews/reports/InterviewReportSources.tsx](../../apps/hiring/src/features/interviews/reports/InterviewReportSources.tsx) | 52 |
| [features/interviews/reports/InterviewReportView.tsx](../../apps/hiring/src/features/interviews/reports/InterviewReportView.tsx) | 188, 197, 217 |
| [features/opening-types/editor/CriterionScopeItem.tsx](../../apps/hiring/src/features/opening-types/editor/CriterionScopeItem.tsx) | 62, 72, 82, 104 |
| [features/opening-types/editor/OpeningTypeDefinition.tsx](../../apps/hiring/src/features/opening-types/editor/OpeningTypeDefinition.tsx) | 43 |
| [features/opening-types/editor/OpeningTypeScope.tsx](../../apps/hiring/src/features/opening-types/editor/OpeningTypeScope.tsx) | 102 |
| [features/opening-types/editor/OpeningTypeView.tsx](../../apps/hiring/src/features/opening-types/editor/OpeningTypeView.tsx) | 110, 118, 152, 234, 238 |
| [features/opening-types/library/OpeningTypesView.tsx](../../apps/hiring/src/features/opening-types/library/OpeningTypesView.tsx) | 21 |
| [features/openings/blueprint/OpeningBlueprintDefinition.tsx](../../apps/hiring/src/features/openings/blueprint/OpeningBlueprintDefinition.tsx) | 52 |
| [features/openings/blueprint/OpeningBlueprintReload.tsx](../../apps/hiring/src/features/openings/blueprint/OpeningBlueprintReload.tsx) | 22, 31, 35 |
| [features/openings/blueprint/OpeningBlueprintSections.tsx](../../apps/hiring/src/features/openings/blueprint/OpeningBlueprintSections.tsx) | 87, 126, 135, 144 |
| [features/openings/editor/OpeningDefinition.tsx](../../apps/hiring/src/features/openings/editor/OpeningDefinition.tsx) | 57, 134, 162, 190, 225 |
| [features/openings/editor/OpeningRequirement.tsx](../../apps/hiring/src/features/openings/editor/OpeningRequirement.tsx) | 110, 131, 185 |
| [features/openings/editor/OpeningTypePicker.tsx](../../apps/hiring/src/features/openings/editor/OpeningTypePicker.tsx) | 83, 129 |
| [features/openings/editor/OpeningView.tsx](../../apps/hiring/src/features/openings/editor/OpeningView.tsx) | 116, 205, 209 |
| [features/openings/library/OpeningsView.tsx](../../apps/hiring/src/features/openings/library/OpeningsView.tsx) | 21 |
| [features/openings/preparation/OpeningPreparationReviewForm.tsx](../../apps/hiring/src/features/openings/preparation/OpeningPreparationReviewForm.tsx) | 85, 104 |
| [features/openings/preparation/OpeningTeamForm.tsx](../../apps/hiring/src/features/openings/preparation/OpeningTeamForm.tsx) | 75, 88 |
| [features/openings/preparation/OpeningTeamPersonPicker.tsx](../../apps/hiring/src/features/openings/preparation/OpeningTeamPersonPicker.tsx) | 71 |
| [features/shared/HiringArchiveButton.tsx](../../apps/hiring/src/features/shared/HiringArchiveButton.tsx) | 32, 43, 47 |
| [features/shared/HiringSaveControls.tsx](../../apps/hiring/src/features/shared/HiringSaveControls.tsx) | 42, 48, 58, 62 |
| [shared/criteria/CriterionRevisionPicker.tsx](../../apps/hiring/src/shared/criteria/CriterionRevisionPicker.tsx) | 119, 150 |
| [shared/criteria/CriterionSuggestionCard.tsx](../../apps/hiring/src/shared/criteria/CriterionSuggestionCard.tsx) | 54 |
| [shared/people/PagedPersonPicker.tsx](../../apps/hiring/src/shared/people/PagedPersonPicker.tsx) | 81 |

### `apps/operator/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [app/WorkforceShell.tsx](../../apps/operator/src/app/WorkforceShell.tsx) | 43, 51 |
| [features/allowances/AllowanceEditor.tsx](../../apps/operator/src/features/allowances/AllowanceEditor.tsx) | 98, 119, 123, 180, 207, 211 |

### `packages/ui/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [components/alert-dialog.tsx](../../packages/ui/src/components/alert-dialog.tsx) | 129, 143 |
| [components/code-block.tsx](../../packages/ui/src/components/code-block.tsx) | 20 |
| [components/collection-pagination.tsx](../../packages/ui/src/components/collection-pagination.tsx) | 49, 63 |
| [components/collection-results.tsx](../../packages/ui/src/components/collection-results.tsx) | 40, 94 |
| [components/collection-settings.tsx](../../packages/ui/src/components/collection-settings.tsx) | 45, 71, 91, 100 |
| [components/combobox.tsx](../../packages/ui/src/components/combobox.tsx) | 42, 67, 234 |
| [components/field-select.tsx](../../packages/ui/src/components/field-select.tsx) | 127, 135 |
| [components/input-group.tsx](../../packages/ui/src/components/input-group.tsx) | 93 |
| [components/library-collection.tsx](../../packages/ui/src/components/library-collection.tsx) | 62, 100 |
| [components/notifications.tsx](../../packages/ui/src/components/notifications.tsx) | 46 |
| [components/query-content.tsx](../../packages/ui/src/components/query-content.tsx) | 33 |
| [components/sheet.tsx](../../packages/ui/src/components/sheet.tsx) | 76 |
| [components/trace.tsx](../../packages/ui/src/components/trace.tsx) | 8 |
| [components/unsaved-changes-dialog.tsx](../../packages/ui/src/components/unsaved-changes-dialog.tsx) | 40, 44 |

### `packages/app-shell/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [CustomerShell.tsx](../../packages/app-shell/src/CustomerShell.tsx) | 56, 70, 126 |
| [OrganizationSwitcher.tsx](../../packages/app-shell/src/OrganizationSwitcher.tsx) | 97, 102 |
| [PortalAccountMenu.tsx](../../packages/app-shell/src/PortalAccountMenu.tsx) | 20, 35, 38 |
| [PortalNavigationMenu.tsx](../../packages/app-shell/src/PortalNavigationMenu.tsx) | 48 |
| [PortalRouteError.tsx](../../packages/app-shell/src/PortalRouteError.tsx) | 18 |
| [ThemeSwitcher.tsx](../../packages/app-shell/src/ThemeSwitcher.tsx) | 25 |

### `packages/assistant/src`

<!-- prettier-ignore -->
<!-- prettier-ignore -->
| File | Opening lines |
| --- | --- |
| [formatting/FormattableMarkdownField.tsx](../../packages/assistant/src/formatting/FormattableMarkdownField.tsx) | 25 |
| [formatting/TextFormattingDialog.tsx](../../packages/assistant/src/formatting/TextFormattingDialog.tsx) | 66, 117, 124, 134 |
| [index.tsx](../../packages/assistant/src/index.tsx) | 85, 114, 118, 159 |

## Verification boundary

Research changed only this file and left it unstaged. No application implementation, index snapshot, dependency or database content was changed; no browser host, build or test suite was started. Before implementing, verify menu-to-dialog focus return, escape dismissal, destructive confirmations, guards/pending commands, organization/record scope, keyboard/touch use and narrow layouts in the isolated browser workflow. Run the repository's required formatting, lint and relevant build checks for the actual code changes.
