import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '../components/badge';
import { collectionTableFeatures } from '../lib/collection-table';
import { useServerCollection } from './use-server-collection';
import { useLocalPreferences } from './use-local-preferences';

export type LibrarySummary = {
  slug: string;
  name: string;
  hasDraft: boolean;
  isArchived?: boolean;
  publishedRevision: number | string | null;
};
type ColumnPreferences = { order: string[]; visible: Record<string, boolean> };
function parsePreferences(value: unknown, defaults: ColumnPreferences): ColumnPreferences {
  if (!value || typeof value !== 'object') return defaults;
  const record = value as Partial<ColumnPreferences>;
  return {
    order:
      Array.isArray(record.order) &&
      record.order.length === defaults.order.length &&
      new Set(record.order).size === defaults.order.length &&
      record.order.every((id) => defaults.order.includes(id))
        ? record.order
        : defaults.order,
    visible: Object.fromEntries(
      defaults.order.map((id) => [id, id === 'name' || record.visible?.[id] !== false]),
    ),
  };
}

export function useLibraryTable<T extends LibrarySummary = LibrarySummary>({
  list,
  items,
  total,
  preferenceKey,
  untitled,
  additionalColumns = [],
}: {
  list: ReturnType<typeof useServerCollection>;
  items: T[];
  total: number | string;
  preferenceKey: string;
  untitled: string;
  additionalColumns?: (ColumnDef<typeof collectionTableFeatures, T> & {
    id: string;
    header: string;
  })[];
}) {
  const { t } = useTranslation('common');
  const labels: Record<string, string> = {
    name: t(($) => $['library.name']),
    state: t(($) => $['library.state']),
    published: t(($) => $['library.published']),
    ...Object.fromEntries(additionalColumns.map((column) => [column.id, column.header])),
  };
  const defaultPreferences: ColumnPreferences = {
    order: Object.keys(labels),
    visible: Object.fromEntries(Object.keys(labels).map((id) => [id, true])),
  };
  const [preferences, setPreferences] = useLocalPreferences(
    preferenceKey,
    defaultPreferences,
    (value) => parsePreferences(value, defaultPreferences),
  );
  const name = (record: T) => record.name || untitled;
  const columns: ColumnDef<typeof collectionTableFeatures, T>[] = [
    {
      id: 'name',
      header: labels.name,
      accessorFn: name,
      enableHiding: false,
    },
    {
      id: 'state',
      header: labels.state,
      enableSorting: false,
      accessorFn: (record) =>
        record.isArchived
          ? t(($) => $['library.archived'])
          : record.hasDraft
            ? t(($) => $['library.draft'])
            : t(($) => $['library.published']),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {row.original.isArchived
            ? t(($) => $['library.archived'])
            : row.original.hasDraft
              ? t(($) => $['library.draft'])
              : t(($) => $['library.published'])}
        </Badge>
      ),
    },
    {
      id: 'published',
      header: labels.published,
      accessorFn: (record) => record.publishedRevision ?? '',
      cell: ({ row }) =>
        row.original.publishedRevision === null
          ? t(($) => $['library.unpublished'])
          : t(($) => $['library.revision'], { number: row.original.publishedRevision }),
    },
    ...additionalColumns,
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: items,
    columns,
    manualSorting: true,
    manualPagination: true,
    enableMultiSort: false,
    enableSortingRemoval: false,
    autoResetPageIndex: false,
    rowCount: Number(total),
    getRowId: (record) => record.slug,
    state: {
      sorting: list.sorting,
      pagination: list.page,
      columnOrder: preferences.order,
      columnVisibility: preferences.visible,
    },
    onSortingChange: list.setSorting,
  });
  return { list, table, labels, name, preferences, setPreferences, defaultPreferences };
}
export type LibraryTable<T extends LibrarySummary = LibrarySummary> = ReturnType<
  typeof useLibraryTable<T>
>;
