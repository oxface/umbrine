import { useState } from 'react';
import type { LibrarySummary, LibraryTable } from './useLibraryTable';
import type { ReactElement, AnchorHTMLAttributes } from 'react';
import { SlidersHorizontalIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionSettings, CollectionColumns } from '@umbrine/ui/components/collection-settings';

export function LibraryCollection({
  collection,
  query,
  labels: { title, description, search, loading, empty },
  recordLink,
}: {
  collection: LibraryTable;
  query: {
    isPending: boolean;
    error: Error | null;
    data?: { items: LibrarySummary[]; totalCount: number | string };
  };
  labels: { title: string; description: string; search: string; loading: string; empty: string };
  recordLink: (record: LibrarySummary) => ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
}) {
  const { t } = useTranslation('hiring');
  const [settings, setSettings] = useState(false);
  const { list, table, labels, name, preferences, setPreferences, defaultPreferences } = collection;
  return (
    <div className="space-y-6">
      <div className="grid grid-cols-[minmax(0,1fr)_auto] items-end gap-3 sm:flex sm:flex-wrap">
        <label className="col-span-2 grid min-w-0 gap-2 text-xs font-medium text-muted-foreground sm:flex-1">
          {search}
          <Input
            value={list.search}
            maxLength={200}
            onChange={(event) => list.setSearch(event.target.value)}
          />
        </label>
        <FieldSelect
          label={labels.state}
          value={list.state}
          options={[
            { value: '', label: t(($) => $['anyState']) },
            { value: 'draft', label: t(($) => $['hasDraft']) },
            { value: 'published', label: t(($) => $['hasPublished']) },
          ]}
          className="min-w-44"
          onChange={list.setState}
        />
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
