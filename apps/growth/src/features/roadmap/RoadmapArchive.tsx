import { RefreshCwIcon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { roadmapApi, type RoadmapSummary } from './api';
import { sharedRoadmapsApi } from '../mentoring/api';

export function RoadmapArchive({
  organizationSlug,
  userId,
  sharedPersonSlug,
}: {
  organizationSlug: string;
  userId: string;
  sharedPersonSlug?: string;
}) {
  const { t } = useTranslation('roadmap');
  const list = useServerCollection();
  const query = useQuery({
    queryKey: sharedPersonSlug
      ? ['growth-shared', userId, organizationSlug, sharedPersonSlug, 'roadmaps', list.page]
      : ['growth-roadmaps', userId, organizationSlug, list.page],
    queryFn: () =>
      sharedPersonSlug
        ? sharedRoadmapsApi.roadmaps(organizationSlug, sharedPersonSlug, list.page)
        : roadmapApi.list(organizationSlug, list.page),
    meta: { errorDisplay: 'inline' },
  });
  const name = (row: RoadmapSummary) => row.title || t(($) => $.untitledRoadmap);
  const columns: ColumnDef<typeof collectionTableFeatures, RoadmapSummary>[] = [
    { id: 'title', header: t(($) => $.roadmapName), accessorFn: name, enableSorting: false },
    {
      id: 'state',
      header: t(($) => $.roadmapStatus),
      enableSorting: false,
      cell: ({ row }) => (
        <Badge variant={row.original.state === 'active' ? 'default' : 'secondary'}>
          {t(($) => $[row.original.state])}
        </Badge>
      ),
    },
    {
      id: 'created',
      header: t(($) => $.createdAt),
      accessorFn: (row) => formatDateTime(row.createdAt),
      enableSorting: false,
    },
    {
      id: 'closed',
      header: t(($) => $.closedAt),
      accessorFn: (row) => (row.closedAt ? formatDateTime(row.closedAt) : '—'),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    manualPagination: true,
    manualSorting: true,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.id,
    state: { pagination: list.page },
  });
  return (
    <section className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2>{t(($) => $.roadmapHistory)}</h2>
        <Button variant="outline" disabled={query.isFetching} onClick={() => void query.refetch()}>
          <RefreshCwIcon aria-hidden="true" />
          {t(($) => $.refresh)}
        </Button>
      </div>
      <p className="text-sm text-muted-foreground">{t(($) => $.roadmapHistoryHelp)}</p>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {data.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $.roadmapHistory)}
                identityColumn="title"
                recordLabel={name}
                recordLink={(row) =>
                  sharedPersonSlug ? (
                    <Link
                      className="font-medium text-primary hover:underline"
                      to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
                      params={{ organizationSlug, personSlug: sharedPersonSlug }}
                      search={{ roadmap: row.id }}
                    >
                      {name(row)}
                    </Link>
                  ) : (
                    <Link
                      className="font-medium text-primary hover:underline"
                      to="/organizations/$organizationSlug/roadmap"
                      params={{ organizationSlug }}
                      search={{ roadmap: row.id }}
                    >
                      {name(row)}
                    </Link>
                  )
                }
              />
            ) : (
              <p className="p-6">{t(($) => $.noRoadmaps)}</p>
            )}
            <CollectionPagination
              total={Number(data.totalCount)}
              pageIndex={list.page.pageIndex}
              pageSize={list.page.pageSize}
              onPageChange={list.setPageIndex}
              onPageSizeChange={list.setPageSize}
            />
          </div>
        )}
      </QueryContent>
    </section>
  );
}
