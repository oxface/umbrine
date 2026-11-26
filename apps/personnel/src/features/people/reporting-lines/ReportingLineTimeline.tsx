import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { ReportingPeriod, ReportingWorkspace } from './api';
import { includesDay } from './reporting-period';
import { ReportingPersonLink } from './ReportingPersonLink';
import type { ReportingLineAction } from './ReportingLineEditor';

const statusOrder = {
  'affiliations.current': 0,
  'affiliations.scheduled': 1,
  'affiliations.ended': 2,
  'affiliations.cancelled': 3,
};

function status(period: ReportingPeriod, today: string) {
  if (period.cancelledAt) return 'affiliations.cancelled';
  if (period.startsOn > today) return 'affiliations.scheduled';
  return includesDay(period, today) ? 'affiliations.current' : 'affiliations.ended';
}

export function ReportingLineTimeline({
  organizationSlug,
  workspace,
  formatDay,
  onAction,
}: {
  organizationSlug: string;
  workspace: ReportingWorkspace;
  formatDay: (value: string) => string;
  onAction?: (action: ReportingLineAction) => void;
}) {
  const { t } = useTranslation('personnel');
  const { today, version } = workspace;
  const data = [...workspace.periods].sort((left, right) => {
    const leftStatus = status(left, today);
    const rightStatus = status(right, today);
    if (leftStatus !== rightStatus) return statusOrder[leftStatus] - statusOrder[rightStatus];
    return leftStatus === 'affiliations.scheduled'
      ? left.startsOn.localeCompare(right.startsOn)
      : right.startsOn.localeCompare(left.startsOn);
  });
  const columns: ColumnDef<typeof collectionTableFeatures, ReportingPeriod>[] = [
    {
      id: 'manager',
      header: t(($) => $['reportingLines.manager']),
      accessorFn: (row) => row.manager.displayName,
      cell: ({ row }) => (
        <ReportingPersonLink organizationSlug={organizationSlug} person={row.original.manager} />
      ),
    },
    {
      accessorKey: 'startsOn',
      header: t(($) => $['affiliations.firstDay']),
      cell: ({ row }) => formatDay(row.original.startsOn),
    },
    {
      accessorKey: 'endsOn',
      header: t(($) => $['affiliations.lastDay']),
      cell: ({ row }) =>
        row.original.endsOn ? formatDay(row.original.endsOn) : t(($) => $['affiliations.open']),
    },
    {
      id: 'status',
      header: t(($) => $['affiliations.status']),
      cell: ({ row }) => (
        <Badge variant={includesDay(row.original, today) ? 'default' : 'secondary'}>
          {t(($) => $[status(row.original, today)])}
        </Badge>
      ),
    },
  ];
  if (onAction)
    columns.push({
      id: 'actions',
      header: t(($) => $['affiliations.actions']),
      cell: ({ row }) => {
        const period = row.original;
        if (period.cancelledAt) return null;
        return (
          <div className="flex flex-wrap gap-1">
            {includesDay(period, today) && period.endsOn !== period.startsOn && (
              <Button
                size="sm"
                className="h-auto min-h-7 max-w-full whitespace-normal text-start"
                variant="outline"
                onClick={() => onAction({ kind: 'end', period, version })}
              >
                {t(($) => $['reportingLines.end'])}
              </Button>
            )}
            {period.startsOn >= today && (
              <Button
                size="sm"
                className="h-auto min-h-7 max-w-full whitespace-normal text-start"
                variant="ghost"
                onClick={() => onAction({ kind: 'cancel', period, version })}
              >
                {t(($) => $['reportingLines.cancelPeriod'])}
              </Button>
            )}
          </div>
        );
      },
    });

  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data,
    getRowId: (row) => row.id,
    manualPagination: true,
  });
  return (
    <CollectionResults
      table={table}
      label={t(($) => $['reportingLines.title'])}
      identityColumn="manager"
      recordLabel={(row) => row.manager.displayName}
      compact
    />
  );
}
