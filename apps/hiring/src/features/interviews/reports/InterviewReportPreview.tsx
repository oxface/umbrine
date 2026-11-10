import { useTranslation } from '@umbrine/i18n';
import { Markdown } from '@umbrine/ui/components/markdown';
import { InterviewReportConcerns } from './InterviewReportConcerns';
import type { InterviewReport, InterviewReportContent } from './api';

export function InterviewReportPreview({
  content,
  criteria,
}: {
  content: InterviewReportContent;
  criteria: InterviewReport['interview']['criteria'];
}) {
  const { t } = useTranslation('hiring');
  return (
    <div className="grid gap-5">
      <InterviewReportConcerns content={content} criteria={criteria} />
      <Markdown>{content.summary}</Markdown>
      {content.findings.map((finding) => {
        const criterion = criteria.find((item) => item.slug === finding.criterionSlug);
        return (
          <section
            key={finding.criterionSlug}
            className="grid gap-3 rounded-lg border border-border p-4"
          >
            <h3 className="m-0 text-base font-medium">
              {criterion?.content.name ?? finding.criterionSlug}
            </h3>
            <p className="m-0 text-sm text-muted-foreground">
              {finding.levelKey == null
                ? t(($) => $['report.unassessed'])
                : (criterion?.content.levels.find((level) => level.key === finding.levelKey)
                    ?.label ?? finding.levelKey)}
            </p>
            <Markdown>{finding.evidence}</Markdown>
            <Markdown>{finding.comment}</Markdown>
            {finding.sourceKeys.length > 0 && (
              <p className="m-0 text-xs text-muted-foreground">
                {t(($) => $['report.sourceReferenceCount'], { count: finding.sourceKeys.length })}
              </p>
            )}
          </section>
        );
      })}
    </div>
  );
}
