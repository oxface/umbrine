import { ContextHelp } from '@umbrine/app-shell/help';
import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { Link } from '@tanstack/react-router';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { TextField } from '@umbrine/ui/components/text-field';
import { ErrorMessage } from '@umbrine/ui/components/error-message';
import { interviewsApi, type InterviewSummary } from './api';

export function InterviewsList({
  organizationSlug,
  considerationSlug,
}: {
  organizationSlug: string;
  considerationSlug?: string;
}) {
  const { t, i18n } = useTranslation('hiring');
  const account = useAccount();
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['interviews', account.user.id, organizationSlug, considerationSlug, list.query],
    queryFn: () => interviewsApi.list(organizationSlug, list.query, considerationSlug),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, InterviewSummary>[] = [
    {
      id: 'name',
      header: t(($) => $['interviews.candidate']),
      accessorFn: (row) => row.candidateName,
    },
    {
      id: 'opening',
      header: t(($) => $['interviews.opening']),
      accessorFn: (row) => row.openingName,
    },
    {
      id: 'started',
      header: t(($) => $['interviews.started']),
      accessorFn: (row) => new Date(row.startedAt).toLocaleString(i18n.language),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    enableSorting: false,
    manualPagination: true,
    autoResetPageIndex: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.slug,
    state: { pagination: list.page },
  });
  return (
    <div className="grid gap-6">
      {!considerationSlug && (
        <div>
          <div className="flex min-w-0 items-start gap-2">
            <h1 className="mb-2">{t(($) => $['interviews.title'])}</h1>
            <ContextHelp
              article="hiring/interview"
              section="session"
              label={t(($) => $['interviews.title'])}
            />
          </div>
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $['interviews.description'])}
          </p>
        </div>
      )}
      <TextField
        label={t(($) => $['interviews.search'])}
        value={list.search}
        onChange={list.setSearch}
      />
      <ErrorMessage error={query.error} />
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        {query.isPending ? (
          <p role="status" className="p-5">
            {t(($) => $['interviews.loading'])}
          </p>
        ) : query.data?.items.length ? (
          <CollectionResults
            table={table}
            label={t(($) => $['interviews.title'])}
            identityColumn="name"
            recordLabel={(row) => row.candidateName}
            recordLink={(row) => (
              <Link
                to="/organizations/$organizationSlug/interviews/$interviewSlug"
                params={{ organizationSlug, interviewSlug: row.slug }}
              />
            )}
          />
        ) : (
          !query.error && <p className="p-5 text-sm">{t(($) => $['interviews.empty'])}</p>
        )}
        <CollectionPagination
          total={Number(query.data?.totalCount ?? 0)}
          {...list.page}
          onPageChange={list.setPageIndex}
          onPageSizeChange={list.setPageSize}
        />
      </div>
    </div>
  );
}
