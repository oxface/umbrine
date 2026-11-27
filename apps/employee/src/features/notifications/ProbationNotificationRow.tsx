import { useLocale, useTranslation } from '@umbrine/i18n';
import { NotificationCard } from './NotificationCard';
import type { ProbationNotification } from './api';

const personnelOrigin = (import.meta.env.VITE_PERSONNEL_ORIGIN as string | undefined)?.replace(
  /\/+$/,
  '',
);
const labels = {
  EndApproaching: 'probationEndReminder',
  DecisionReady: 'probationDecisionReady',
  Extended: 'probationExtended',
  Cancelled: 'probationCancelled',
  DecisionRecorded: 'probationDecisionRecorded',
} as const satisfies Record<ProbationNotification['key']['kind'], string>;

export function ProbationNotificationRow({
  item,
  organizationSlug,
  onRead,
  saving,
}: {
  item: ProbationNotification;
  organizationSlug: string;
  onRead: () => void;
  saving: boolean;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const href = personnelOrigin
    ? `${personnelOrigin}/organizations/${encodeURIComponent(organizationSlug)}/probation/${item.key.caseId}`
    : null;
  const date = item.endOn
    ? new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
        new Date(item.endOn),
      )
    : null;

  return (
    <NotificationCard
      source={t(($) => $.probationNotificationSource)}
      activityAt={item.key.kind === 'EndApproaching' ? null : item.activityAt}
      label={t(($) => $[labels[item.key.kind]])}
      title={item.personName}
      action={href ? { href, label: t(($) => $.openProbationCase) } : undefined}
      isRead={item.isRead}
      onRead={onRead}
      saving={saving}
    >
      {date && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.probationTargetEnd, { date })}
        </p>
      )}
    </NotificationCard>
  );
}
