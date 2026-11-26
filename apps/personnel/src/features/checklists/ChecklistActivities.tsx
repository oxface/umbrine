import { useTable, type ColumnDef } from '@tanstack/react-table';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { CollectionResults } from '@umbrine/ui/components/collection-results';
import { collectionTableFeatures } from '@umbrine/ui/lib/collection-table';
import type { ChecklistCase, ChecklistProcess, ChecklistWorkspace } from './api';

type Row = ChecklistCase['activities'][number];

export function ChecklistActivities({
  item,
  members,
  process,
}: {
  item: ChecklistCase;
  members: ChecklistWorkspace['members'];
  process: ChecklistProcess;
}) {
  const { t } = useTranslation('personnel');
  const locale = useLocale();
  const names = new Map(members.map((member) => [member.userId, member.name]));
  const dates = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' });
  const columns: ColumnDef<typeof collectionTableFeatures, Row>[] = [
    {
      accessorKey: 'title',
      header: t(($) => $['onboarding.activity']),
    },
    {
      id: 'assignee',
      header: t(($) => $['onboarding.assignee']),
      accessorFn: (activity) =>
        activity.assigneeId
          ? (names.get(activity.assigneeId) ?? t(($) => $['onboarding.inactiveAssignee']))
          : t(($) => $['onboarding.unassigned']),
    },
    {
      accessorKey: 'dueOn',
      header: t(($) => $['onboarding.dueOn']),
      cell: ({ row }) => dates.format(new Date(`${row.original.dueOn}T00:00:00Z`)),
    },
    {
      id: 'completion',
      header: t(($) => $['onboarding.completion']),
      cell: ({ row }) => t(($) => $[`onboarding.kind.${row.original.kind}`]),
    },
    {
      id: 'status',
      header: t(($) => $['onboarding.status']),
      cell: ({ row }) => {
        const status = row.original.completedAt
          ? 'onboarding.completed'
          : item.state === 'Cancelled'
            ? 'onboarding.state.Cancelled'
            : 'onboarding.pending';
        return (
          <Badge variant={row.original.completedAt ? 'default' : 'secondary'}>
            {t(($) => $[status])}
          </Badge>
        );
      },
    },
  ];
  const table = useTable({
    features: collectionTableFeatures,
    columns,
    data: item.activities,
    getRowId: (row) => row.id,
    manualPagination: true,
  });

  return (
    <CollectionResults
      table={table}
      label={t(($) => $[`${process}.activities`])}
      identityColumn="title"
      recordLabel={(row) => row.title}
      compact
    />
  );
}
