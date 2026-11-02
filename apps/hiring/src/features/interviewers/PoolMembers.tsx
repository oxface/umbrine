import { useState } from 'react';
import { useTable, type ColumnDef, type SortingState } from '@tanstack/react-table';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Trash2Icon } from 'lucide-react';
import { Button } from '@umbrine/ui/components/button';
import { Badge } from '@umbrine/ui/components/badge';
import { TextField } from '@umbrine/ui/components/text-field';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { PoolMember } from './api';

export function PoolMembers({
  members,
  canMaintain,
  pending,
  onOpen,
  onRemove,
}: {
  members: PoolMember[];
  canMaintain: boolean;
  pending: boolean;
  onOpen: (member: PoolMember) => void;
  onRemove: (member: PoolMember) => void;
}) {
  const { t } = useTranslation('hiring');
  const locale = useLocale();
  const [search, setSearch] = useState('');
  const [sorting, setSorting] = useState<SortingState>([{ id: 'name', desc: false }]);
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });
  const name = (member: PoolMember) =>
    member.displayName ?? t(($) => $['pool.unknownMember'], { id: member.personId });
  const rows = members.filter((member) =>
    [
      name(member),
      ...member.expertise.technologies,
      ...member.expertise.criteria.map((x) => x.name),
    ]
      .join(' ')
      .toLocaleLowerCase(locale)
      .includes(search.trim().toLocaleLowerCase(locale)),
  );
  const columns: ColumnDef<typeof collectionTableFeatures, PoolMember>[] = [
    { id: 'name', header: t(($) => $['pool.memberName']), accessorFn: name },
    {
      id: 'status',
      header: t(($) => $['pool.status']),
      accessorFn: (member) =>
        member.isActive ? t(($) => $['pool.active']) : t(($) => $['pool.inactive']),
      cell: ({ row }) => (
        <Badge variant={row.original.isActive ? 'secondary' : 'outline'}>
          {t(($) => $[row.original.isActive ? 'pool.active' : 'pool.inactive'])}
        </Badge>
      ),
    },
    {
      id: 'technologies',
      header: t(($) => $['pool.technologies']),
      accessorFn: (member) => member.expertise.technologies.join(', '),
      enableSorting: false,
      cell: ({ row }) => (
        <div className="flex max-w-xs flex-wrap gap-1.5 whitespace-normal wrap-break-word">
          {row.original.expertise.technologies.map((label) => (
            <Badge key={label} variant="outline">
              {label}
            </Badge>
          ))}
        </div>
      ),
    },
    {
      id: 'criteria',
      header: t(($) => $['pool.areas']),
      accessorFn: (member) =>
        member.expertise.criteria.map((x) => `${x.name} · ${x.maximumLevelLabel}`).join(', '),
      enableSorting: false,
      cell: ({ getValue }) => (
        <span
          className="max-w-sm line-clamp-3 whitespace-normal wrap-break-word"
          title={String(getValue())}
        >
          {String(getValue())}
        </span>
      ),
    },
    ...(canMaintain
      ? [
          {
            id: 'actions',
            header: t(($) => $['pool.actions']),
            enableSorting: false,
            cell: ({ row }: { row: { original: PoolMember } }) => (
              <Button
                variant="ghost"
                size="icon"
                aria-label={t(($) => $['pool.remove'], { name: name(row.original) })}
                disabled={pending}
                onClick={() => onRemove(row.original)}
              >
                <Trash2Icon aria-hidden="true" />
              </Button>
            ),
          },
        ]
      : []),
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    getRowId: (row) => row.personId,
    state: { sorting, pagination },
    onSortingChange: setSorting,
    onPaginationChange: setPagination,
  });
  return (
    <div className="grid min-w-0 gap-4">
      <TextField
        label={t(($) => $['pool.search'])}
        value={search}
        onChange={(value) => {
          setSearch(value);
          setPagination((previous) => ({ ...previous, pageIndex: 0 }));
        }}
      />
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        {rows.length ? (
          <CollectionResults
            table={table}
            label={t(($) => $['pool.title'])}
            identityColumn="name"
            recordLabel={name}
            onOpenRecord={onOpen}
          />
        ) : (
          <p className="m-0 p-5 text-sm text-muted-foreground">{t(($) => $['pool.empty'])}</p>
        )}
        <CollectionPagination
          total={rows.length}
          {...pagination}
          onPageChange={(pageIndex) => setPagination((previous) => ({ ...previous, pageIndex }))}
          onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
        />
      </div>
    </div>
  );
}
