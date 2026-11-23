import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { TimeEntry } from './api';

export const entryStatuses = { draft: 1, submitted: 2, approved: 3, returned: 4 } as const;
type StatusLabel = keyof typeof entryStatuses;

const statuses: Partial<
  Record<
    number,
    { label: StatusLabel; variant: 'outline' | 'secondary' | 'default' | 'destructive' }
  >
> = {
  [entryStatuses.draft]: { label: 'draft', variant: 'outline' },
  [entryStatuses.submitted]: { label: 'submitted', variant: 'secondary' },
  [entryStatuses.approved]: { label: 'approved', variant: 'default' },
  [entryStatuses.returned]: { label: 'returned', variant: 'destructive' },
};

export function TimeEntryStatus({
  entry,
}: {
  entry: Pick<TimeEntry, 'status' | 'isProvisional' | 'confirmedAt'>;
}) {
  const { t } = useTranslation('timeReporting');
  const status = statuses[entry.status];

  return (
    <div className="flex flex-wrap gap-1">
      <Badge variant={status?.variant ?? 'outline'}>
        {t(($) => $[status?.label ?? 'unknownStatus'])}
      </Badge>
      {entry.isProvisional && (
        <Badge variant="outline">
          {t(($) => $[entry.confirmedAt ? 'confirmed' : 'provisional'])}
        </Badge>
      )}
    </div>
  );
}
