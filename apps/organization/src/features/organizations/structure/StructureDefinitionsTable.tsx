import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { kindLabels, type StructureDefinition } from './api';

export function StructureDefinitionsTable({
  records,
  parentLabels,
  locations,
  onOpen,
}: {
  records: StructureDefinition[];
  parentLabels: ReadonlyMap<string, string>;
  locations: boolean;
  onOpen?: (row: StructureDefinition) => void;
}) {
  const { t } = useTranslation('organization');
  const columns: ColumnDef<typeof collectionTableFeatures, StructureDefinition>[] = [
    { accessorKey: 'name', header: t(($) => $['structure.name']) },
    {
      accessorKey: 'kind',
      header: t(($) => $['structure.kind']),
      cell: ({ row }) => t(($) => $[kindLabels[row.original.kind]]),
    },
    {
      id: 'parent',
      accessorFn: (row) => (row.parentId ? (parentLabels.get(row.parentId) ?? '') : ''),
      header: t(($) => $['structure.parent']),
      cell: (cell) => cell.getValue<string>() || '—',
    },
    {
      id: 'status',
      accessorFn: (row) => Boolean(row.archivedAt),
      header: t(($) => $['structure.status']),
      cell: ({ row }) => (
        <Badge variant={row.original.archivedAt ? 'secondary' : 'outline'}>
          {t(($) => $[row.original.archivedAt ? 'structure.archived' : 'structure.active'])}
        </Badge>
      ),
    },
  ];
  const table = useTable({
    data: records,
    columns: locations
      ? columns.filter(
          (column) =>
            column.id === 'status' || ('accessorKey' in column && column.accessorKey === 'name'),
        )
      : columns,
    features: collectionTableFeatures,
    getRowId: (row) => row.id,
    manualPagination: true,
  });

  return (
    <CollectionResults
      table={table}
      compact
      label={t(($) => $[locations ? 'structure.locations' : 'structure.units'])}
      identityColumn="name"
      recordLabel={(row) => row.name}
      onOpenRecord={onOpen}
    />
  );
}
