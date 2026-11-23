import { PageLayout } from './page-layout';
import { useState } from 'react';
import type { LibrarySummary, LibraryTable } from '../hooks/use-library-table';
import type { ReactNode, ReactElement, AnchorHTMLAttributes } from 'react';
import { SlidersHorizontalIcon, RotateCcwIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from './button';
import { TextField } from './text-field';
import { FieldSelect } from './field-select';
import { CollectionResults } from './collection-results';
import { CollectionPagination } from './collection-pagination';
import { CollectionSettings, CollectionColumns } from './collection-settings';
import { Empty, EmptyHeader, EmptyTitle, EmptyDescription, EmptyContent } from './empty';
import { Skeleton } from './skeleton';
import { Spinner } from './spinner';

export function LibraryCollection<T extends LibrarySummary = LibrarySummary>({
  collection,
  query,
  labels: { title, description, search, loading, empty },
  recordLink,
  filters,
  stateOptions,
}: {
  collection: LibraryTable<T>;
  query: {
    isPending: boolean;
    error: Error | null;
    data?: { items: T[]; totalCount: number | string };
  };
  labels: { title: string; description: string; search: string; loading: string; empty: string };
  filters?: ReactNode;
  stateOptions?: { value: string; label: string }[];
  recordLink: (record: T) => ReactElement<AnchorHTMLAttributes<HTMLAnchorElement>>;
}) {
  const { t } = useTranslation('common');
  const [settings, setSettings] = useState(false);
  const { list, table, labels, name, preferences, setPreferences, defaultPreferences } = collection;
  return (
    <PageLayout>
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
              { value: '', label: t(($) => $['library.anyState']) },
              { value: 'draft', label: t(($) => $['library.hasDraft']) },
              { value: 'published', label: t(($) => $['library.hasPublished']) },
            ]
          }
          className="min-w-44"
          onChange={list.setState}
        />
        {filters}
        <Button variant="outline" onClick={() => setSettings(true)}>
          <SlidersHorizontalIcon className="size-4" aria-hidden="true" />
          {t(($) => $['library.columns'])}
        </Button>
      </div>
      {query.isPending ? (
        <div role="status" className="space-y-3 rounded-xl border border-border p-5">
          <span className="flex items-center gap-2 text-sm text-muted-foreground">
            <Spinner />
            {loading}
          </span>
          {[0, 1, 2].map((row) => (
            <Skeleton key={row} className="h-12 w-full" />
          ))}
        </div>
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
              <Empty>
                <EmptyHeader>
                  <EmptyTitle>
                    {list.search || list.state ? t(($) => $['library.noMatches']) : empty}
                  </EmptyTitle>
                  {(list.search || list.state) && (
                    <EmptyDescription>{t(($) => $['library.noMatchesHelp'])}</EmptyDescription>
                  )}
                </EmptyHeader>
                {(list.search || list.state) && (
                  <EmptyContent>
                    <Button
                      variant="outline"
                      onClick={() => {
                        list.setSearch('');
                        list.setState('');
                      }}
                    >
                      <RotateCcwIcon aria-hidden="true" />
                      {t(($) => $['library.clearFilters'])}
                    </Button>
                  </EmptyContent>
                )}
              </Empty>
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
    </PageLayout>
  );
}
