import { useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { SaveStatus } from '@umbrine/ui/components/save-status';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { AssignedReviewRequestPanel } from './AssignedReviewRequestPanel';
import { assignedReviewRequestsApi, type ReviewRequest } from './requests-api';

export function AssignedReviewRequests({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('performanceReviews');
  const locale = useLocale();
  const { user } = useAccount();
  const cache = useQueryClient();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const [selectedId, setSelectedId] = useState<string>();
  const [declined, setDeclined] = useState(false);
  const key = ['assigned-performance-review-requests', user.id, organizationSlug];
  const query = useQuery({
    queryKey: [...key, page],
    queryFn: () => assignedReviewRequestsApi.list(organizationSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const items = query.data?.items ?? [];
  const selected = items.find((item) => item.id === selectedId);
  const columns: ColumnDef<typeof collectionTableFeatures, ReviewRequest>[] = [
    { id: 'employee', accessorKey: 'employeeName', header: t(($) => $.person) },
    {
      id: 'requestedAt',
      accessorFn: (record) => formatDateTime(record.requestedAt, undefined, locale),
      header: t(($) => $.requestedAt),
    },
    {
      id: 'status',
      header: t(($) => $.requestStatus),
      cell: ({ row }) => <Badge variant="secondary">{t(($) => $[row.original.status])}</Badge>,
    },
    {
      id: 'note',
      header: t(($) => $.requestNote),
      cell: ({ row }) => <span className="line-clamp-2">{row.original.note || '—'}</span>,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: items,
    getRowId: (row) => row.id,
    manualPagination: true,
    enableSorting: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: page },
  });

  return (
    <div className="grid gap-4">
      {declined && <SaveStatus state="saved" label={t(($) => $.requestDeclined)} />}
      <QueryContent state={query} loading={t(($) => $.requestsLoading)}>
        {(data) =>
          items.length > 0 ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $.assignedRequests)}
                identityColumn="employee"
                recordLabel={(record) => record.employeeName}
                onOpenRecord={(record) => {
                  setDeclined(false);
                  setSelectedId(record.id);
                }}
                selectedRecordId={selectedId}
                columnWidths={{ employee: '23%', requestedAt: '20%', status: '17%', note: '40%' }}
              />
              <CollectionPagination
                total={Number(data.totalCount)}
                {...page}
                onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
              />
            </div>
          ) : (
            <p className="m-0 text-sm text-muted-foreground">{t(($) => $.noAssignedRequests)}</p>
          )
        }
      </QueryContent>
      {selected && (
        <AssignedReviewRequestPanel
          key={selected.id}
          organizationSlug={organizationSlug}
          request={selected}
          onClose={() => setSelectedId(undefined)}
          onPrepared={() => cache.invalidateQueries({ queryKey: key })}
          onDeclined={async () => {
            setSelectedId(undefined);
            await cache.invalidateQueries({ queryKey: key });
            setDeclined(true);
          }}
        />
      )}
    </div>
  );
}
