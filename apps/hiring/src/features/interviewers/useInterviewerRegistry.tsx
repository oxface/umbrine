import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { interviewersApi, type InterviewerExpertise } from './api';
export function useInterviewerRegistry(organizationSlug: string) {
  const account = useAccount();
  const { t } = useTranslation('hiring');
  const list = useServerCollection();
  const query = useQuery({
    queryKey: ['interviewer-registry', account.user.id, organizationSlug, list.query],
    queryFn: () => interviewersApi.list(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, InterviewerExpertise>[] = [
    { id: 'name', header: t(($) => $['pool.memberName']), accessorFn: (row) => row.displayName },
    {
      id: 'status',
      header: t(($) => $['pool.status']),
      enableSorting: false,
      accessorFn: (row) =>
        t(
          ($) =>
            $[
              !row.isAvailable
                ? 'registry.unavailable'
                : row.isAcceptingInterviews
                  ? 'registry.accepting'
                  : 'registry.paused'
            ],
        ),
    },
    {
      id: 'criteria',
      header: t(($) => $['expertise.criteria']),
      enableSorting: false,
      accessorFn: (row) =>
        row.criteria
          .map(
            (item) =>
              `${item.name} · ${item.maximumLevelLabel} · ${item.qualification.technologyContext || t(($) => $['technology.unspecified'])}${item.needsReview ? ` · ${t(($) => $['registry.needsReview'])}` : ''}`,
          )
          .join(', '),
      cell: ({ getValue }) => (
        <span
          className="max-w-sm line-clamp-3 whitespace-normal wrap-break-word"
          title={String(getValue())}
        >
          {String(getValue())}
        </span>
      ),
    },
    {
      id: 'technologies',
      header: t(($) => $['pool.technologies']),
      enableSorting: false,
      accessorFn: (row) => row.technologies.join(', '),
      cell: ({ getValue }) => (
        <span
          className="max-w-xs line-clamp-3 whitespace-normal wrap-break-word"
          title={String(getValue())}
        >
          {String(getValue())}
        </span>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    manualSorting: true,
    manualPagination: true,
    enableMultiSort: false,
    enableSortingRemoval: false,
    autoResetPageIndex: false,
    rowCount: Number(query.data?.totalCount ?? 0),
    getRowId: (row) => row.personId,
    state: { sorting: list.sorting, pagination: list.page },
    onSortingChange: list.setSorting,
  });
  return { list, query, table };
}
