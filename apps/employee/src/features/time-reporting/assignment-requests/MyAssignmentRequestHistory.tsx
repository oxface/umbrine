import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { MyAssignmentRequest } from './api';
import { useMyAssignmentRequestHistory } from './useMyAssignmentRequests';

// The server pages the caller's decided requests newest first; the browser never sorts or slices.
export function MyAssignmentRequestHistory({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('projects');
  const list = useServerCollection();
  const history = useMyAssignmentRequestHistory(organizationSlug, list.page);
  const total = Number(history.data?.totalCount ?? 0);
  const label = t(($) => $.assignmentRequestHistory);
  const columns: ColumnDef<typeof collectionTableFeatures, MyAssignmentRequest>[] = [
    { id: 'date', header: t(($) => $.requestWorkDate), accessorKey: 'workDate' },
    {
      id: 'description',
      header: t(($) => $.requestWorkDescription),
      cell: ({ row }) => (
        <span className="whitespace-pre-wrap wrap-break-word">{row.original.description}</span>
      ),
    },
    {
      id: 'status',
      header: t(($) => $.requestStatus),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {t(($) => $.assignmentRequestStatus[row.original.status])}
        </Badge>
      ),
    },
    {
      id: 'decisionNote',
      header: t(($) => $.requestDecisionNote),
      cell: ({ row }) => (
        <span className="whitespace-pre-wrap wrap-break-word">
          {row.original.decisionNote || '—'}
        </span>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: history.data?.items ?? [],
    columns,
    enableSorting: false,
    manualPagination: true,
    autoResetPageIndex: false,
    rowCount: total,
    getRowId: (row) => row.id,
    state: { pagination: list.page },
  });

  return (
    <section
      aria-label={label}
      className="min-w-0 overflow-hidden rounded-xl border border-border bg-card"
    >
      <h2 className="m-0 px-4 pt-4 text-base">{label}</h2>
      <ErrorMessage error={history.error} />
      {history.isPending ? (
        <p role="status" className="p-4">
          {t(($) => $.loadingAssignmentRequests)}
        </p>
      ) : history.data?.items.length ? (
        <CollectionResults
          table={table}
          label={label}
          identityColumn="date"
          recordLabel={(request) => request.workDate}
        />
      ) : (
        !history.error && (
          <Empty>
            <EmptyTitle>{t(($) => $.noAssignmentRequests)}</EmptyTitle>
          </Empty>
        )
      )}
      <CollectionPagination
        total={total}
        {...list.page}
        onPageChange={list.setPageIndex}
        onPageSizeChange={list.setPageSize}
      />
    </section>
  );
}
