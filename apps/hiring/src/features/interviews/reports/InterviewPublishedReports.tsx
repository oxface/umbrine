import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
  SheetDescription,
} from '@umbrine/ui/components/sheet';
import { CompletedReport } from './InterviewReportResult';
import { reportApi, type InterviewPublishedReportSummary } from './api';

export function InterviewPublishedReports({
  organizationSlug,
  interviewSlug,
  staged,
}: {
  organizationSlug: string;
  interviewSlug: string;
  staged: boolean;
}) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const account = useAccount();
  const [selected, setSelected] = useState<string | null>(null);
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const query = useQuery({
    queryKey: [
      'interview-published-reports',
      account.user.id,
      organizationSlug,
      interviewSlug,
      page,
    ],
    queryFn: () => reportApi.publishedReports(organizationSlug, interviewSlug, page),
    refetchInterval: 15000,
    meta: { errorDisplay: 'inline' },
  });
  const selectedQuery = useQuery({
    queryKey: [
      'interview-published-report',
      account.user.id,
      organizationSlug,
      interviewSlug,
      selected,
    ],
    queryFn: () => reportApi.publishedReport(organizationSlug, interviewSlug, selected!),
    enabled: selected !== null,
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, InterviewPublishedReportSummary>[] = [
    { id: 'author', header: t(($) => $['report.author']), accessorKey: 'authorName' },
    {
      id: 'revision',
      header: t(($) => $['report.revisionColumn']),
      accessorFn: (row) => t(($) => $['report.revision'], { number: row.revision }),
    },
    {
      id: 'date',
      header: t(($) => $['report.completedAt']),
      accessorKey: 'completedAt',
      cell: ({ row }) => (
        <time dateTime={row.original.completedAt}>
          {formatDateTime(row.original.completedAt, undefined, locale)}
        </time>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    getRowId: (row) => row.id,
    manualPagination: true,
    manualSorting: true,
    enableSorting: false,
  });
  return (
    <section className="grid gap-4" aria-label={t(($) => $['report.publishedAssessments'])}>
      <h2 className="m-0 text-lg font-semibold">{t(($) => $['report.publishedAssessments'])}</h2>
      <QueryContent state={query} loading={t(($) => $['report.loading'])}>
        {(result) => (
          <>
            {result.peerAvailability !== 'Available' && (
              <p role="status" className="m-0 text-sm text-muted-foreground">
                {t(
                  ($) =>
                    $[
                      result.peerAvailability === 'AwaitingRequiredAssessments'
                        ? 'report.waitingPeerPublications'
                        : 'report.ownPublicationsOnly'
                    ],
                )}
              </p>
            )}
            {result.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $['report.publishedAssessments'])}
                identityColumn="author"
                recordLabel={(row) =>
                  `${row.authorName} · ${t(($) => $['report.revision'], { number: row.revision })}`
                }
                onOpenRecord={(row) => setSelected(row.id)}
              />
            ) : result.peerAvailability === 'Available' ? (
              <p className="text-sm text-muted-foreground">{t(($) => $['report.noCompletions'])}</p>
            ) : null}
            <CollectionPagination
              {...page}
              total={Number(result.totalCount)}
              onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
              onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
            />
          </>
        )}
      </QueryContent>
      <Sheet open={selected !== null} onOpenChange={(open) => !open && setSelected(null)}>
        <SheetContent side="fullscreen" className="overflow-y-auto">
          <SheetHeader>
            <SheetTitle>{t(($) => $['report.completeResult'])}</SheetTitle>
            <SheetDescription>
              {t(($) => $[staged ? 'report.completionStageHelp' : 'report.completionHelp'])}
            </SheetDescription>
          </SheetHeader>
          {selected && (
            <div className="p-4">
              <QueryContent state={selectedQuery} loading={t(($) => $['report.loading'])}>
                {(report) => <CompletedReport report={report} staged={staged} />}
              </QueryContent>
            </div>
          )}
        </SheetContent>
      </Sheet>
    </section>
  );
}
