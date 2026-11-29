import { createElement } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useStaffSession } from '@umbrine/auth/staff';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { operatorClient } from '@umbrine/api-client/operator';
import type { components } from '@umbrine/api-client/operator-schema';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useTranslation } from '@umbrine/i18n';
import { OrganizationStatusBadge } from './OrganizationStatusBadge';
type Organization = components['schemas']['OperationsOrganization'];

export function useOrganizations() {
  const session = useStaffSession();
  const list = useServerCollection();
  const { t } = useTranslation('operator');
  const query = useQuery({
    queryKey: ['operations-organizations', session.data?.id, list.query],
    queryFn: () =>
      operatorClient.GET('/api/operations/organizations', { params: { query: list.query } }),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Organization>[] = [
    { id: 'name', accessorFn: (row) => row.name, header: t(($) => $.name), enableSorting: false },
    { id: 'slug', accessorFn: (row) => row.slug, header: t(($) => $.slug), enableSorting: false },
    {
      id: 'kind',
      accessorFn: (row) => t(($) => $[row.isDemo ? 'demo' : 'regular']),
      header: t(($) => $.organizationKind),
      enableSorting: false,
    },
    {
      id: 'availability',
      header: t(($) => $.availability),
      enableSorting: false,
      cell: ({ row }) => createElement(OrganizationStatusBadge, { active: row.original.isActive }),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: query.data?.items ?? [],
    columns,
    state: { pagination: list.page },
    manualPagination: true,
    manualSorting: true,
    getRowId: (row) => row.id,
  });
  return { list, query, table };
}
