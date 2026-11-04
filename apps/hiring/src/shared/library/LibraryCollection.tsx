import { useState } from 'react';
import type { LibrarySummary, LibraryTable } from './useLibraryTable';
import type { ReactNode, ReactElement, AnchorHTMLAttributes } from 'react';
import { SlidersHorizontalIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { TextField } from '@umbrine/ui/components/text-field';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionSettings, CollectionColumns } from '@umbrine/ui/components/collection-settings';

export function LibraryCollection({
  collection,
  query,
  labels: { title, description, search, loading, empty },
  recordLink,
  filters,
  stateOptions,
}: {
  collection: LibraryTable;
  query: {
    isPending: boolean;
    error: Error | null;
    data?: { items: LibrarySummary[]; totalCount: number | string };
  };
  labels: { title: string; description: string; search: string; loading: string; empty: string };
  filters?: ReactNode;
  stateOptions?: { value: string; label: string }[];
  recordLink: (record: LibrarySummary) => ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
}) {
  const { t } = useTranslation('hiring');
  const [settings, setSettings] = useState(false);
  const { list, table, labels, name, preferences, setPreferences, defaultPreferences } = collection;
  return (
    <div className="space-y-6">
      <div className="grid grid-cols-[minmax(0,1fr)_auto] items-end gap-3 sm:flex sm:flex-wrap">
        <TextField
          className="col-span-2 sm:flex-1"
          label={search}
          value={list.search}
          maxLength={200}
          onChange={list.setSearch}
        />
        <FieldSelect
          label={labels.state}
          value={list.state}
          options={
            stateOptions ?? [
              { value: '', label: t(($) => $['anyState']) },
              { value: 'draft', label: t(($) => $['hasDraft']) },
              { value: 'published', label: t(($) => $['hasPublished']) },
            ]
          }
          className="min-w-44"
          onChange={list.setState}
        />
        {filters}
        <Button variant="outline" onClick={() => setSettings(true)}>
          <SlidersHorizontalIcon className="size-4" aria-hidden="true" />
          {t(($) => $['columns'])}
        </Button>
      </div>
      {query.isPending ? (
        <p role="status">{loading}</p>
      ) : (
        !query.error && (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {query.data?.items.length ? (
              <CollectionResults
                table={table}
                label={title}
                identityColumn="name"
                recordLabel={name}
                recordLink={recordLink}
              />
            ) : (
              <p className="p-5 text-sm">{empty}</p>
            )}
            <CollectionPagination
              total={Number(query.data?.totalCount ?? 0)}
              pageIndex={list.page.pageIndex}
              pageSize={list.page.pageSize}
              onPageChange={list.setPageIndex}
              onPageSizeChange={list.setPageSize}
            />
          </div>
        )
      )}
      <CollectionSettings
        open={settings}
        onOpenChange={setSettings}
        title={title}
        description={description}
      >
        <CollectionColumns
          columns={preferences.order.map((id) => ({
            id,
            label: labels[id as keyof typeof labels],
            visible: preferences.visible[id] !== false,
            required: id === 'name',
          }))}
          onVisibleChange={(id, visible) =>
            setPreferences((previous) => ({
              ...previous,
              visible: { ...previous.visible, [id]: visible },
            }))
          }
          onMove={(id, direction) =>
            setPreferences((previous) => {
              const order = [...previous.order];
              const index = order.indexOf(id);
              const target = index + direction;
              if (target >= 0 && target < order.length)
                [order[index], order[target]] = [order[target], order[index]];
              return { ...previous, order };
            })
          }
          onReset={() => setPreferences(defaultPreferences)}
        />
      </CollectionSettings>
    </div>
  );
}
