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
  publishedRevision: number | string | null;
};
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

export function useLibraryTable({
  list,
  items,
  total,
  preferenceKey,
  untitled,
}: {
  list: ReturnType<typeof useServerCollection>;
  items: LibrarySummary[];
  total: number | string;
  preferenceKey: string;
  untitled: string;
}) {
  const { t } = useTranslation('hiring');
  const [preferences, setPreferences] = useLocalPreferences(
    preferenceKey,
    defaultPreferences,
    parsePreferences,
  );
  const labels = {
    name: t(($) => $['name']),
    state: t(($) => $['state']),
    published: t(($) => $['published']),
  };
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
