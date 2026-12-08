import { useTable } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { Empty, EmptyTitle } from '@umbrine/ui/components/empty';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { ProjectColumn } from '../projects/ProjectCollection';
import type { AssignmentRequest } from './api';
import { useAssignmentRequestHistory } from './useAssignmentRequests';

// The server pages decided requests newest first; the browser never sorts or slices a page.
export function AssignmentRequestHistory({
  organizationSlug,
  columns,
  recordLabel,
}: {
  organizationSlug: string;
  columns: ProjectColumn<AssignmentRequest>[];
  recordLabel: (request: AssignmentRequest) => string;
}) {
  const { t } = useTranslation('projects');
  const list = useServerCollection();
  const history = useAssignmentRequestHistory(organizationSlug, list.page);
  const total = Number(history.data?.totalCount ?? 0);
  const label = t(($) => $.assignmentRequestHistory);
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
      <ErrorMessage error={history.error} />
      {history.isPending ? (
        <p role="status" className="p-5">
          {t(($) => $.loadingAssignmentRequests)}
        </p>
      ) : history.data?.items.length ? (
        <CollectionResults
          table={table}
          label={label}
          identityColumn="name"
          recordLabel={recordLabel}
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
