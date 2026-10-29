import { Link, useNavigate } from '@tanstack/react-router';
import { useQuery, useMutation } from '@tanstack/react-query';
import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { useAccount } from '@umbrine/auth';
import { Badge } from '@umbrine/ui/components/badge';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLocalPreferences } from '@umbrine/ui/hooks/use-local-preferences';
import type { components } from '@umbrine/api-client/schema';
import { api } from '../api';
import { useHiringPermissions } from './useHiringPermissions';

type Summary = components['schemas']['CriterionSummary'];
const defaultPreferences = {
  order: ['name', 'state', 'published'],
  visible: { name: true, state: true, published: true } as Record<string, boolean>,
};
function parsePreferences(value: unknown) {
  if (!value || typeof value !== 'object') return defaultPreferences;
  const record = value as Partial<typeof defaultPreferences>;
  return {
    order:
      Array.isArray(record.order) &&
      record.order.length === 3 &&
      new Set(record.order).size === 3 &&
      record.order.every((x) => defaultPreferences.order.includes(x))
        ? record.order
        : defaultPreferences.order,
    visible: {
      name: true,
      state: record.visible?.state !== false,
      published: record.visible?.published !== false,
    },
  };
}

export function useCriteriaList(organizationSlug: string) {
  const { t } = useTranslation('hiring');
  const account = useAccount();
  const navigate = useNavigate();
  const list = useServerCollection();
  const permissions = useHiringPermissions(organizationSlug);
  const [preferences, setPreferences] = useLocalPreferences(
    `umbrine:criteria:columns:v1:${account.user.id}:${organizationSlug}`,
    defaultPreferences,
    parsePreferences,
  );
  const query = useQuery({
    queryKey: ['criteria', account.user.id, organizationSlug, list.query],
    queryFn: () => api.criteria(organizationSlug, list.query),
    meta: { errorDisplay: 'inline' },
  });
  const create = useMutation({
    meta: { errorDisplay: 'inline' },
    mutationFn: () => api.create(organizationSlug, account.csrfToken),
    onSuccess: (result) =>
      navigate({
        to: '/organizations/$organizationSlug/criteria/$criterionSlug',
        params: { organizationSlug, criterionSlug: result.slug },
      }),
  });
  const labels = {
    name: t(($) => $['name']),
    state: t(($) => $['state']),
    published: t(($) => $['published']),
  };
  const name = (record: Summary) => record.name || t(($) => $['untitled']);
  const columns: ColumnDef<typeof collectionTableFeatures, Summary>[] = [
    {
      id: 'name',
      header: labels.name,
      accessorFn: name,
      enableHiding: false,
      cell: ({ row }) => (
        <Link
          to="/organizations/$organizationSlug/criteria/$criterionSlug"
          params={{ organizationSlug, criterionSlug: row.original.slug }}
          className="font-medium text-primary hover:underline"
        >
          {name(row.original)}
        </Link>
      ),
    },
    {
      id: 'state',
      header: labels.state,
      enableSorting: false,
      accessorFn: (record) => (record.hasDraft ? t(($) => $['draft']) : t(($) => $['published'])),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {row.original.hasDraft ? t(($) => $['draft']) : t(($) => $['published'])}
        </Badge>
      ),
    },
    {
      id: 'published',
      header: labels.published,
      accessorFn: (record) => record.publishedRevision ?? '',
      cell: ({ row }) =>
        row.original.publishedRevision === null
          ? t(($) => $['unpublished'])
          : t(($) => $['revision'], { number: row.original.publishedRevision }),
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
    getRowId: (record) => record.slug,
    state: {
      sorting: list.sorting,
      pagination: list.page,
      columnOrder: preferences.order,
      columnVisibility: preferences.visible,
    },
    onSortingChange: list.setSorting,
  });
  return {
    list,
    permissions,
    query,
    create,
    table,
    labels,
    name,
    preferences,
    setPreferences,
    defaultPreferences,
  };
}
