import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { AffiliationDefinition, AffiliationPeriod, AffiliationWorkspace } from './api';
import { definitionLabel, definitionType, includesDay } from './presentation';
import type { AffiliationAction } from './AffiliationEditor';

type Row = AffiliationPeriod & { definition: AffiliationDefinition };

const statusOrder = {
  'affiliations.current': 0,
  'affiliations.scheduled': 1,
  'affiliations.ended': 2,
  'affiliations.cancelled': 3,
};

function periodStatus(period: AffiliationPeriod, today: string) {
  if (period.cancelledAt) return 'affiliations.cancelled';
  if (period.startsOn > today) return 'affiliations.scheduled';
  return includesDay(period, today) ? 'affiliations.current' : 'affiliations.ended';
}

export function AffiliationTimeline({
  workspace,
  formatDay,
  onAction,
}: {
  workspace: AffiliationWorkspace;
  formatDay: (value: string) => string;
  onAction?: (action: AffiliationAction) => void;
}) {
  const { t } = useTranslation('personnel');
  const { periods, today, version } = workspace;
  const definitions = new Map(workspace.definitions.map((item) => [item.id, item]));
  const data: Row[] = periods.flatMap((period) => {
    const definition = definitions.get(period.definitionId);
    return definition ? [{ ...period, definition }] : [];
  });
  data.sort((left, right) => {
    const leftStatus = periodStatus(left, today);
    const rightStatus = periodStatus(right, today);
    if (leftStatus !== rightStatus) return statusOrder[leftStatus] - statusOrder[rightStatus];
    return leftStatus === 'affiliations.scheduled'
      ? left.startsOn.localeCompare(right.startsOn)
      : right.startsOn.localeCompare(left.startsOn);
  });
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      id: 'definition',
      header: t(($) => $['affiliations.definition']),
      accessorFn: (row) => definitionLabel(row.definition, t),
    },
    {
      id: 'kind',
      header: t(($) => $['affiliations.kind']),
      accessorFn: (row) => definitionType(row.definition, t),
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
        <div className="flex flex-wrap items-center gap-1">
          <Badge variant={includesDay(row.original, today) ? 'default' : 'secondary'}>
            {t(($) => $[periodStatus(row.original, today)])}
          </Badge>
          {row.original.definition.isArchived && (
            <Badge variant="outline">{t(($) => $['affiliations.archived'])}</Badge>
          )}
        </div>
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
                variant="outline"
                onClick={() => onAction({ kind: 'end', period, version })}
              >
                {t(($) => $['affiliations.end'])}
              </Button>
            )}
            {period.startsOn >= today && (
              <Button
                size="sm"
                variant="ghost"
                onClick={() => onAction({ kind: 'cancel', period, version })}
              >
                {t(($) => $['affiliations.cancelPeriod'])}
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
      label={t(($) => $['affiliations.title'])}
      identityColumn="definition"
      recordLabel={(row) => definitionLabel(row.definition, t)}
      compact
    />
  );
}
