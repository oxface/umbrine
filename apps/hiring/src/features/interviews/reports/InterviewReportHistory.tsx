import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { AuditHistory } from '@umbrine/ui/components/audit-history';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { Markdown } from '@umbrine/ui/components/markdown';
import { InterviewGuidancePanel } from '../InterviewMaterialDetails';
import { overallRatings } from './report-assessment';
import { reportApi } from './api';

export function InterviewReportHistory({
  organizationSlug,
  interviewSlug,
}: {
  organizationSlug: string;
  interviewSlug: string;
}) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: ['interview-report-history', account.user.id, organizationSlug, interviewSlug, page],
    queryFn: () => reportApi.history(organizationSlug, interviewSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  return (
    <div className="grid gap-4">
      <AuditHistory
        title={t(($) => $['report.history'])}
        entries={query.data?.items}
        pending={query.isPending}
        error={query.error}
        actorName={(id) => (id === account.user.id ? account.user.displayName : undefined)}
        renderEvent={(entry) => ({
          title:
            Number(entry.schemaVersion) === 1 &&
            [
              'interview.report-applied',
              'interview.report-saved',
              'interview.report-completed',
              'interview.report-revision-started',
            ].includes(entry.action)
              ? t(
                  ($) =>
                    $[
                      entry.action === 'interview.report-applied'
                        ? 'report.applied'
                        : entry.action === 'interview.report-completed'
                          ? 'report.completeResult'
                          : entry.action === 'interview.report-revision-started'
                            ? 'report.startRevision'
                            : 'report.saved'
                    ],
                )
              : t(($) => $['unknownEvent']),
          details:
            Number(entry.schemaVersion) === 1 ? (
              <ReportHistoryDetails payload={entry.details} />
            ) : undefined,
        })}
      />
      <CollectionPagination
        total={Number(query.data?.totalCount ?? 0)}
        {...page}
        onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
        onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
      />
    </div>
  );
}
function ReportHistoryDetails({ payload }: { payload: unknown }) {
  const { t } = useTranslation('hiring');
  if (!payload || typeof payload !== 'object') return null;
  const row = payload as {
    Content?: {
      Summary?: string;
      Findings?: {
        CriterionSlug: string;
        LevelKey: string | null;
        Evidence: string;
        Comment: string;
        RequirementGap?: string | null;
      }[];
    };
    ImpressionComment?: string;
    OverallRating?: string | null;
    SourcesSnapshot?: { Key: string; Label: string; Text: string }[];
    Rubrics?: {
      Slug: string;
      Content: { Name: string; Levels: { Key: string; Label: string }[] };
    }[];
  };
  const rating = overallRatings.find((value) => value === row.OverallRating);
  return (
    <div className="grid gap-3">
      <Markdown>{row.Content?.Summary ?? ''}</Markdown>
      {rating && (
        <p className="m-0 text-sm">
          {t(($) => $['report.overallRating'])}: {t(($) => $[`report.rating.${rating}`])}
        </p>
      )}
      <Markdown>{row.ImpressionComment ?? ''}</Markdown>
      {row.Content?.Findings?.map((finding) => (
        <section key={finding.CriterionSlug} className="grid gap-2 border-t border-border pt-3">
          <p className="m-0 text-sm font-medium">
            {row.Rubrics?.find((criterion) => criterion.Slug === finding.CriterionSlug)?.Content
              .Name ?? finding.CriterionSlug}
            {' · '}
            {finding.LevelKey == null
              ? t(($) => $['report.unassessed'])
              : (row.Rubrics?.find(
                  (criterion) => criterion.Slug === finding.CriterionSlug,
                )?.Content.Levels.find((level) => level.Key === finding.LevelKey)?.Label ??
                finding.LevelKey)}
          </p>
          <Markdown>{finding.Evidence}</Markdown>
          <Markdown>{finding.Comment}</Markdown>
          {finding.RequirementGap && (
            <div className="rounded-lg border border-border bg-muted p-3">
              <Markdown>{finding.RequirementGap}</Markdown>
            </div>
          )}
        </section>
      ))}
      {row.SourcesSnapshot && (
        <InterviewGuidancePanel title={t(($) => $['report.retainedSources'])}>
          <div className="grid gap-4">
            {row.SourcesSnapshot.map((source, index) => (
              <section key={source.Key}>
                <p className="mb-2 text-sm font-medium">
                  {t(($) => $['report.source'], { number: index + 1 })}
                </p>
                <Markdown>{source.Text}</Markdown>
              </section>
            ))}
          </div>
        </InterviewGuidancePanel>
      )}
    </div>
  );
}
