import { cloneElement, type ReactElement, type AnchorHTMLAttributes, type MouseEvent } from 'react';
import type { ReactTable, RowData } from '@tanstack/react-table';
import type { CollectionTableFeatures } from '../lib/collection-table';
import { ArrowUpIcon, ArrowDownIcon, ArrowUpDownIcon } from 'lucide-react';
import { Button } from './button';
import { Table, TableHeader, TableBody, TableRow, TableHead, TableCell } from './table';

type RecordLinkProps = AnchorHTMLAttributes<HTMLAnchorElement> & {
  'data-collection-record-link'?: boolean;
};

export function CollectionResults<T extends RowData>({
  table,
  label,
  identityColumn,
  recordLabel,
  recordLink,
  onOpenRecord,
  selectedRecordId,
}: {
  table: ReactTable<CollectionTableFeatures, T>;
  label: string;
  identityColumn: string;
  recordLabel: (record: T) => string;
  recordLink?: (record: T) => ReactElement<RecordLinkProps>;
  onOpenRecord?: (record: T) => void;
  selectedRecordId?: string;
}) {
  const interactive = !!(recordLink || onOpenRecord);
  const identity = (record: T, selected = false) =>
    recordLink ? (
      cloneElement(recordLink(record), {
        'data-collection-record-link': true,
        'aria-current': selected ? 'true' : undefined,
        className:
          'whitespace-normal wrap-break-word font-medium text-primary underline-offset-4 hover:underline focus-visible:rounded-sm focus-visible:outline-2 focus-visible:outline-ring',
        children: recordLabel(record),
      })
    ) : (
      <Button
        variant="link"
        className="h-auto justify-start whitespace-normal p-0 text-left"
        data-collection-record-link
        aria-current={selected ? 'true' : undefined}
        onClick={() => onOpenRecord?.(record)}
      >
        {recordLabel(record)}
      </Button>
    );
  // Activate the native name link/button for plain background clicks. Links, controls, selection,
  // and modified clicks retain their browser behavior; keyboard users use the name link.
  const openRecord = (event: MouseEvent<HTMLElement>) => {
    if (
      event.defaultPrevented ||
      event.button !== 0 ||
      event.ctrlKey ||
      event.metaKey ||
      event.shiftKey ||
      event.altKey ||
      window.getSelection()?.toString() ||
      !(event.target instanceof Element) ||
      !event.currentTarget.contains(event.target) ||
      event.target.closest(
        'a, button, input, select, textarea, label, summary, [role="button"], [role="checkbox"], [role="menuitem"], [role="combobox"], [role="switch"], [role="radio"], [role="textbox"], [data-collection-no-open], [contenteditable]:not([contenteditable="false"])',
      )
    )
      return;
    event.currentTarget.querySelector<HTMLElement>('[data-collection-record-link]')?.click();
  };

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
                  </TableRow>
                ))}
              </TableHeader>
              <TableBody>
                {table.getRowModel().rows.map((row) => (
                  <TableRow
                    key={row.id}
                    data-state={row.id === selectedRecordId ? 'selected' : undefined}
                    className={interactive ? 'cursor-pointer focus-within:bg-muted/50' : undefined}
                    onClick={interactive ? openRecord : undefined}
                  >
                    {row.getVisibleCells().map((cell) => (
                      <TableCell className="px-4 py-3" key={cell.id}>
                        {interactive && cell.column.id === identityColumn ? (
                          identity(row.original, row.id === selectedRecordId)
                        ) : (
                          <table.FlexRender cell={cell} />
                        )}
                      </TableCell>
                    ))}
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
                className={`min-w-0 rounded-lg border border-border p-4 ${row.id === selectedRecordId ? 'bg-muted/50' : ''} ${interactive ? 'cursor-pointer hover:bg-muted/50 focus-within:bg-muted/50' : ''}`}
                onClick={interactive ? openRecord : undefined}
              >
                <div className="mb-3 flex min-w-0 items-center justify-between gap-3 font-medium">
                  {row
                    .getVisibleCells()
                    .filter((cell) => cell.column.id === identityColumn)
                    .map((cell) => (
                      <span key={cell.id} className="min-w-0">
                        {interactive ? (
                          identity(row.original, row.id === selectedRecordId)
                        ) : (
                          <table.FlexRender cell={cell} />
                        )}
                      </span>
                    ))}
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
