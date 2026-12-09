import { useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import type { TimeEntry } from './api';

export const entryStatuses = {
  draft: 1,
  submitted: 2,
  approved: 3,
  returned: 4,
  sourceAccepted: 5,
  leavePending: 6,
  leaveRejected: 7,
  absenceAdjustmentPending: 8,
  absenceAdjustmentApplied: 9,
} as const;

export const absenceCategoryLabels: Partial<
  Record<number, 'paidLeave' | 'unpaidLeave' | 'sickness'>
> = {
  1: 'paidLeave',
  2: 'unpaidLeave',
  3: 'sickness',
};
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
  [entryStatuses.sourceAccepted]: { label: 'sourceAccepted', variant: 'secondary' },
  [entryStatuses.leavePending]: { label: 'leavePending', variant: 'outline' },
  [entryStatuses.absenceAdjustmentPending]: {
    label: 'absenceAdjustmentPending',
    variant: 'outline',
  },
  [entryStatuses.absenceAdjustmentApplied]: {
    label: 'absenceAdjustmentApplied',
    variant: 'default',
  },
  [entryStatuses.leaveRejected]: { label: 'leaveRejected', variant: 'destructive' },
};

export function TimeEntryStatus({
  entry,
}: {
  entry: Pick<
    TimeEntry,
    'status' | 'isProvisional' | 'confirmedAt' | 'absenceSource' | 'reallocation'
  > &
    Partial<Pick<TimeEntry, 'awaitsReviewerDesignation'>>;
}) {
  const { t } = useTranslation('timeReporting');
  const status = statuses[entry.status];
  const absence = entry.absenceSource;
  const label = entry.reallocation?.projectApproved
    ? 'reallocationWaiting'
    : entry.reallocation && entry.status === entryStatuses.approved
      ? 'reallocationApplied'
      : (status?.label ?? 'unknownStatus');

  return (
    <div className="flex flex-wrap gap-1">
      <Badge variant={status?.variant ?? 'outline'}>{t(($) => $[label])}</Badge>
      {entry.status === entryStatuses.submitted && entry.awaitsReviewerDesignation && (
        <Badge variant="destructive">{t(($) => $.awaitingReviewerDesignation)}</Badge>
      )}
      {absence && (
        <Badge variant="outline">
          {t(($) => $[absenceCategoryLabels[absence.category] ?? 'absenceUnknown'])}
        </Badge>
      )}
      {entry.isProvisional && (
        <Badge variant="outline">
          {t(($) => $[entry.confirmedAt ? 'confirmed' : 'provisional'])}
        </Badge>
      )}
    </div>
  );
}
