import { useQuery, useMutation } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useHiringPermissions } from '@/shared/access/useHiringPermissions';
import { candidatesApi } from './api';
import type { components } from '@umbrine/api-client/schema';
type Summary = components['schemas']['CandidateSummary'];
export function useCandidatesList(organizationSlug: string) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const list = useServerCollection();
  const navigate = useNavigate();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['candidates', account.user.id, organizationSlug, list.query],
    queryFn: () => candidatesApi.list(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => candidatesApi.create(organizationSlug),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/candidates/$candidateSlug',
        params: { organizationSlug, candidateSlug: result.slug },
      }),
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Summary>[] = [
    {
      id: 'name',
      header: t(($) => $['candidate.name']),
      accessorFn: (row) => row.name || t(($) => $['candidate.untitled']),
    },
  ];
  columns.push({
    id: 'email',
    header: t(($) => $['candidate.email']),
    accessorFn: (row) => row.email,
    enableSorting: false,
  });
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
    getRowId: (row) => row.slug,
    state: { sorting: list.sorting, pagination: list.page },
    onSortingChange: list.setSorting,
  });
  return { list, query, create, table, permissions };
}
