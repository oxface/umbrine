import { ContextHelp } from '@umbrine/app-shell/help';
import { SaveIcon } from 'lucide-react';
import { Link, useNavigate } from '@tanstack/react-router';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useRoadmapAccess } from '../roadmap/useRoadmapAccess';
import { assessmentApi } from './api';

export function AssessmentHistoryView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('assessmentHistory');
  const access = useRoadmapAccess(organizationSlug);
  const list = useServerCollection();
  const navigate = useNavigate();
  const query = useQuery({
    queryKey: ['growth-assessments', access.userId, organizationSlug, list.page],
    queryFn: () => assessmentApi.list(organizationSlug, list.page.pageIndex, list.page.pageSize),
    enabled: access.allowed,
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    mutationFn: () => assessmentApi.create(organizationSlug),
    onSuccess: (record) =>
      navigate({
        to: '/organizations/$organizationSlug/assessment-history/$assessmentSlug',
        params: { organizationSlug, assessmentSlug: record.slug },
      }),
    meta: { errorDisplay: 'inline' },
  });
  type Row = NonNullable<typeof query.data>['items'][number];
  const name = (row: Row) => row.title || t(($) => $.untitled);
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    { id: 'title', header: t(($) => $.name), accessorFn: name, enableSorting: false },
    {
      id: 'date',
      header: t(($) => $.date),
      accessorFn: (row) => row.asOf ?? '',
      enableSorting: false,
    },
    {
      id: 'state',
      header: t(($) => $.state),
      accessorFn: (row) => t(($) => $[row.state]),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    manualSorting: true,
    manualPagination: true,
    autoResetPageIndex: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.slug,
    state: { pagination: list.page },
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.title)}</h1>
            <ContextHelp
              label={t(($) => $.title)}
              article="growth/assessment-history"
              section="record"
            />
          </div>
          <p>{t(($) => $.intro)}</p>
        </div>
        {access.allowed && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <SaveIcon aria-hidden="true" />
            {t(($) => $.newRecord)}
          </Button>
        )}
      </div>
      <p className="text-sm">{t(($) => $.sourceBoundary)}</p>
      <ErrorMessage error={access.query.error ?? query.error ?? create.error} />
      {!access.query.isPending && !access.allowed && !access.query.error && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.allowed && query.isPending && <p role="status">{t(($) => $.loading)}</p>}
      {query.data && (
        <section className="overflow-hidden rounded-xl border border-border bg-card">
          {query.data.items.length ? (
            <CollectionResults
              table={table}
              label={t(($) => $.title)}
              identityColumn="title"
              recordLabel={name}
              recordLink={(record) => (
                <Link
                  to="/organizations/$organizationSlug/assessment-history/$assessmentSlug"
                  params={{ organizationSlug, assessmentSlug: record.slug }}
                />
              )}
            />
          ) : (
            <p className="p-6">{t(($) => $.empty)}</p>
          )}
          <CollectionPagination
            total={Number(query.data.totalCount)}
            pageIndex={list.page.pageIndex}
            pageSize={list.page.pageSize}
            onPageChange={list.setPageIndex}
            onPageSizeChange={list.setPageSize}
          />
        </section>
      )}
    </div>
  );
}
