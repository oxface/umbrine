import { TriangleAlertIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Markdown } from '@umbrine/ui/components/markdown';
import type { InterviewReport, InterviewReportContent } from './api';
import { reportConcerns } from './report-assessment';

export function InterviewReportConcerns({
  content,
  criteria,
}: {
  content: InterviewReportContent;
  criteria: InterviewReport['interview']['criteria'];
}) {
  const { t } = useTranslation('hiring');
  const concerns = reportConcerns(content, criteria);
  if (!concerns.length) return null;
  return (
    <section
      role="region"
      aria-label={t(($) => $['report.concerns'])}
      className="grid gap-3 rounded-lg border border-border bg-muted/40 p-4"
    >
      <h3 className="m-0 flex items-center gap-2 text-sm font-medium">
        <TriangleAlertIcon aria-hidden="true" className="size-4" />
        {t(($) => $['report.concerns'])}
      </h3>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['report.concernsHelp'])}</p>
      <ul className="m-0 grid gap-3 pl-4 text-sm">
        {concerns.map((concern) => (
          <li key={concern.criterion.slug}>
            <strong>{concern.criterion.content.name}</strong>
            {concern.unassessed && <span> · {t(($) => $['report.unassessed'])}</span>}
            {concern.belowTarget && (
              <span className="text-destructive"> · {t(($) => $['report.belowTarget'])}</span>
            )}
            {concern.requirementGap && <Markdown>{concern.requirementGap}</Markdown>}
          </li>
        ))}
      </ul>
    </section>
  );
}
