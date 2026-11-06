import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { PreparationSectionChecks } from './PreparationSectionChecks';
import { PreparationMaterialLinks } from './PreparationMaterialLinks';
import type { InterviewPreparation } from './api';
const warningKeys = {
  'participants-missing': 'interviewPreparation.warning.participantsMissing',
  'participant-unavailable': 'interviewPreparation.warning.participantUnavailable',
  'qualification-gap': 'interviewPreparation.warning.qualificationGap',
  'available-shortfall': 'interviewPreparation.warning.availableShortfall',
  'available-duration-unknown': 'interviewPreparation.warning.availableDurationUnknown',
  'material-unavailable': 'interviewPreparation.warning.materialUnavailable',
  'duplicate-material': 'interviewPreparation.warning.duplicateMaterial',
  'material-coverage-gap': 'interviewPreparation.warning.materialCoverageGap',
  'selected-duration-unknown': 'interviewPreparation.warning.selectedDurationUnknown',
  'selected-over-budget': 'interviewPreparation.warning.selectedOverBudget',
  'selected-under-budget': 'interviewPreparation.warning.selectedUnderBudget',
} as const;
export function PreparationFeasibility({
  record,
  organizationSlug,
  pending,
  analysis = record.analysis,
}: {
  record: InterviewPreparation;
  organizationSlug: string;
  pending: boolean;
  analysis?: InterviewPreparation['analysis'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <section
      aria-label={t(($) => $['interviewPreparation.feasibility'])}
      className="grid gap-4 rounded-xl border border-border bg-card p-5"
    >
      <h3 className="m-0 text-base font-semibold">
        {t(($) => $['interviewPreparation.feasibility'])}
      </h3>
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviewPreparation.feasibilityHelp'])}
      </p>
      {pending ? (
        <p role="status" className="m-0 text-sm">
          {t(($) => $['interviewPreparation.saveToAnalyze'])}
        </p>
      ) : (
        analysis.map((section) => {
          const blueprintSection =
            record.sections.find((x) => x.section.key === section.sectionKey)?.section ??
            record.blueprint.content.sections.find((x) => x.key === section.sectionKey);
          return (
            <div key={section.sectionKey} className="grid gap-3">
              <h4 className="m-0 text-sm font-medium">{blueprintSection?.title}</h4>
              {blueprintSection && (
                <PreparationSectionChecks
                  record={record}
                  section={blueprintSection}
                  analysis={section}
                  pending={false}
                />
              )}
              <div className="flex flex-wrap gap-2">
                <Badge variant="outline">
                  {t(($) => $['interviewPreparation.selectedTime'], {
                    minutes: section.selectedKnownMinutes,
                    unknown: section.selectedUnknownDurations,
                  })}
                </Badge>
                <Badge variant="secondary">
                  {t(($) => $['interviewPreparation.availableTime'], {
                    minutes: section.availableKnownMinutes,
                    unknown: section.availableUnknownDurations,
                  })}
                </Badge>
              </div>
              {section.warningCodes.length > 0 && (
                <ul className="m-0 list-disc space-y-2 pl-5 text-sm text-muted-foreground">
                  {section.warningCodes.map((code) => (
                    <li key={code}>
                      {code in warningKeys
                        ? t(($) => $[warningKeys[code as keyof typeof warningKeys]])
                        : t(($) => $['interviewPreparation.warning.unknown'])}
                    </li>
                  ))}
                </ul>
              )}
              {section.warningCodes.some((code) =>
                [
                  'available-shortfall',
                  'material-coverage-gap',
                  'selected-under-budget',
                  'available-duration-unknown',
                ].includes(code),
              ) && (
                <PreparationMaterialLinks
                  organizationSlug={organizationSlug}
                  record={record}
                  sectionKey={section.sectionKey}
                />
              )}
            </div>
          );
        })
      )}
    </section>
  );
}
