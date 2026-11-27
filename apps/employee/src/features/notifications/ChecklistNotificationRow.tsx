import { useLocale, useTranslation } from '@umbrine/i18n';
import { checklistInboxLink } from '../inbox/checklist-inbox-links';
import { NotificationCard } from './NotificationCard';
import type { ChecklistNotification } from './api';

export function ChecklistNotificationRow({
  item,
  organizationSlug,
  onRead,
  saving,
}: {
  item: ChecklistNotification;
  organizationSlug: string;
  onRead: () => void;
  saving: boolean;
}) {
  const { t } = useTranslation('employee');
  const locale = useLocale();
  const onboarding = item.key.purpose === 'Onboarding';
  const dueOn = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
    new Date(`${item.dueOn}T00:00:00Z`),
  );

  return (
    <NotificationCard
      source={t(
        ($) => $[onboarding ? 'onboardingNotificationSource' : 'offboardingNotificationSource'],
      )}
      activityAt={item.activityAt}
      label={t(($) => $[onboarding ? 'onboardingActivityAssigned' : 'offboardingActivityAssigned'])}
      title={item.title}
      action={{
        href: checklistInboxLink(organizationSlug, {
          process: onboarding ? 'onboarding' : 'offboarding',
          activityId: item.key.activityId,
        }),
        label: t(($) => $.openChecklistActivity),
      }}
      isRead={item.isRead}
      onRead={onRead}
      saving={saving}
    >
      <p className="m-0 text-sm text-muted-foreground">{item.personName}</p>
      <p className="m-0 text-sm text-muted-foreground">
        {t(($) => $.onboardingDue, { date: dueOn })}
      </p>
    </NotificationCard>
  );
}
