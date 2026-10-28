import { useTranslation } from '@umbrine/i18n';
import type { ReactNode } from 'react';
import type { ReactTable, RowData } from '@tanstack/react-table';
import type { CollectionTableFeatures } from '../lib/collection-table';
import { ArrowUpIcon, ArrowDownIcon, ArrowUpDownIcon } from 'lucide-react';
import { Button } from './button';
import { Table, TableHeader, TableBody, TableRow, TableHead, TableCell } from './table';

export function CollectionResults<T extends RowData>({
  table,
  label,
  identityColumn,
  recordLabel,
  renderOpen,
}: {
  table: ReactTable<CollectionTableFeatures, T>;
  label: string;
  identityColumn: string;
  recordLabel: (record: T) => string;
  renderOpen?: (record: T) => ReactNode;
}) {
  const { t } = useTranslation('common');

  // Subscribe where changing values are read, including when the compiler memoizes this child.
  return (
    <table.Subscribe selector={(state) => state}>
      {() => (
        <>
          <div className="hidden sm:block">
            <Table aria-label={label}>
              <TableHeader>
                {table.getHeaderGroups().map((group) => (
                  <TableRow key={group.id}>
                    {group.headers.map((header) => (
                      <TableHead
                        key={header.id}
                        className="px-4 py-2 text-xs text-muted-foreground"
                        aria-sort={
                          header.column.getIsSorted() === 'asc'
                            ? 'ascending'
                            : header.column.getIsSorted() === 'desc'
                              ? 'descending'
                              : undefined
                        }
                      >
                        {header.column.getCanSort() ? (
                          <Button
                            variant="ghost"
                            className="-ml-3 gap-2 text-xs"
                            onClick={header.column.getToggleSortingHandler()}
                          >
                            <table.FlexRender header={header} />
                            {header.column.getIsSorted() === 'asc' ? (
                              <ArrowUpIcon aria-hidden="true" />
                            ) : header.column.getIsSorted() === 'desc' ? (
                              <ArrowDownIcon aria-hidden="true" />
                            ) : (
                              <ArrowUpDownIcon className="opacity-40" aria-hidden="true" />
                            )}
                          </Button>
                        ) : (
                          <table.FlexRender header={header} />
                        )}
                      </TableHead>
                    ))}
                    {renderOpen && (
                      <TableHead className="w-14 px-3">
                        <span className="sr-only">{t(($) => $['collection.recordActions'])}</span>
                      </TableHead>
                    )}
                  </TableRow>
                ))}
              </TableHeader>
              <TableBody>
                {table.getRowModel().rows.map((row) => (
                  <TableRow key={row.id}>
                    {row.getVisibleCells().map((cell) => (
                      <TableCell className="px-4 py-3" key={cell.id}>
                        <table.FlexRender cell={cell} />
                      </TableCell>
                    ))}
                    {renderOpen && (
                      <TableCell className="px-3 py-2 text-right">
                        {renderOpen(row.original)}
                      </TableCell>
                    )}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
          <div className="space-y-3 p-4 sm:hidden" aria-label={label}>
            {table.getRowModel().rows.map((row) => (
              <article
                key={row.id}
                aria-label={recordLabel(row.original)}
                className="min-w-0 rounded-lg border border-border p-4"
              >
                <div className="mb-3 flex min-w-0 items-center justify-between gap-3 font-medium">
                  {row
                    .getVisibleCells()
                    .filter((cell) => cell.column.id === identityColumn)
                    .map((cell) => (
                      <table.FlexRender key={cell.id} cell={cell} />
                    ))}
                  {renderOpen && renderOpen(row.original)}
                </div>
                <dl className="m-0 space-y-3">
                  {row
                    .getVisibleCells()
                    .filter((cell) => cell.column.id !== identityColumn)
                    .map((cell) => (
                      <div
                        key={cell.id}
                        className="grid grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)] items-start gap-3 text-sm"
                      >
                        <dt className="text-xs text-muted-foreground">
                          {typeof cell.column.columnDef.header === 'string'
                            ? cell.column.columnDef.header
                            : cell.column.id}
                        </dt>
                        <dd className="m-0 min-w-0 wrap-break-word">
                          <table.FlexRender cell={cell} />
                        </dd>
                      </div>
                    ))}
                </dl>
              </article>
            ))}
          </div>
        </>
      )}
    </table.Subscribe>
  );
}
