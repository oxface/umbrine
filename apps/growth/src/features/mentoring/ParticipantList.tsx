import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useTranslation } from '@umbrine/i18n';
import { UserMinusIcon } from 'lucide-react';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { Badge } from '@umbrine/ui/components/badge';
import { Button } from '@umbrine/ui/components/button';
import type { Participant } from './api';

export function ParticipantList({
  participants,
  onRemove,
  busy = false,
}: {
  participants: Participant[];
  onRemove?: (participant: Participant) => void;
  busy?: boolean;
}) {
  const { t } = useTranslation('mentoring');
  const columns: ColumnDef<typeof collectionTableFeatures, Participant>[] = [
    { id: 'person', header: t(($) => $.person), accessorKey: 'displayName', enableSorting: false },
    {
      id: 'kind',
      header: t(($) => $.role),
      accessorFn: (row) => t(($) => $[row.kind]),
      enableSorting: false,
    },
    {
      id: 'status',
      header: t(($) => $.status),
      enableSorting: false,
      cell: ({ row }) => (
        <Badge variant={row.original.isAvailable ? 'secondary' : 'outline'}>
          {t(($) => (row.original.isAvailable ? $.active : $.unavailable))}
        </Badge>
      ),
    },
    ...(onRemove
      ? [
          {
            id: 'actions',
            header: t(($) => $.participants),
            enableSorting: false,
            cell: ({ row }) => (
              <Button
                size="sm"
                variant="outline"
                disabled={busy}
                onClick={() => onRemove(row.original)}
                aria-label={t(($) => $.removePerson, {
                  name: row.original.displayName,
                  kind: t(($) => $[row.original.kind]),
                })}
              >
                <UserMinusIcon aria-hidden="true" />
                {t(($) => $.remove)}
              </Button>
            ),
          } satisfies ColumnDef<typeof collectionTableFeatures, Participant>,
        ]
      : []),
  ];
  const table = useTable({
    features: collectionTableFeatures,
    data: participants,
    columns,
    getRowId: (row) => `${row.userId}:${row.kind}`,
    manualPagination: true,
  });
  return participants.length ? (
    <div className="overflow-hidden rounded-xl border border-border">
      <CollectionResults
        table={table}
        label={t(($) => $.participants)}
        identityColumn="person"
        recordLabel={(row) => row.displayName}
      />
    </div>
  ) : (
    <p>{t(($) => $.noParticipants)}</p>
  );
}
