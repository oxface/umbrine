import { RotateCcwIcon } from 'lucide-react';
import { useState } from 'react';
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { api, type Exclusion } from '../api';
import { exclusionDisplay } from './exclusion-display';

export function InterviewContentExclusionsView({
  organizationSlug,
  criterionSlug,
}: {
  organizationSlug: string;
  criterionSlug?: string;
}) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const account = useAccount();
  const client = useQueryClient();
  const [page, setPage] = useState({ pageIndex: 0, pageSize: 25 });
  const queryKey = [
    'interview-content-exclusions',
    account.user.id,
    organizationSlug,
    criterionSlug,
    page,
  ];
  const query = useQuery({
    queryKey,
    queryFn: () => api.exclusions(organizationSlug, { ...page, criterionSlug }),
    meta: { errorDisplay: 'inline' },
  });
  const restore = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: (id: string) => api.restoreExclusion(organizationSlug, id),
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({
          queryKey: ['interview-content-exclusions', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interview-content-list', account.user.id, organizationSlug],
        }),
        client.invalidateQueries({
          queryKey: ['interview-content', account.user.id, organizationSlug],
        }),
      ]);
    },
  });
  const labels = {
    untitled: t(($) => $['content.untitled']),
    hidden: t(($) => $['content.exclusionHidden']),
  };
  const display = (row: Exclusion) => exclusionDisplay(row, labels);
  const columns: ColumnDef<typeof collectionTableFeatures, Exclusion>[] = [
    {
      id: 'name',
      header: t(($) => $['name']),
      accessorFn: (row) => display(row).name,
    },
    {
      id: 'prompt',
      header: t(($) => $['content.prompt']),
      accessorFn: (row) => display(row).prompt,
      cell: ({ row }) => {
        const shown = display(row.original);
        return shown.isHidden ? (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['content.exclusionHiddenHelp'])}
          </p>
        ) : (
          <p className="m-0 line-clamp-4 whitespace-pre-wrap text-sm">{shown.prompt}</p>
        );
      },
    },
    { id: 'reason', header: t(($) => $['content.exclusionReason']), accessorKey: 'reason' },
    {
      id: 'created',
      header: t(($) => $['content.excludedAt']),
      accessorKey: 'createdAt',
      cell: ({ row }) => (
        <time dateTime={row.original.createdAt}>
          {formatDateTime(row.original.createdAt, undefined, locale)}
        </time>
      ),
    },
    {
      id: 'actions',
      header: t(($) => $['content.restoreSuggestion']),
      cell: ({ row }) => (
        <Button
          variant="outline"
          disabled={restore.isPending}
          onClick={() => restore.mutate(row.original.id)}
        >
          <RotateCcwIcon aria-hidden="true" />
          {t(($) => $['content.restoreSuggestion'])}
        </Button>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    getRowId: (row) => row.id,
    manualSorting: true,
    manualPagination: true,
    enableSorting: false,
  });
  return (
    <section className="grid gap-4" aria-label={t(($) => $['content.exclusions'])}>
      <p className="m-0 text-sm text-muted-foreground">{t(($) => $['content.exclusionsHelp'])}</p>
      <ErrorMessage error={restore.error} />
      <QueryContent state={query} loading={t(($) => $['content.loading'])}>
        {(result) => (
          <>
            {result.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $['content.exclusions'])}
                identityColumn="name"
                recordLabel={(row) => display(row).name}
              />
            ) : (
              <p className="text-sm">{t(($) => $['content.noExclusions'])}</p>
            )}
            <CollectionPagination
              total={Number(result.totalCount)}
              {...page}
              onPageChange={(pageIndex) => setPage((previous) => ({ ...previous, pageIndex }))}
              onPageSizeChange={(pageSize) => setPage({ pageIndex: 0, pageSize })}
            />
          </>
        )}
      </QueryContent>
    </section>
  );
}
