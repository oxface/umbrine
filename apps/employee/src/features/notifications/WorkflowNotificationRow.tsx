import { useTranslation } from '@umbrine/i18n';
import { NotificationCard } from './NotificationCard';
import type { EmployeeWorkflowNotice } from './api';

const origins = {
  Employee: '',
  Projects: import.meta.env.VITE_PROJECTS_ORIGIN as string | undefined,
  Hiring: import.meta.env.VITE_HIRING_ORIGIN as string | undefined,
};

export function WorkflowNotificationRow({
  item,
  organizationSlug,
  onRead,
  saving,
}: {
  item: EmployeeWorkflowNotice;
  organizationSlug: string;
  onRead: () => void;
  saving: boolean;
}) {
  const { t } = useTranslation('employee');
  const { notice, isRead } = item;
  const labels: Record<string, string> = {
    'expert.invited': t(($) => $.expertInvitationNotice),
    'expert.accepted': t(($) => $.expertAcceptedNotice),
    'expert.declined': t(($) => $.expertDeclinedNotice),
    'assignment.requested': t(($) => $.assignmentRequestedNotice),
    'assignment.approved': t(($) => $.assignmentApprovedNotice),
    'assignment.declined': t(($) => $.assignmentDeclinedNotice),
  };
  const label = labels[notice.key.kind] ?? t(($) => $.workflowUpdate);
  const origin = origins[notice.portal]?.replace(/\/+$/, '') ?? '';
  return (
    <NotificationCard
      source={t(($) => $.projectsNotificationSource)}
      activityAt={notice.activityAt}
      label={label}
      title={notice.title ?? label}
      action={{
        href: `${origin}/organizations/${encodeURIComponent(organizationSlug)}${notice.path}`,
        label: t(
          ($) =>
            $[
              notice.key.kind === 'expert.invited'
                ? 'openExpertInvitation'
                : notice.key.kind.startsWith('assignment.')
                  ? 'openAssignmentRequest'
                  : 'openExpertRequest'
            ],
        ),
      }}
      isRead={isRead}
      onRead={onRead}
      saving={saving}
    />
  );
}
