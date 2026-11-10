import { useMutation } from '@tanstack/react-query';
import { CopyIcon, CheckIcon } from 'lucide-react';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import type { Completion } from './report-export';
import { assessmentSummaryText, assessmentText } from './report-export';

export function InterviewReportCopyActions({ report }: { report: Completion }) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const rating = report.overallRating;
  const copy = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (scope: 'summary' | 'assessment') => {
      const labels = {
        concerns: t(($) => $['report.concerns']),
        belowTarget: t(($) => $['report.belowTarget']),
        recommendation: t(($) => $['report.recommendation']),
        rating: rating ? t(($) => $[`report.rating.${rating}`]) : t(($) => $['report.noOpinion']),
        summary: t(($) => $['report.summary']),
        level: t(($) => $['report.level']),
        unassessed: t(($) => $['report.unassessed']),
        evidence: t(($) => $['report.evidence']),
        comment: t(($) => $['report.comment']),
        gap: t(($) => $['report.requirementGap']),
        revision: t(($) => $['report.revision'], { number: report.revision }),
        completed: formatDateTime(report.completedAt, undefined, locale),
      };
      return navigator.clipboard.writeText(
        scope === 'summary'
          ? assessmentSummaryText(report, labels)
          : assessmentText(report, labels),
      );
    },
  });
  return (
    <div className="grid gap-2">
      <div className="flex flex-wrap gap-2">
        {(['summary', 'assessment'] as const).map((scope) => {
          const copied = copy.isSuccess && copy.variables === scope;
          return (
            <Button
              key={scope}
              variant="outline"
              size="sm"
              disabled={copy.isPending}
              onClick={() => copy.mutate(scope)}
            >
              {copied ? <CheckIcon aria-hidden="true" /> : <CopyIcon aria-hidden="true" />}
              {t(
                ($) =>
                  $[
                    copied
                      ? 'report.copied'
                      : scope === 'summary'
                        ? 'report.copySummary'
                        : 'report.copyAssessment'
                  ],
              )}
            </Button>
          );
        })}
      </div>
      <ErrorMessage error={copy.error} />
    </div>
  );
}
