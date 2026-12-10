import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { ContextHelp } from '@umbrine/app-shell/help';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { PageLayout } from '@umbrine/ui/components/page-layout';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { baselineApi, type BaselineReviewItem } from './baseline-api';
import { BaselineReviewPanel } from './BaselineReviewPanel';

export function BaselineConfirmationQueue({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('assessmentHistory');
  const { t: tCommon } = useTranslation('common');
  const { user } = useAccount();
  const locale = useLocale();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const [selected, setSelected] = useState<string>();
  const baseKey = ['assigned-historical-baselines', user.id, organizationSlug];
  const query = useQuery({
    queryKey: [...baseKey, page],
    queryFn: () => baselineApi.assigned(organizationSlug, page),
    meta: { errorDisplay: 'inline' },
  });
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const columns: ColumnDef<typeof collectionTableFeatures, BaselineReviewItem>[] = [
    { id: 'skill', header: t(($) => $.skillName), accessorKey: 'sourceSkillName' },
    { id: 'person', header: t(($) => $.baselineEmployee), accessorKey: 'personName' },
    {
      id: 'source',
      header: t(($) => $.baselineSource),
      cell: ({ row }) => (
        <div className="grid gap-0.5">
          <span>{row.original.sourceName}</span>
          <span className="text-xs text-muted-foreground">
            {dates.format(new Date(row.original.assessedOn))}
          </span>
        </div>
      ),
    },
    { id: 'rating', header: t(($) => $.baselineSourceRating), accessorKey: 'sourceRating' },
    {
      id: 'status',
      header: t(($) => $.baselineStatus),
      cell: ({ row }) => <Badge variant="secondary">{t(($) => $[row.original.status])}</Badge>,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: query.data?.items ?? [],
    getRowId: (row) => row.id,
    manualPagination: true,
    enableSorting: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: page },
  });
  return (
    <PageLayout>
      <div className="flex items-center gap-2">
        <h1 className="m-0">{t(($) => $.baselineQueueTitle)}</h1>
        <ContextHelp
          section="confirm-baseline"
          article="growth/assessment-history"
          label={t(($) => $.baselineQueueTitle)}
        />
      </div>
      <QueryContent state={query} loading={t(($) => $.loading)}>
        {(data) =>
          data.items.length ? (
            <div className="overflow-hidden rounded-lg border border-border">
              <CollectionResults
                table={table}
                label={t(($) => $.baselineQueueTitle)}
                identityColumn="skill"
                recordLabel={(row) => row.sourceSkillName}
                onOpenRecord={(row) => setSelected(row.id)}
                selectedRecordId={selected}
                columnWidths={{
                  skill: '22%',
                  person: '22%',
                  source: '26%',
                  rating: '15%',
                  status: '15%',
                }}
              />
              {Number(data.totalCount) > page.pageSize && (
                <CollectionPagination
                  {...page}
                  total={Number(data.totalCount)}
                  onPageChange={(pageIndex) => setPage({ ...page, pageIndex })}
                  onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
                />
              )}
            </div>
          ) : page.pageIndex > 0 && Number(data.totalCount) > 0 ? (
            <div className="grid justify-items-start gap-3">
              <p role="status" className="m-0 text-muted-foreground">
                {tCommon(($) => $['collection-pagination.emptyPage'])}
              </p>
              <Button
                variant="outline"
                onClick={() => setPage((current) => ({ ...current, pageIndex: 0 }))}
              >
                {tCommon(($) => $['collection-pagination.firstPage'])}
              </Button>
            </div>
          ) : (
            <p className="m-0 text-muted-foreground">{t(($) => $.baselineQueueEmpty)}</p>
          )
        }
      </QueryContent>
      {selected && (
        <BaselineReviewPanel
          key={selected}
          organizationSlug={organizationSlug}
          requestId={selected}
          onClose={() => setSelected(undefined)}
          queueKey={baseKey}
        />
      )}
    </PageLayout>
  );
}
