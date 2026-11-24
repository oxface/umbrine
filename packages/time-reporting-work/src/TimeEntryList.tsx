import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useLocale, useTranslation, formatNumber } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Checkbox } from '@umbrine/ui/components/checkbox';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { useTimeEntryHoursFooter } from './TimeEntryHoursFooter';
import { TimeEntryStatus, entryStatuses } from './TimeEntryStatus';
import { formatWorkDate, reportingMonthFor } from './reporting-dates';
import type { TimeEntry } from './api';

type EntrySelection = {
  ids: ReadonlySet<string>;
  busy: boolean;
  isSelectable: (entry: TimeEntry) => boolean;
  toggle: (entryId: string, selected: boolean) => void;
};

export function entrySelectionAction(entry: TimeEntry, today: string, month: string) {
  if (entry.absenceSource || (entry.reallocation && entry.id !== entry.reallocation.id))
    return undefined;
  if ((entry.adjustment?.reportingMonth ?? reportingMonthFor(entry.workDate)) !== month)
    return undefined;

  if (
    !entry.isInClosedMonth &&
    (entry.status === entryStatuses.draft || entry.status === entryStatuses.returned)
  ) {
    return 'submit';
  }

  if (entry.isProvisional && !entry.confirmedAt && entry.workDate <= today) {
    return 'confirm';
  }

  return undefined;
}

export function TimeEntryList({
  entries,
  selection,
  showPerson = false,
  onOpen,
}: {
  entries: TimeEntry[];
  selection?: EntrySelection;
  showPerson?: boolean;
  onOpen: (entry: TimeEntry) => void;
}) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  const footer = useTimeEntryHoursFooter(entries);
  const columns: ColumnDef<typeof collectionTableFeatures, TimeEntry>[] = [
    ...(selection
      ? [
          {
            id: 'selection',
            header: t(($) => $.selection),
            enableSorting: false,
            cell: ({ row }: { row: { original: TimeEntry } }) => {
              const entry = row.original;
              return (
                selection.isSelectable(entry) && (
                  <Checkbox
                    aria-label={t(($) => $[showPerson ? 'selectReviewEntry' : 'selectEntry'], {
                      person: entry.personName,
                      project: entry.projectName,
                      article: entry.articleName,
                      date: formatWorkDate(locale, entry.workDate),
                      hours: formatNumber(Number(entry.hours), locale),
                    })}
                    checked={selection.ids.has(entry.id)}
                    disabled={selection.busy}
                    onCheckedChange={(checked) => selection.toggle(entry.id, checked === true)}
                  />
                )
              );
            },
          } satisfies ColumnDef<typeof collectionTableFeatures, TimeEntry>,
        ]
      : []),
    ...(showPerson
      ? [
          {
            accessorKey: 'personName',
            header: t(($) => $.person),
            cell: ({ row }: { row: { original: TimeEntry } }) => (
              <span className="whitespace-normal wrap-break-word">{row.original.personName}</span>
            ),
          } satisfies ColumnDef<typeof collectionTableFeatures, TimeEntry>,
        ]
      : []),
    {
      id: 'workDate',
      header: t(($) => $.workDate),
      accessorFn: (entry) => entry.workDate,
      sortFn: 'text',
      cell: ({ row }) => (
        <div className="grid justify-items-start gap-1">
          <time dateTime={row.original.workDate} className="tabular-nums">
            {formatWorkDate(locale, row.original.workDate)}
          </time>
          {row.original.adjustment && (
            <Badge variant="outline">
              {t(
                ($) =>
                  $[
                    row.original.reallocation
                      ? Number(row.original.hours) < 0
                        ? 'reallocationOut'
                        : 'reallocationIn'
                      : row.original.absenceSource
                        ? 'absenceAdjustment'
                        : 'hoursAdjustment'
                  ],
              )}
            </Badge>
          )}
        </div>
      ),
    },
    {
      accessorKey: 'projectName',
      header: t(($) => $.project),
      sortFn: 'text',
    },
    {
      accessorKey: 'articleName',
      header: t(($) => $.article),
      sortFn: 'text',
      cell: ({ row }) => (
        <span className="whitespace-normal wrap-break-word">{row.original.articleName}</span>
      ),
    },
    {
      accessorKey: 'hours',
      header: t(($) => $.hours),
      cell: ({ row }) => (
        <span className="tabular-nums">
          {row.original.adjustment
            ? new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' }).format(
                Number(row.original.hours),
              )
            : formatNumber(Number(row.original.hours), locale)}
        </span>
      ),
    },
    {
      accessorKey: 'status',
      header: t(($) => $.status),
      cell: ({ row }) => <TimeEntryStatus entry={row.original} />,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: entries,
    columns,
    manualPagination: true,
    getRowId: (entry) => entry.id,
  });

  return (
    <CollectionResults
      table={table}
      label={t(($) => $[showPerson ? 'reviewList' : 'entryList'])}
      identityColumn="projectName"
      recordLabel={(entry) => entry.projectName || t(($) => $.absenceAdjustmentNeedsMapping)}
      onOpenRecord={onOpen}
      compact
      footer={footer}
    />
  );
}
