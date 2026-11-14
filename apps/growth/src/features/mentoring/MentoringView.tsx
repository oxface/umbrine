import { ContextHelp } from '@umbrine/app-shell/help';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { UsersIcon, RefreshCwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { QueryContent } from '@umbrine/ui/components/query-content';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { mentoringApi, type MentoringSummary } from './api';
import { useMentoringAccess } from './useMentoringAccess';
import { ParticipantEditor } from './ParticipantEditor';

export function MentoringView({
  organizationSlug,
  personSlug,
  onSelect,
}: {
  organizationSlug: string;
  personSlug?: string;
  onSelect: (person?: string) => void;
}) {
  const { t } = useTranslation('mentoring');
  const access = useMentoringAccess(organizationSlug);
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['growth-mentoring', access.userId, organizationSlug, list.query],
    queryFn: () => mentoringApi.list(organizationSlug, list.query),
    enabled: access.coordinate,
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, MentoringSummary>[] = [
    {
      id: 'person',
      header: t(($) => $.employee),
      accessorKey: 'displayName',
      enableSorting: false,
    },
    {
      id: 'mentors',
      header: t(($) => $.mentors),
      accessorKey: 'mentorCount',
      enableSorting: false,
    },
    {
      id: 'readers',
      header: t(($) => $.readers),
      accessorKey: 'readerCount',
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.status),
      enableSorting: false,
      cell: ({ row }) => (
        <span>
          {t(($) => (row.original.hasRoadmap ? $.started : $.notStarted))}
          {Number(row.original.unavailableCount) > 0 && (
            <span className="block text-muted-foreground">
              {t(($) => $.unavailableCount, { count: Number(row.original.unavailableCount) })}
            </span>
          )}
        </span>
      ),
    },
    {
      id: 'actions',
      header: t(($) => $.participants),
      enableSorting: false,
      cell: ({ row }) => (
        <Button
          size="sm"
          variant="outline"
          onClick={() => onSelect(row.original.personSlug)}
          aria-label={t(($) => $.managePerson, { name: row.original.displayName })}
        >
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
    getRowId: (row) => row.personSlug,
    rowCount: Number(query.data?.totalCount ?? 0),
    state: { pagination: list.page },
  });
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <div className="flex items-start gap-2">
            <h1>{t(($) => $.mentoring)}</h1>
            <ContextHelp
              label={t(($) => $.mentoring)}
              article="growth/mentoring"
              section="assign"
            />
          </div>
          <p>{t(($) => $.mentoringHelp)}</p>
        </div>
        {access.coordinate && (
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
      {!access.query.isPending && !access.query.error && !access.coordinate && (
        <p>{t(($) => $.noAccess)}</p>
      )}
      {access.coordinate && (
        <>
          <TextField label={t(($) => $.search)} value={list.search} onChange={list.setSearch} />
          <QueryContent state={query} loading={t(($) => $.loading)}>
            {(data) => (
              <div className="overflow-hidden rounded-xl border border-border bg-card">
                {data.items.length ? (
                  <CollectionResults
                    table={table}
                    label={t(($) => $.mentoring)}
                    identityColumn="person"
                    recordLabel={(row) => row.displayName}
                    onOpenRecord={(row) => onSelect(row.personSlug)}
                    selectedRecordId={personSlug}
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
          {personSlug && (
            <ParticipantEditor
              key={`${access.userId}:${organizationSlug}:${personSlug}`}
              organizationSlug={organizationSlug}
              personSlug={personSlug}
              userId={access.userId}
              onClose={() => onSelect()}
            />
          )}
        </>
      )}
    </div>
  );
}
