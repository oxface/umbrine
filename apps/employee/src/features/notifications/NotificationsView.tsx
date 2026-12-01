import { ContextHelp } from '@umbrine/app-shell/help';
import { useTranslation } from '@umbrine/i18n';
import { NotificationList } from './NotificationList';
import { WorkflowEmailPreference } from './WorkflowEmailPreference';

export function NotificationsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="m-0">{t(($) => $.notifications)}</h1>
        <ContextHelp
          article="employee/personal-work"
          section="notifications"
          label={t(($) => $.notifications)}
        />
      </div>
      <WorkflowEmailPreference organizationSlug={organizationSlug} />
      <NotificationList organizationSlug={organizationSlug} />
    </div>
  );
}
