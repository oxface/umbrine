import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useAccount } from '@umbrine/auth';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useHiringPermissions } from '../../../shared/access/useHiringPermissions';
import { openingsApi } from '../api';
import type { components } from '@umbrine/api-client/schema';
type Summary = components['schemas']['OpeningSummary'];
export function useOpeningsList(organizationSlug: string) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const list = useServerCollection();
  const navigate = useNavigate();
  const client = useQueryClient();
  const permissions = useHiringPermissions(organizationSlug);
  const query = useQuery({
    queryKey: ['openings', account.user.id, organizationSlug, list.query],
    queryFn: () => openingsApi.list(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => openingsApi.create(organizationSlug),
    onSuccess: (result) => {
      void client.invalidateQueries({ queryKey: ['openings', account.user.id, organizationSlug] });
      return navigate({
        to: '/organizations/$organizationSlug/openings/$openingSlug',
        params: { organizationSlug, openingSlug: result.slug },
      });
    },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Summary>[] = [
    {
      id: 'code',
      header: t(($) => $['openings.code']),
      accessorFn: (row) => row.code || '—',
    },
    {
      id: 'name',
      header: t(($) => $['openings.name']),
      accessorFn: (row) => row.name || t(($) => $['openings.untitled']),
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
    getRowId: (row) => row.slug,
    state: { sorting: list.sorting, pagination: list.page },
    onSortingChange: list.setSorting,
  });
  return { list, query, create, table, permissions };
}
