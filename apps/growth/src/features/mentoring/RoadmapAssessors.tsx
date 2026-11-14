import { useState } from 'react';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { RefreshCwIcon, UsersIcon } from 'lucide-react';
import { formatDateTime, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { assessorsApi, type AssessorSummary } from './assessors-api';
import { AssessorEditor } from './AssessorEditor';

export function RoadmapAssessors({
  organizationSlug,
  personSlug,
  userId,
}: {
  organizationSlug: string;
  personSlug: string;
  userId: string;
}) {
  const { t } = useTranslation('objectiveReviews');
  const { t: roadmapText } = useTranslation('roadmap');
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 10 });
  const [selected, setSelected] = useState<string | null>(null);
  const query = useQuery({
    queryKey: ['growth-assessor-roadmaps', userId, organizationSlug, personSlug, page],
    queryFn: () => assessorsApi.list(organizationSlug, personSlug, page.pageIndex, page.pageSize),
    meta: { errorDisplay: 'inline' },
  });
  const current = selected ?? query.data?.items[0]?.roadmapId;
  const columns: ColumnDef<typeof collectionTableFeatures, AssessorSummary>[] = [
    {
      id: 'roadmap',
      header: roadmapText(($) => $.plan),
      accessorFn: (row) => formatDateTime(row.createdAt),
      enableSorting: false,
    },
    {
      id: 'state',
      header: t(($) => $.status),
      accessorFn: (row) => roadmapText(($) => $[row.state]),
      enableSorting: false,
    },
    {
      id: 'count',
      header: t(($) => $.assessors),
      accessorKey: 'assessorCount',
      enableSorting: false,
    },
    {
      id: 'pending',
      header: t(($) => $.pendingReviews),
      accessorKey: 'pendingReviewCount',
      enableSorting: false,
    },
    {
      id: 'actions',
      header: t(($) => $.assessors),
      enableSorting: false,
      cell: ({ row }) => (
        <Button size="sm" variant="outline" onClick={() => setSelected(row.original.roadmapId)}>
          <UsersIcon aria-hidden="true" />
          {t(($) => $.manage)}
        </Button>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    manualPagination: true,
    manualSorting: true,
    getRowId: (row) => row.roadmapId,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: page },
  });
  return (
    <div className="space-y-5">
      <div className="flex items-start gap-2">
        <h3>{t(($) => $.assignment)}</h3>
        <ContextHelp
          label={t(($) => $.assignment)}
          article="growth/mentoring"
          section="assessment"
        />
      </div>
      <p className="text-sm">{t(($) => $.assignmentHelp)}</p>
      <Button variant="outline" disabled={query.isFetching} onClick={() => void query.refetch()}>
        <RefreshCwIcon aria-hidden="true" />
        {t(($) => $.refresh)}
      </Button>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) => (
          <>
            {data.items.length ? (
              <div className="overflow-hidden rounded-xl border border-border bg-card">
                <CollectionResults
                  table={table}
                  label={t(($) => $.assignment)}
                  identityColumn="roadmap"
                  recordLabel={(row) => formatDateTime(row.createdAt)}
                  onOpenRecord={(row) => setSelected(row.roadmapId)}
                  selectedRecordId={current}
                />
                <CollectionPagination
                  total={Number(data.totalCount)}
                  {...page}
                  onPageChange={(pageIndex) => {
                    setPage((previous) => ({ ...previous, pageIndex }));
                    setSelected(null);
                  }}
                  onPageSizeChange={(pageSize) => {
                    setPage({ pageIndex: 0, pageSize });
                    setSelected(null);
                  }}
                />
              </div>
            ) : (
              <p>{t(($) => $.noRoadmaps)}</p>
            )}
            {current && data.items.some((item) => item.roadmapId === current) && (
              <AssessorEditor
                key={current}
                organizationSlug={organizationSlug}
                personSlug={personSlug}
                userId={userId}
                roadmapId={current}
              />
            )}
          </>
        )}
      </QueryContent>
    </div>
  );
}
