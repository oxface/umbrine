import { useState } from 'react';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatDateTime, formatNumber, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useInferenceRuns, type InferenceRun } from './useOperatorOperations';

export function InferenceRunsView({ slug }: { slug: string }) {
  const { t } = useTranslation('operator');
  const locale = useLocale();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const runs = useInferenceRuns(slug, page);
  const columns: ColumnDef<typeof collectionTableFeatures, InferenceRun>[] = [
    {
      id: 'started',
      header: t(($) => $.runStarted),
      enableSorting: false,
      accessorFn: (entry) => formatDateTime(entry.startedAt, undefined, locale),
    },
    {
      id: 'status',
      header: t(($) => $.runStatus),
      enableSorting: false,
      cell: ({ row }) => (
        <Badge variant={row.original.status === 'Failed' ? 'destructive' : 'secondary'}>
          {t(($) => $.runStatuses[row.original.status])}
        </Badge>
      ),
    },
    {
      id: 'finished',
      header: t(($) => $.runFinished),
      enableSorting: false,
      accessorFn: (entry) =>
        entry.finishedAt ? formatDateTime(entry.finishedAt, undefined, locale) : '—',
    },
    {
      id: 'reserved',
      header: t(($) => $.reservedForRun),
      enableSorting: false,
      accessorFn: (entry) => formatNumber(Number(entry.reservedTokens), locale),
    },
    {
      id: 'reported',
      header: t(($) => $.reportedForRun),
      enableSorting: false,
      accessorFn: (entry) =>
        entry.reportedTokens == null ? '—' : formatNumber(Number(entry.reportedTokens), locale),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: runs.data?.items ?? [],
    columns,
    state: { pagination: page },
    manualPagination: true,
    manualSorting: true,
    getRowId: (row) => row.id,
  });
  return (
    <div className="grid gap-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="m-0 text-base font-semibold">{t(($) => $.inferenceRuns)}</h2>
          <p className="mt-1 mb-0 text-sm text-muted-foreground">
            {t(($) => $.inferenceRunsDescription)}
          </p>
        </div>
        <Button variant="outline" disabled={runs.isFetching} onClick={() => void runs.refetch()}>
          {t(($) => $.refreshRuns)}
        </Button>
      </div>
      <QueryContent state={runs} loading={t(($) => $.loading)}>
        {(data) =>
          data.items.length ? (
            <div className="overflow-hidden rounded-xl border border-border bg-card">
              <CollectionResults
                table={table}
                label={t(($) => $.inferenceRuns)}
                identityColumn="started"
                recordLabel={(row) => formatDateTime(row.startedAt, undefined, locale)}
              />
              <CollectionPagination
                total={Number(data.totalCount)}
                {...page}
                onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
              />
            </div>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noRuns)}</p>
          )
        }
      </QueryContent>
    </div>
  );
}
