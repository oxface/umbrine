import { useLocale, useTranslation } from '@umbrine/i18n';
import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import { useTable, type ColumnDef, type SortingState } from '@tanstack/react-table';
import { Badge } from '@umbrine/ui/components/badge';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useLocalPreferences } from '@umbrine/ui/hooks/use-local-preferences';
import type { components } from '@umbrine/api-client/schema';
import {
  defaultPeopleListPreferences,
  parsePeopleListPreferences,
  isPeopleColumn,
  type PeopleColumnId,
  type PeopleFilterId,
  type PeopleListPreferences,
} from './people-list-preferences';

export type PersonSummary = components['schemas']['PersonSummary'];
export function usePeopleList(
  records: PersonSummary[],
  organizationSlug: string,
  storageScope: string,
) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const peopleColumnLabels = {
    name: t(($) => $['peopleColumn.name']),
    status: t(($) => $['peopleColumn.status']),
    changes: t(($) => $['peopleColumn.changes']),
  };
  const personName = (person: PersonSummary) =>
    person.displayName || t(($) => $['peopleList.untitledPerson']);
  const profileState = (person: PersonSummary) =>
    person.status === 'Draft'
      ? t(($) => $['peopleList.draft'])
      : person.status === 'Registered'
        ? t(($) => $['peopleList.registered'])
        : t(($) => $['peopleList.unknownState']);
  const draftChanges = (person: PersonSummary) =>
    person.hasUnappliedChanges
      ? t(($) => $['peopleList.changesPending'])
      : person.status === 'Draft'
        ? t(($) => $['peopleList.notYetApplied'])
        : t(($) => $['peopleList.upToDate']);
  const [preferences, setPreferences] = useLocalPreferences(
    `umbrine:collection:people:v1:${storageScope}`,
    defaultPeopleListPreferences,
    parsePeopleListPreferences,
  );
  const [search, setSearch] = useState('');
  const [requestedPage, setRequestedPage] = useState(0);
  const searchTerm = search.trim().toLocaleLowerCase(locale);
  const matched = records.filter(
    (person) =>
      personName(person).toLocaleLowerCase(locale).includes(searchTerm) &&
      (preferences.status === 'any' || person.status === preferences.status) &&
      (preferences.changes === 'any' ||
        (preferences.changes === 'pending'
          ? person.hasUnappliedChanges
          : !person.hasUnappliedChanges)),
  );
  const pageIndex = Math.min(
    requestedPage,
    Math.max(0, Math.ceil(matched.length / preferences.pageSize) - 1),
  );

  const sortValue = (person: PersonSummary, key: string) =>
    key === 'status'
      ? profileState(person)
      : key === 'changes'
        ? draftChanges(person)
        : personName(person);
  const columns: ColumnDef<typeof collectionTableFeatures, PersonSummary>[] = [
    {
      id: 'name',
      header: peopleColumnLabels.name,
      accessorFn: personName,
      cell: ({ row }) => (
        <Link
          className="inline-flex min-w-0 min-h-11 items-center wrap-break-word font-medium text-primary underline-offset-4 hover:underline sm:min-h-8"
          to="/organizations/$organizationSlug/people/$personSlug"
          params={{ organizationSlug, personSlug: row.original.slug }}
        >
          {personName(row.original)}
        </Link>
      ),
      enableHiding: false,
    },
    {
      id: 'status',
      header: peopleColumnLabels.status,
      accessorFn: profileState,
      cell: ({ row }) => <Badge variant="secondary">{profileState(row.original)}</Badge>,
    },
    {
      id: 'changes',
      header: peopleColumnLabels.changes,
      accessorFn: draftChanges,
      cell: ({ row }) => (
        <span className="text-sm text-muted-foreground">{draftChanges(row.original)}</span>
      ),
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: matched,
    columns,
    getRowId: (person) => person.id,
    defaultColumn: {
      sortFn: (a, b, column) =>
        sortValue(a.original, column).localeCompare(sortValue(b.original, column), locale) ||
        personName(a.original).localeCompare(personName(b.original), locale) ||
        a.id.localeCompare(b.id),
      sortDescFirst: false,
    },
    enableSortingRemoval: false,
    enableMultiSort: false,
    autoResetPageIndex: false,
    state: {
      sorting: [preferences.sort],
      columnOrder: preferences.order,
      columnVisibility: preferences.visible,
      pagination: { pageIndex, pageSize: preferences.pageSize },
    },
    onSortingChange: (updater) => {
      const next: SortingState =
        typeof updater === 'function' ? updater([preferences.sort]) : updater;
      if (next[0] && isPeopleColumn(next[0].id)) {
        const sort = { id: next[0].id, desc: next[0].desc };
        setPreferences((previous) => ({ ...previous, sort }));
        setRequestedPage(0);
      }
    },
  });

  function filter<K extends 'status' | 'changes'>(key: K, value: PeopleListPreferences[K]) {
    setPreferences((previous) => ({ ...previous, [key]: value }));
    setRequestedPage(0);
  }

  function clearFilters() {
    setSearch('');
    setPreferences((previous) => ({ ...previous, status: 'any', changes: 'any' }));
    setRequestedPage(0);
  }

  function setVisible(id: string, visible: boolean) {
    if (!isPeopleColumn(id) || id === 'name') return;
    setPreferences((previous) => ({
      ...previous,
      visible: { ...previous.visible, [id]: visible },
      sort: !visible && previous.sort.id === id ? { id: 'name', desc: false } : previous.sort,
    }));
  }

  function moveColumn(id: string, direction: -1 | 1) {
    setPreferences((previous) => {
      const order = [...previous.order];
      const index = order.findIndex((item) => item === id);
      if (index < 0 || index + direction < 0 || index + direction >= order.length) return previous;
      [order[index], order[index + direction]] = [order[index + direction], order[index]];
      return { ...previous, order };
    });
  }

  function pinFilter(id: PeopleFilterId, pinned: boolean) {
    setPreferences((previous) => ({
      ...previous,
      pinned: pinned
        ? [...new Set([...previous.pinned, id])]
        : previous.pinned.filter((item) => item !== id),
    }));
  }

  function sortBy(id: PeopleColumnId, desc: boolean) {
    setPreferences((previous) => ({ ...previous, sort: { id, desc } }));
    setRequestedPage(0);
  }

  return {
    table,
    personName,
    labels: peopleColumnLabels,
    matchedCount: matched.length,
    pageIndex,
    preferences,
    search,
    filter,
    clearFilters,
    setVisible,
    moveColumn,
    pinFilter,
    sortBy,
    hasFilters: Boolean(
      searchTerm || preferences.status !== 'any' || preferences.changes !== 'any',
    ),
    setSearch: (value: string) => {
      setSearch(value);
      setRequestedPage(0);
    },
    setPage: setRequestedPage,
    setPageSize: (pageSize: number) => {
      setPreferences((previous) => ({ ...previous, pageSize }));
      setRequestedPage(0);
    },
    resetColumns: () =>
      setPreferences((previous) => ({
        ...previous,
        order: [...defaultPeopleListPreferences.order],
        visible: { ...defaultPeopleListPreferences.visible },
      })),
  };
}
