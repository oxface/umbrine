import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { sharedRoadmapsApi, type SharedSummary } from './api';
import { useMentoringAccess } from './useMentoringAccess';

export function SharedRoadmapsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('mentoring');
  const access = useMentoringAccess(organizationSlug);
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['growth-shared-list', access.userId, organizationSlug, list.query],
    queryFn: () => sharedRoadmapsApi.list(organizationSlug, list.query),
    enabled: access.shared,
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, SharedSummary>[] = [
    {
      id: 'person',
      header: t(($) => $.employee),
      accessorKey: 'displayName',
      enableSorting: false,
    },
    {
      id: 'role',
      header: t(($) => $.role),
      accessorFn: (row) =>
        [
          ...row.kinds.map((kind) => t(($) => $[kind])),
          ...(row.isAssessor ? [t(($) => $.assessor)] : []),
        ].join(', '),
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.roadmap),
      accessorFn: (row) => t(($) => (row.hasRoadmap ? $.started : $.notStarted)),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    manualPagination: true,
    manualSorting: true,
    getRowId: (row) => row.personSlug,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: list.page },
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.sharedRoadmaps)}</h1>
            <ContextHelp
              label={t(($) => $.sharedRoadmaps)}
              article="growth/mentoring"
              section="shared-work"
            />
          </div>
          <p>{t(($) => $.sharedHelp)}</p>
        </div>
        {access.shared && (
          <Button
            variant="outline"
            onClick={() => void query.refetch()}
            disabled={query.isFetching}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.refresh)}
          </Button>
        )}
      </div>
      <ErrorMessage error={access.query.error} />
      {!access.query.isPending && !access.query.error && !access.shared && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.shared && (
        <>
          <TextField
            label={t(($) => $.search)}
            maxLength={200}
            value={list.search}
            onChange={list.setSearch}
          />
          <QueryContent state={query} loading={t(($) => $.loading)}>
            {(data) => (
              <div className="overflow-hidden rounded-xl border border-border bg-card">
                {data.items.length ? (
                  <CollectionResults
                    table={table}
                    label={t(($) => $.sharedRoadmaps)}
                    identityColumn="person"
                    recordLabel={(row) => row.displayName}
                    recordLink={(row) => (
                      <Link
                        to="/organizations/$organizationSlug/shared-roadmaps/$personSlug"
                        params={{ organizationSlug, personSlug: row.personSlug }}
                      />
                    )}
                  />
                ) : (
                  <p className="p-6">{t(($) => (list.search ? $.empty : $.noShared))}</p>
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
        </>
      )}
    </div>
  );
}
