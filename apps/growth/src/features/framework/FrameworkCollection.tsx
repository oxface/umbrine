import { useTable, type ColumnDef } from '@tanstack/react-table';
import type { AnchorHTMLAttributes, ReactElement } from 'react';
import { useTranslation } from '@umbrine/i18n';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { useServerCollection } from '@umbrine/ui/hooks/use-server-collection';
import type { Summary } from './api';
export function FrameworkCollection({
  items,
  label,
  total,
  list,
  recordLink,
}: {
  items: Summary[];
  label: string;
  total: number;
  list: ReturnType<typeof useServerCollection>;
  recordLink: (record: Summary) => ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
}) {
  const { t } = useTranslation('growth');
  const name = (item: Summary) => item.name || t(($) => $.untitled);
  const columns: ColumnDef<typeof collectionTableFeatures, Summary>[] = [
    { id: 'name', header: t(($) => $.name), accessorFn: name, enableSorting: false },
    {
      id: 'state',
      header: t(($) => $.state),
      accessorFn: (item) => (item.hasDraft ? t(($) => $.draft) : t(($) => $.published)),
      enableSorting: false,
    },
    {
      id: 'publication',
      header: t(($) => $.publication),
      accessorFn: (item) =>
        item.publishedRevision === null
          ? t(($) => $.unpublished)
          : t(($) => $.revision, { number: item.publishedRevision }),
      enableSorting: false,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: items,
    columns,
    manualSorting: true,
    manualPagination: true,
    autoResetPageIndex: false,
    rowCount: total,
    getRowId: (item) => item.slug,
    state: { pagination: list.page },
  });
  return (
    <section className="overflow-hidden rounded-xl border border-border bg-card">
      {items.length ? (
        <CollectionResults
          table={table}
          label={label}
          identityColumn="name"
          recordLabel={name}
          recordLink={recordLink}
        />
      ) : (
        <p className="p-6">{t(($) => $.empty)}</p>
      )}
      <CollectionPagination
        total={total}
        pageIndex={list.page.pageIndex}
        pageSize={list.page.pageSize}
        onPageChange={list.setPageIndex}
        onPageSizeChange={list.setPageSize}
      />
    </section>
  );
}
