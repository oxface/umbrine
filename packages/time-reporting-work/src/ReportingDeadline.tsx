import type { components } from '@umbrine/api-client/schema';
import { formatDateTime, useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';

type Deadline = components['schemas']['ReportingDeadline'];
type Status = NonNullable<components['schemas']['ReportingDeadlineStatus']>;

const statuses = {
  Due: { label: 'deadlineDue', variant: 'outline' },
  Overdue: { label: 'deadlineOverdue', variant: 'destructive' },
  Complete: { label: 'deadlineComplete', variant: 'outline' },
  CompletedLate: { label: 'deadlineCompletedLate', variant: 'secondary' },
} as const;

export function ReportingDeadlineBadge({ status }: { status: Status }) {
  const { t } = useTranslation('timeReporting');
  const { label, variant } = statuses[status];
  return <Badge variant={variant}>{t(($) => $[label])}</Badge>;
}

export function ReportingDeadlineTime({ deadline }: { deadline: Deadline }) {
  const { t } = useTranslation('timeReporting');
  const locale = useLocale();
  return (
    <time dateTime={deadline.dueAt}>
      {t(($) => $.deadlineAt, {
        time: formatDateTime(deadline.dueAt, { timeZone: deadline.timeZoneId }, locale),
        zone: deadline.timeZoneId,
      })}
    </time>
  );
}
