import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { InterviewPreparation, PreparedSection } from './api';

export function PreparationSectionChecks({
  record,
  section,
  analysis,
  pending,
}: {
  record: InterviewPreparation;
  section: PreparedSection['section'];
  analysis: InterviewPreparation['analysis'][number] | undefined;
  pending: boolean;
}) {
  const { t } = useTranslation('hiring');
  if (pending || !analysis)
    return (
      <p role="status" className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviewPreparation.saveToAnalyze'])}
      </p>
    );

  if (!section.criterionSlugs.length)
    return (
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $['interviewPreparation.structuralSection'])}
      </p>
    );

  const missing = section.criterionSlugs.filter(
    (slug) => !analysis.coveredCriterionSlugs.includes(slug),
  );
  const difference =
    section.minutes == null
      ? null
      : Number(section.minutes) - Number(analysis.selectedKnownMinutes);
  return (
    <section
      aria-label={t(($) => $['interviewPreparation.sectionCoverage'])}
      className="grid gap-3 rounded-lg bg-muted p-4"
    >
      <div className="flex flex-wrap gap-2">
        <Badge variant="outline">
          {section.minutes == null
            ? t(($) => $['interviewPreparation.selectedTime'], {
                minutes: analysis.selectedKnownMinutes,
                unknown: analysis.selectedUnknownDurations,
              })
            : t(($) => $['interviewPreparation.plannedTime'], {
                minutes: analysis.selectedKnownMinutes,
                budget: section.minutes,
              })}
        </Badge>
        <Badge variant={missing.length ? 'outline' : 'secondary'}>
          {t(($) => $['interviewPreparation.contentCoverage'], {
            covered: analysis.coveredCriterionSlugs.length,
            total: section.criterionSlugs.length,
          })}
        </Badge>
      </div>
      {difference !== null && (
        <p className="m-0 text-sm">
          {t(
            ($) =>
              $[
                difference > 0
                  ? 'interviewPreparation.timeRemaining'
                  : difference < 0
                    ? 'interviewPreparation.timeOver'
                    : 'interviewPreparation.timeMatched'
              ],
            { minutes: Math.abs(difference) },
          )}
        </p>
      )}
      {Number(analysis.selectedUnknownDurations) > 0 && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.warning.selectedDurationUnknown'])}
        </p>
      )}
      {missing.length > 0 && (
        <p className="m-0 text-sm">
          {t(($) => $['interviewPreparation.uncoveredCriteria'], {
            names: missing
              .map(
                (slug) => record.pool.coverage.find((x) => x.criterionSlug === slug)?.name ?? slug,
              )
              .join(', '),
          })}
        </p>
      )}
      {analysis.warningCodes.includes('qualification-gap') && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.warning.qualificationGap'])}
        </p>
      )}
      {analysis.warningCodes.includes('material-unavailable') && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['interviewPreparation.warning.materialUnavailable'])}
        </p>
      )}
      <p className="m-0 text-xs text-muted-foreground">
        {t(($) => $['interviewPreparation.coverageHelp'])}
      </p>
    </section>
  );
}
