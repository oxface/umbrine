import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import { useLocalPreferences } from '@umbrine/ui/hooks/use-local-preferences';

export type LibrarySummary = {
  slug: string;
  name: string;
  hasDraft: boolean;
  isArchived?: boolean;
  questionCount?: number | string;
  exerciseCount?: number | string;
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

export function useLibraryTable({
  list,
  items,
  total,
  preferenceKey,
  untitled,
  additionalColumns = [],
}: {
  list: ReturnType<typeof useServerCollection>;
  items: LibrarySummary[];
  total: number | string;
  preferenceKey: string;
  untitled: string;
  additionalColumns?: (ColumnDef<typeof collectionTableFeatures, LibrarySummary> & {
    id: string;
    header: string;
  })[];
}) {
  const { t } = useTranslation('hiring');
  const labels: Record<string, string> = {
    name: t(($) => $['name']),
    state: t(($) => $['state']),
    published: t(($) => $['published']),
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
  const name = (record: LibrarySummary) => record.name || untitled;
  const columns: ColumnDef<typeof collectionTableFeatures, LibrarySummary>[] = [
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
          ? t(($) => $['content.archived'])
          : record.hasDraft
            ? t(($) => $['draft'])
            : t(($) => $['published']),
      cell: ({ row }) => (
        <Badge variant="secondary">
          {row.original.isArchived
            ? t(($) => $['content.archived'])
            : row.original.hasDraft
              ? t(($) => $['draft'])
              : t(($) => $['published'])}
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
export type LibraryTable = ReturnType<typeof useLibraryTable>;
