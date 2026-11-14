import { ContextHelp } from '@umbrine/app-shell/help';
import { Link } from '@tanstack/react-router';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useMentoringAccess } from '../mentoring/useMentoringAccess';
import { reviewApi, type ReviewSummary } from './api';
import { AssignedObjectivePanel } from './AssignedObjectivePanel';

export function MyReviewsView({
  organizationSlug,
  objectiveSlug,
  onSelect,
}: {
  organizationSlug: string;
  objectiveSlug?: string;
  onSelect: (slug?: string) => void;
}) {
  const { t } = useTranslation('objectiveReviews');
  const access = useMentoringAccess(organizationSlug);
  const allowed = access.approve || access.own;
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['growth-review-work', access.userId, organizationSlug, list.query],
    queryFn: () => reviewApi.work(organizationSlug, list.query),
    enabled: allowed,
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, ReviewSummary>[] = [
    {
      id: 'objective',
      header: t(($) => $.objective),
      accessorFn: (row) => row.title || t(($) => $.untitledObjective),
      enableSorting: false,
    },
    {
      id: 'employee',
      header: t(($) => $.employee),
      accessorKey: 'displayName',
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.status),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex flex-wrap gap-2">
          <Badge variant="secondary">{t(($) => $[row.original.status])}</Badge>
          {row.original.needsMyAction && <Badge variant="outline">{t(($) => $.needsAction)}</Badge>}
        </div>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    manualPagination: true,
    manualSorting: true,
    getRowId: (row) => row.objectiveSlug,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: list.page },
  });
  const link = (row: ReviewSummary) =>
    row.isOwn ? (
      <Link
        className="font-medium text-primary hover:underline"
        to="/organizations/$organizationSlug/roadmap"
        params={{ organizationSlug }}
        search={{ tab: 'objectives', objective: row.objectiveSlug, roadmap: row.roadmapId }}
      >
        {row.title || t(($) => $.untitledObjective)}
      </Link>
    ) : (
      <Link
        className="font-medium text-primary hover:underline"
        to="/organizations/$organizationSlug/reviews"
        params={{ organizationSlug }}
        search={{ objective: row.objectiveSlug }}
      >
        {row.title || t(($) => $.untitledObjective)}
      </Link>
    );
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.reviews)}</h1>
            <ContextHelp
              label={t(($) => $.reviews)}
              article="growth/objective-review"
              section="decision"
            />
          </div>
          <p>{t(($) => $.reviewsHelp)}</p>
        </div>
        {allowed && (
          <Button
            variant="outline"
            disabled={query.isFetching}
            onClick={() => void query.refetch()}
          >
            <RefreshCwIcon aria-hidden="true" />
            {t(($) => $.refresh)}
          </Button>
        )}
      </div>
      <ErrorMessage error={access.query.error} />
      {!access.query.isPending && !access.query.error && !allowed && <p>{t(($) => $.noAccess)}</p>}
      {allowed && (
        <>
          <TextField label={t(($) => $.search)} value={list.search} onChange={list.setSearch} />
          <QueryContent state={query} loading={t(($) => $.loading)}>
            {(data) => (
              <div className="overflow-hidden rounded-xl border border-border bg-card">
                {data.items.length ? (
                  <CollectionResults
                    table={table}
                    label={t(($) => $.reviews)}
                    identityColumn="objective"
                    recordLabel={(row) => row.title || t(($) => $.untitledObjective)}
                    recordLink={link}
                    selectedRecordId={objectiveSlug}
                  />
                ) : (
                  <p className="p-6">{t(($) => $.empty)}</p>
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
          {objectiveSlug && (
            <AssignedObjectivePanel
              key={`${access.userId}:${organizationSlug}:${objectiveSlug}`}
              organizationSlug={organizationSlug}
              objectiveSlug={objectiveSlug}
              onClose={() => onSelect()}
            />
          )}
        </>
      )}
    </div>
  );
}
