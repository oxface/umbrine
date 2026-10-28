import { Link } from '@tanstack/react-router';
import { useTranslation } from '@umbrine/i18n';
import { useState } from 'react';
import { Columns3Icon, SlidersHorizontalIcon, XIcon, ChevronRightIcon } from 'lucide-react';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { Input } from '@umbrine/ui/components/input';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { FieldSelect } from '@umbrine/ui/components/field-select';
import { CollectionSettings, CollectionColumns } from '@umbrine/ui/components/collection-settings';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { usePeopleList, type PersonSummary } from '../hooks/usePeopleList';
import {
  isPeopleColumn,
  peopleColumnIds,
  type PeopleFilterId,
} from '../hooks/people-list-preferences';

export function PeopleList({
  records,
  organizationSlug,
  storageScope,
}: {
  records: PersonSummary[];
  organizationSlug: string;
  storageScope: string;
}) {
  const { t } = useTranslation('personnel');
  const { t: commonT } = useTranslation('common');

  const list = usePeopleList(records, organizationSlug, storageScope);
  const [panel, setPanel] = useState<'columns' | 'filters' | null>(null);
  const { preferences, labels: peopleColumnLabels } = list;
  const filterLabels: Record<PeopleFilterId, string> = {
    status: t(($) => $['peopleList.profileState']),
    changes: t(($) => $['peopleList.draftChanges']),
  };
  const control = (id: PeopleFilterId) =>
    id === 'status' ? (
      <FieldSelect
        key={id}
        label={t(($) => $['peopleList.profileState'])}
        value={preferences.status}
        options={[
          { value: 'any', label: t(($) => $['peopleList.anyState']) },
          { value: 'Draft', label: t(($) => $['peopleList.draft']) },
          { value: 'Registered', label: t(($) => $['peopleList.registered']) },
        ]}
        onChange={(value) => {
          if (value === 'any' || value === 'Draft' || value === 'Registered')
            list.filter('status', value);
        }}
      />
    ) : (
      <FieldSelect
        key={id}
        label={t(($) => $['peopleList.draftChanges'])}
        value={preferences.changes}
        options={[
          { value: 'any', label: t(($) => $['peopleList.anyChanges']) },
          { value: 'pending', label: t(($) => $['peopleList.changesPending']) },
          { value: 'current', label: t(($) => $['peopleList.noPendingChanges']) },
        ]}
        onChange={(value) => {
          if (value === 'any' || value === 'pending' || value === 'current')
            list.filter('changes', value);
        }}
      />
    );

  return (
    <section
      aria-label={t(($) => $['peopleList.peopleCollection'])}
      className="overflow-hidden rounded-xl border border-border bg-card"
    >
      <div className="space-y-4 border-b border-border p-4">
        <div className="flex flex-wrap items-center gap-3">
          <Input
            aria-label={t(($) => $['peopleList.searchPeople'])}
            placeholder={t(($) => $['peopleList.searchPeopleByName'])}
            className="min-w-40 flex-1"
            value={list.search}
            onChange={(event) => list.setSearch(event.target.value)}
          />
          <div className="flex gap-2">
            <Button variant="outline" onClick={() => setPanel('filters')}>
              <SlidersHorizontalIcon aria-hidden="true" /> {t(($) => $['peopleList.filters'])}
            </Button>
            <Button variant="outline" onClick={() => setPanel('columns')}>
              <Columns3Icon aria-hidden="true" /> {t(($) => $['peopleList.columns'])}
            </Button>
          </div>
        </div>
        {preferences.pinned.length > 0 && (
          <div className="grid gap-3 sm:grid-cols-2">{preferences.pinned.map(control)}</div>
        )}
        {list.hasFilters && (
          <div
            className="flex flex-wrap items-center gap-2"
            aria-label={t(($) => $['peopleList.activeFilters'])}
          >
            {list.search.trim() && (
              <Button
                variant="secondary"
                size="sm"
                aria-label={t(($) => $['peopleList.clearNameSearch'])}
                onClick={() => list.setSearch('')}
              >
                {t(($) => $['peopleList.nameFilter'], { name: list.search.trim() })}
                <XIcon aria-hidden="true" />
              </Button>
            )}
            {preferences.status !== 'any' && (
              <Button
                variant="secondary"
                size="sm"
                aria-label={t(($) => $['peopleList.clearProfileStateFilter'])}
                onClick={() => list.filter('status', 'any')}
              >
                {preferences.status === 'Draft'
                  ? t(($) => $['peopleList.draft'])
                  : t(($) => $['peopleList.registered'])}
                <XIcon aria-hidden="true" />
              </Button>
            )}
            {preferences.changes !== 'any' && (
              <Button
                variant="secondary"
                size="sm"
                aria-label={t(($) => $['peopleList.clearDraftChangesFilter'])}
                onClick={() => list.filter('changes', 'any')}
              >
                {preferences.changes === 'pending'
                  ? t(($) => $['peopleList.changesPending'])
                  : t(($) => $['peopleList.noPendingChanges'])}
                <XIcon aria-hidden="true" />
              </Button>
            )}
            <Button variant="ghost" size="sm" onClick={list.clearFilters}>
              {t(($) => $['peopleList.clearFilters'])}
            </Button>
          </div>
        )}
        <div className="sm:hidden">
          <FieldSelect
            label={t(($) => $['peopleList.sortPeople'])}
            value={`${preferences.sort.id}:${preferences.sort.desc ? 'desc' : 'asc'}`}
            options={peopleColumnIds
              .filter((id) => preferences.visible[id])
              .flatMap((id) => [
                {
                  value: `${id}:asc`,
                  label: t(($) => $['peopleList.sortAscending'], {
                    column: peopleColumnLabels[id],
                  }),
                },
                {
                  value: `${id}:desc`,
                  label: t(($) => $['peopleList.sortDescending'], {
                    column: peopleColumnLabels[id],
                  }),
                },
              ])}
            onChange={(value) => {
              const [id, direction] = value.split(':');
              if (isPeopleColumn(id)) list.sortBy(id, direction === 'desc');
            }}
          />
        </div>
      </div>
      {list.matchedCount ? (
        <CollectionResults
          table={list.table}
          label={t(($) => $['peopleList.people'])}
          identityColumn="name"
          recordLabel={list.personName}
          renderOpen={(person) => (
            <Link
              to="/organizations/$organizationSlug/people/$personSlug"
              params={{ organizationSlug, personSlug: person.slug }}
              className={buttonVariants({ variant: 'ghost', size: 'icon', className: 'shrink-0' })}
              aria-label={commonT(($) => $['collection.open'], { name: list.personName(person) })}
              title={commonT(($) => $['collection.open'], { name: list.personName(person) })}
            >
              <ChevronRightIcon aria-hidden="true" />
            </Link>
          )}
        />
      ) : (
        <div className="space-y-3 p-8 text-center">
          <p className="m-0">
            {records.length
              ? t(($) => $['peopleList.noPeopleMatchTheseFilters'])
              : t(($) => $['peopleList.noPeopleRecordedYet'])}
          </p>
          {list.hasFilters && (
            <Button variant="outline" onClick={list.clearFilters}>
              {t(($) => $['peopleList.resetFilters'])}
            </Button>
          )}
        </div>
      )}
      <CollectionPagination
        total={list.matchedCount}
        pageIndex={list.pageIndex}
        pageSize={preferences.pageSize}
        onPageChange={list.setPage}
        onPageSizeChange={list.setPageSize}
      />
      <CollectionSettings
        open={panel !== null}
        onOpenChange={(open) => {
          if (!open) setPanel(null);
        }}
        title={
          panel === 'columns'
            ? t(($) => $['peopleList.columns'])
            : t(($) => $['peopleList.filters'])
        }
        description={
          panel === 'columns'
            ? t(($) => $['peopleList.chooseTheFieldsAndTheirOrder'])
            : t(($) => $['peopleList.findPeopleByProfileStateAndUnappliedChanges'])
        }
      >
        {panel === 'columns' ? (
          <CollectionColumns
            columns={preferences.order.map((id) => ({
              id,
              label: peopleColumnLabels[id],
              visible: preferences.visible[id],
              required: id === 'name',
            }))}
            onVisibleChange={list.setVisible}
            onMove={list.moveColumn}
            onReset={list.resetColumns}
          />
        ) : (
          <>
            <div className="space-y-4">
              {control('status')}
              {control('changes')}
            </div>
            <h3 className="mb-2 mt-6 border-t border-border pt-5 text-sm">
              {t(($) => $['peopleList.keepAboveTheList'])}
            </h3>
            {(['status', 'changes'] as const).map((id) => (
              <label key={id} className="flex min-h-11 items-center gap-3 text-sm">
                <Checkbox
                  aria-label={t(($) => $['peopleList.keepVisible'], { filter: filterLabels[id] })}
                  checked={preferences.pinned.includes(id)}
                  onCheckedChange={(checked) => list.pinFilter(id, checked)}
                />
                {filterLabels[id]}
              </label>
            ))}
            <Button variant="outline" className="mt-4" onClick={list.clearFilters}>
              {t(($) => $['peopleList.clearFilters'])}
            </Button>
          </>
        )}
      </CollectionSettings>
    </section>
  );
}
