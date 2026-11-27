import { useTranslation } from '@umbrine/i18n';
import { NotificationList } from './NotificationList';
import { WorkflowEmailPreference } from './WorkflowEmailPreference';

export function NotificationsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');

  return (
    <div className="flex flex-col gap-6">
      <h1 className="m-0">{t(($) => $.notifications)}</h1>
      <WorkflowEmailPreference organizationSlug={organizationSlug} />
      <NotificationList organizationSlug={organizationSlug} />
    </div>
  );
}
