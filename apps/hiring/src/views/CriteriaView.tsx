import { useState } from 'react';
import { useCriteriaList } from '../hooks/useCriteriaList';
import { Link, useParams } from '@tanstack/react-router';
import { ArrowUpRightIcon, SlidersHorizontalIcon, PlusIcon } from 'lucide-react';
import { useTranslation } from '@umbrine/i18n';
import { Button } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { CollectionSettings, CollectionColumns } from '@umbrine/ui/components/collection-settings';
import { ErrorMessage } from '@umbrine/ui/components/error-message';

export function CriteriaView() {
  const { organizationSlug } = useParams({ from: '/organizations/$organizationSlug/criteria' });
  return <CriteriaCollection key={organizationSlug} organizationSlug={organizationSlug} />;
}

function CriteriaCollection({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('hiring');
  const [settings, setSettings] = useState(false);
  const {
    list,
    permissions,
    query,
    create,
    table,
    labels,
    name,
    preferences,
    setPreferences,
    defaultPreferences,
  } = useCriteriaList(organizationSlug);
  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="mb-2">{t(($) => $['criteria'])}</h1>
          <p className="m-0 text-sm">{t(($) => $['criteriaDescription'])}</p>
        </div>
        {permissions.canMaintain && (
          <Button disabled={create.isPending} onClick={() => create.mutate()}>
            <PlusIcon aria-hidden="true" />
            {t(($) => $['newCriterion'])}
          </Button>
        )}
      </div>
      <ErrorMessage error={permissions.error ?? create.error ?? query.error} />
      <div className="grid grid-cols-[minmax(0,1fr)_auto] items-end gap-3 sm:flex sm:flex-wrap">
        <label className="col-span-2 grid min-w-0 gap-2 text-xs font-medium text-muted-foreground sm:flex-1">
          {t(($) => $['search'])}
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
        <p role="status">{t(($) => $['openingCriteria'])}</p>
      ) : (
        !query.error && (
          <div className="overflow-hidden rounded-xl border border-border bg-card">
            {query.data?.items.length ? (
              <CollectionResults
                table={table}
                label={t(($) => $['criteria'])}
                identityColumn="name"
                recordLabel={name}
                renderOpen={(record) => (
                  <Button
                    nativeButton={false}
                    variant="ghost"
                    size="icon"
                    aria-label={t(($) => $['open'], { name: name(record) })}
                    render={
                      <Link
                        to="/organizations/$organizationSlug/criteria/$criterionSlug"
                        params={{ organizationSlug, criterionSlug: record.slug }}
                      />
                    }
                  >
                    <ArrowUpRightIcon aria-hidden="true" />
                  </Button>
                )}
              />
            ) : (
              <p className="p-5 text-sm">{t(($) => $['noCriteria'])}</p>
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
        title={t(($) => $['criteria'])}
        description={t(($) => $['criteriaDescription'])}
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
