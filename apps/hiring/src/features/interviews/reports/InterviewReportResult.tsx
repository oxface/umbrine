import type { ReactNode } from 'react';
import type { Completion } from './report-export';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Card, CardHeader, CardTitle, CardContent } from '@umbrine/ui/components/card';
import { Markdown } from '@umbrine/ui/components/markdown';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { InterviewGuidancePanel } from '../InterviewMaterialDetails';
import { InterviewReportConcerns } from './InterviewReportConcerns';
import { InterviewReportCopyActions } from './InterviewReportCopyActions';
import { reportApi, type InterviewReportCompletion } from './api';

export function InterviewReportResult({
  organizationSlug,
  interviewSlug,
  completionId,
  staged,
}: {
  organizationSlug: string;
  interviewSlug: string;
  completionId: string;
  staged: boolean;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const query = useQuery({
    queryKey: [
      'interview-report-completion',
      account.user.id,
      organizationSlug,
      interviewSlug,
      completionId,
    ],
    queryFn: () => reportApi.completion(organizationSlug, interviewSlug, completionId),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <QueryContent state={query} loading={t(($) => $['report.loading'])}>
      {(report) => (
        <CompletedReport
          key={report.id}
          report={{ ...report, authorName: account.user.displayName }}
          staged={staged}
        >
          <PrivatePreparation report={report} />
        </CompletedReport>
      )}
    </QueryContent>
  );
}
export function CompletedReport({
  report,
  staged,
  children,
}: {
  report: Completion;
  staged: boolean;
  children?: ReactNode;
}) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const rating = report.overallRating;
  return (
    <Card role="region" aria-label={t(($) => $['report.completeResult'])}>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-4">
        <div className="grid gap-2">
          <CardTitle>
            {t(($) => $['report.completeResult'])} ·{' '}
            {t(($) => $['report.revision'], { number: report.revision })}
          </CardTitle>
          {report.authorName && <p className="m-0 font-medium">{report.authorName}</p>}
          <time dateTime={report.completedAt} className="text-sm text-muted-foreground">
            {formatDateTime(report.completedAt, undefined, locale)}
          </time>
        </div>
        <InterviewReportCopyActions report={report} />
      </CardHeader>
      <CardContent className="grid gap-6">
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $[staged ? 'report.completionStageHelp' : 'report.completionHelp'])}
        </p>
        <p className="m-0 font-medium">
          {t(($) => $['report.recommendation'])}:{' '}
          {rating ? t(($) => $[`report.rating.${rating}`]) : t(($) => $['report.noOpinion'])}
        </p>
        <InterviewReportConcerns content={report.content} criteria={report.criteria} />
        <section className="grid gap-3">
          <h2 className="m-0 text-lg font-semibold">{t(($) => $['report.summary'])}</h2>
          <Markdown>{report.content.summary}</Markdown>
        </section>
        {report.content.findings.map((finding) => {
          const criterion = report.criteria.find(
            (criterion) => criterion.slug === finding.criterionSlug,
          );
          const level = criterion?.content.levels.find((level) => level.key === finding.levelKey);
          return (
            <section key={finding.criterionSlug} className="grid gap-3 border-t border-border pt-5">
              <h3 className="m-0 text-base font-semibold">
                {criterion?.content.name ?? finding.criterionSlug}
              </h3>
              <p className="m-0 text-sm text-muted-foreground">
                {t(($) => $['report.level'])}: {level?.label ?? t(($) => $['report.unassessed'])}
              </p>
              {finding.evidence && (
                <div>
                  <p className="mb-2 text-sm font-medium">{t(($) => $['report.evidence'])}</p>
                  <Markdown>{finding.evidence}</Markdown>
                </div>
              )}
              {finding.comment && (
                <div>
                  <p className="mb-2 text-sm font-medium">{t(($) => $['report.comment'])}</p>
                  <Markdown>{finding.comment}</Markdown>
                </div>
              )}
              {finding.requirementGap && (
                <div className="rounded-lg border border-border bg-muted p-3">
                  <Markdown>{finding.requirementGap}</Markdown>
                </div>
              )}
            </section>
          );
        })}
        {children}
      </CardContent>
    </Card>
  );
}

function PrivatePreparation({ report }: { report: InterviewReportCompletion }) {
  const { t } = useTranslation('hiring');
  return (
    <InterviewGuidancePanel title={t(($) => $['report.privatePreparation'])}>
      <div className="grid gap-4">
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $['report.privatePreparationHelp'])}
        </p>
        {report.impressionComment && (
          <section>
            <h3 className="text-sm font-medium">{t(($) => $['report.impressionComment'])}</h3>
            <Markdown>{report.impressionComment}</Markdown>
          </section>
        )}
        {report.methods.organizationInstructions && (
          <section>
            <h3 className="text-sm font-medium">{t(($) => $['methods.organization'])}</h3>
            <Markdown>{report.methods.organizationInstructions}</Markdown>
          </section>
        )}
        {report.methods.personalInstructions && (
          <section>
            <h3 className="text-sm font-medium">{t(($) => $['methods.personal'])}</h3>
            <Markdown>{report.methods.personalInstructions}</Markdown>
          </section>
        )}
        {report.sources.map((source, index) => (
          <section key={source.key} className="grid gap-2">
            <h3 className="m-0 text-sm font-medium">
              {t(($) => $['report.source'], { number: index + 1 })}
            </h3>
            <div className="max-h-64 overflow-y-auto">
              <Markdown>{source.text}</Markdown>
            </div>
          </section>
        ))}
      </div>
    </InterviewGuidancePanel>
  );
}
