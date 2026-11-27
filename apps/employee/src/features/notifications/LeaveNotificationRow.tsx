import { useLocale, useTranslation } from '@umbrine/i18n';
import { formatAbsenceDates } from '../leave/leave-presentation';
import { leaveLink, type LeaveFocus } from '../leave/leave-links';
import { NotificationCard } from './NotificationCard';
import type { LeaveNotification } from './api';

const copy = {
  ApprovalRequested: {
    view: 'approval',
    label: 'leaveApprovalRequested',
    action: 'openLeaveApproval',
  },
  CoverageRequested: {
    view: 'coverage',
    label: 'leaveCoverageRequested',
    action: 'openLeaveCoverage',
  },
  LeaveConfirmed: { view: 'own', label: 'plannedLeaveConfirmed', action: 'openLeaveRecord' },
  LeaveRejected: { view: 'own', label: 'plannedLeaveRejected', action: 'openLeaveRecord' },
  CoverageDeclined: { view: 'own', label: 'leaveCoverageDeclined', action: 'openLeaveRecord' },
  LeaveCancelled: { view: 'cancelled', label: 'plannedLeaveCancelled', action: 'openLeaveRecord' },
} as const satisfies Record<
  LeaveNotification['key']['kind'],
  {
    view: LeaveFocus['view'];
    label: string;
    action: string;
  }
>;

export function LeaveNotificationRow({
  item,
  organizationSlug,
  onRead,
  saving,
}: {
  item: LeaveNotification;
  organizationSlug: string;
  onRead: () => void;
  saving: boolean;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const { view, label, action } = copy[item.key.kind];

  return (
    <NotificationCard
      source={t(($) => $.leaveNotificationSource)}
      activityAt={item.activityAt}
      label={t(($) => $[label])}
      title={item.personName}
      action={{
        href: leaveLink(organizationSlug, { id: item.key.absenceId, view }),
        label: t(($) => $[action]),
      }}
      isRead={item.isRead}
      onRead={onRead}
      saving={saving}
    >
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $.notificationLeaveDates, { date: formatAbsenceDates(locale, item) })}
      </p>
    </NotificationCard>
  );
}
