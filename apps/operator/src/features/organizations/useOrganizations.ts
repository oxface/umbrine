import { useQuery } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { operatorClient } from '@umbrine/api-client/operator';
import { unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/operator-schema';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useTranslation } from '@umbrine/i18n';
type Organization = components['schemas']['OperationsOrganization'];

export function useOrganizations() {
  const list = useServerCollection();
  const { t } = useTranslation('operator');
  const query = useQuery({
    queryKey: ['operations-organizations', list.query],
    queryFn: () =>
      unwrap(
        operatorClient.GET('/api/operations/organizations', { params: { query: list.query } }),
      ),
    meta: { errorDisplay: 'inline' },
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Organization>[] = [
    { id: 'name', accessorFn: (row) => row.name, header: t(($) => $.name), enableSorting: false },
    { id: 'slug', accessorFn: (row) => row.slug, header: t(($) => $.slug), enableSorting: false },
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
