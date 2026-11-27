import { useState, type AnchorHTMLAttributes, type ReactElement, type ReactNode } from 'react';
import { useTable, type ColumnDef, type SortingState } from '@tanstack/react-table';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionToolbar } from '@umbrine/ui/components/collection-toolbar';
import { Empty, EmptyContent, EmptyTitle } from '@umbrine/ui/components/empty';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { Input } from '@umbrine/ui/components/input';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';

export type ProjectColumn<T extends { id: string }> = ColumnDef<
  typeof collectionTableFeatures,
  T
> & {
  id: string;
  header: string;
};

// Projects summaries arrive as complete authorized arrays.
export function ProjectCollection<T extends { id: string }>({
  columns,
  rows,
  label,
  searchLabel,
  empty,
  command,
  recordLabel,
  recordLink,
  initialSorting,
  compact = false,
}: {
  columns: ProjectColumn<T>[];
  rows: T[];
  label: string;
  searchLabel: string;
  empty: string;
  command?: ReactNode;
  recordLabel: (record: T) => string;
  initialSorting?: SortingState;
  compact?: boolean;
  recordLink?: (record: T) => ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
}) {
  const { t } = useTranslation('projects');
  const { t: common } = useTranslation('common');
  const locale = useLocale();
  const [search, setSearch] = useState('');
  const [sorting, setSorting] = useState<SortingState>(
    initialSorting ?? [{ id: 'name', desc: false }],
  );
  const [pagination, setPagination] = useState({ pageIndex: 0, pageSize: 10 });

  const term = search.trim().toLocaleLowerCase(locale);
  const matching = rows.filter((row) => recordLabel(row).toLocaleLowerCase(locale).includes(term));
  const pageIndex = Math.min(
    pagination.pageIndex,
    Math.max(0, Math.ceil(matching.length / pagination.pageSize) - 1),
  );
  const sortOptions = columns
    .filter(({ enableSorting }) => enableSorting !== false)
    .flatMap(({ id, header }) => [
      { value: `${id}:asc`, label: t(($) => $.sortAscending, { column: header }) },
      { value: `${id}:desc`, label: t(($) => $.sortDescending, { column: header }) },
    ]);
  const currentSort = sorting[0];

  function changeSearch(value: string) {
    setSearch(value);
    setPagination((previous) => ({ ...previous, pageIndex: 0 }));
  }

  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: matching,
    getRowId: (row) => row.id,
    state: { sorting, pagination: { ...pagination, pageIndex } },
    enableMultiSort: false,
    enableSortingRemoval: false,
    autoResetPageIndex: false,
    onSortingChange: setSorting,
  });

  return (
    <section
      aria-label={label}
      className="min-w-0 overflow-hidden rounded-xl border border-border bg-card"
    >
      <div className="space-y-3 border-b border-border p-4">
        <CollectionToolbar>
          <Input
            type="search"
            aria-label={searchLabel}
            placeholder={searchLabel}
            className="min-w-40 flex-1"
            maxLength={200}
            value={search}
            onChange={(event) => changeSearch(event.currentTarget.value)}
          />
          {command}
        </CollectionToolbar>
        {matching.length > 1 && sortOptions.length > 0 && (
          <FieldSelect
            className="sm:hidden"
            label={t(($) => $.sort)}
            value={currentSort ? `${currentSort.id}:${currentSort.desc ? 'desc' : 'asc'}` : ''}
            options={sortOptions}
            onChange={(value) => {
              const [id, direction] = value.split(':');
              setSorting([{ id, desc: direction === 'desc' }]);
            }}
          />
        )}
      </div>
      {matching.length ? (
        <CollectionResults
          table={table}
          label={label}
          identityColumn="name"
          recordLabel={recordLabel}
          recordLink={recordLink}
          compact={compact}
        />
      ) : (
        <Empty>
          <EmptyTitle>{term ? common(($) => $['library.noMatches']) : empty}</EmptyTitle>
          {term && (
            <EmptyContent>
              <Button variant="outline" size="sm" onClick={() => changeSearch('')}>
                {common(($) => $['library.clearFilters'])}
              </Button>
            </EmptyContent>
          )}
        </Empty>
      )}
      <CollectionPagination
        total={matching.length}
        pageIndex={pageIndex}
        pageSize={pagination.pageSize}
        onPageChange={(index) => setPagination((previous) => ({ ...previous, pageIndex: index }))}
        onPageSizeChange={(pageSize) => setPagination({ pageIndex: 0, pageSize })}
      />
    </section>
  );
}
