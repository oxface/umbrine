import { ActionsMenu } from '@umbrine/ui/components/actions-menu';
import { DropdownMenuItem } from '@umbrine/ui/components/dropdown-menu';
import { PencilIcon, Trash2Icon } from 'lucide-react';
import { useState } from 'react';
import { useTable, type ColumnDef, type SortingState } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { TextField } from '@umbrine/ui/components/text-field';
import { Button } from '@umbrine/ui/components/button';
import type { Tag } from './api';

export function TagCollection({
  tags,
  maintain,
  disabled,
  onEdit,
  onDelete,
}: {
  tags: Tag[];
  maintain: boolean;
  disabled: boolean;
  onEdit: (tag: Tag) => void;
  onDelete: (tag: Tag) => void;
}) {
  const { t } = useTranslation('growth');
  const [search, setSearch] = useState('');
  const [sorting, setSorting] = useState<SortingState>([
    { id: 'group', desc: false },
    { id: 'name', desc: false },
  ]);
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });
  const needle = search.trim().toLocaleLowerCase();
  const items = tags.filter((tag) =>
    `${tag.name} ${tag.group}`.toLocaleLowerCase().includes(needle),
  );
  const pageIndex = Math.min(
    pagination.pageIndex,
    Math.max(0, Math.ceil(items.length / pagination.pageSize) - 1),
  );
  const columns: ColumnDef<typeof collectionTableFeatures, Tag>[] = [
    {
      id: 'name',
      header: t(($) => $.tagName),
      accessorKey: 'name',
      cell: ({ row }) => (
        <span className="block max-w-sm whitespace-normal wrap-break-word">
          {row.original.name}
        </span>
      ),
    },
    {
      id: 'group',
      header: t(($) => $.tagGroup),
      accessorFn: (tag) => tag.group || t(($) => $.ungrouped),
      cell: ({ row }) => (
        <span className="block max-w-sm whitespace-normal wrap-break-word">
          {row.original.group || t(($) => $.ungrouped)}
        </span>
      ),
    },
    ...(maintain
      ? [
          {
            id: 'actions',
            header: t(($) => $.tagActions),
            enableSorting: false,
            cell: ({ row }) => (
              <div className="flex flex-wrap items-center gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  disabled={disabled}
                  aria-label={t(($) => $.editTag, { name: row.original.name })}
                  onClick={() => onEdit(row.original)}
                >
                  <PencilIcon aria-hidden="true" />
                  {t(($) => $.editTagAction)}
                </Button>
                <ActionsMenu size="sm" recordName={row.original.name} disabled={disabled}>
                  <DropdownMenuItem
                    variant="destructive"

                    disabled={disabled}
                    aria-label={t(($) => $.deleteTag, { name: row.original.name })}
                    onClick={() => onDelete(row.original)}
                  >
                    <Trash2Icon aria-hidden="true" />
                    {t(($) => $.deleteTagAction)}
                  </DropdownMenuItem>
                </ActionsMenu>
              </div>
            ),
          } satisfies ColumnDef<typeof collectionTableFeatures, Tag>,
        ]
      : []),
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: items,
    columns,
    getRowId: (tag) => tag.id,
    state: { sorting, pagination: { ...pagination, pageIndex } },
    onSortingChange: setSorting,
    onPaginationChange: setPagination,
  });
  return (
    <section className="space-y-4">
      <TextField
        label={t(($) => $.tagSearch)}
        value={search}
        onChange={(value) => {
          setSearch(value);
          setPagination((previous) => ({ ...previous, pageIndex: 0 }));
        }}
      />
      <div className="overflow-hidden rounded-xl border border-border bg-card">
        {items.length ? (
          <CollectionResults
            table={table}
            label={t(($) => $.tags)}
            identityColumn="name"
            recordLabel={(tag) => tag.name}
          />
        ) : (
          <p className="p-6">{t(($) => (tags.length ? $.noMatchingTags : $.noTags))}</p>
        )}
        <CollectionPagination
          total={items.length}
          pageIndex={pageIndex}
          pageSize={pagination.pageSize}
          onPageChange={(index) => setPagination((previous) => ({ ...previous, pageIndex: index }))}
          onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
        />
      </div>
    </section>
  );
}
