import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { AbsenceDetail } from './api';
import { formatAbsenceDates, kindLabels, statusLabels } from './leave-presentation';

export type LeaveListRow = { absence: AbsenceDetail; personName?: string };

export function LeaveList({
  rows,
  assigned = false,
  onOpen,
}: {
  rows: LeaveListRow[];
  assigned?: boolean;
  onOpen: (row: LeaveListRow) => void;
}) {
  const { t } = useTranslation('leave');
  const locale = useLocale();
  const dateLabel = ({ period }: AbsenceDetail) =>
    formatAbsenceDates(locale, period) + (period.endOn ? '' : ` · ${t(($) => $.ongoing)}`);
  const columns: ColumnDef<typeof collectionTableFeatures, LeaveListRow>[] = [
    ...(assigned
      ? [
          {
            id: 'person',
            header: t(($) => $.person),
            accessorFn: (entry) => entry.personName,
            cell: ({ row }) => <span className="wrap-break-word">{row.original.personName}</span>,
          } satisfies ColumnDef<typeof collectionTableFeatures, LeaveListRow>,
        ]
      : [
          {
            id: 'type',
            header: t(($) => $.type),
            accessorFn: (entry) => t(($) => $[kindLabels[entry.absence.kind]]),
          } satisfies ColumnDef<typeof collectionTableFeatures, LeaveListRow>,
        ]),
    {
      id: 'dates',
      header: t(($) => $.dates),
      accessorFn: (entry) => entry.absence.period.startOn,
      sortFn: 'text',
    },
    {
      id: 'status',
      header: t(($) => $.status),
      accessorFn: (entry) => t(($) => $[statusLabels[entry.absence.status]]),
      cell: ({ row }) => <LeaveStatus status={row.original.absence.status} />,
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: rows,
    columns,
    manualPagination: true,
    getRowId: ({ absence }) => absence.id,
  });

  if (!rows.length) {
    return (
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $[assigned ? 'noAssignments' : 'noRecords'])}
      </p>
    );
  }

  return (
    <CollectionResults
      table={table}
      label={t(($) => $[assigned ? 'assignedActions' : 'myLeave'])}
      identityColumn="dates"
      recordLabel={({ absence }) => dateLabel(absence)}
      onOpenRecord={onOpen}
    />
  );
}

export function LeaveStatus({ status }: { status: AbsenceDetail['status'] }) {
  const { t } = useTranslation('leave');

  return (
    <Badge
      variant={
        status === 'Rejected' ? 'destructive' : status === 'Confirmed' ? 'default' : 'secondary'
      }
    >
      {t(($) => $[statusLabels[status]])}
    </Badge>
  );
}
