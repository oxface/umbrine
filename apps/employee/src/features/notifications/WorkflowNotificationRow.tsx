import { useLocale, useTranslation } from '@umbrine/i18n';
import { NotificationCard } from './NotificationCard';
import type { EmployeeWorkflowNotice } from './api';

const origins = {
  Employee: '',
  Organization: import.meta.env.VITE_ORGANIZATION_ORIGIN as string | undefined,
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
  const locale = useLocale();
  const { notice, isRead } = item;
  const labels: Record<string, string> = {
    'handbook.published': t(($) => $.handbookPublicationNotice),
    'expert.invited': t(($) => $.expertInvitationNotice),
    'expert.accepted': t(($) => $.expertAcceptedNotice),
    'expert.declined': t(($) => $.expertDeclinedNotice),
    'assignment.requested': t(($) => $.assignmentRequestedNotice),
    'assignment.approved': t(($) => $.assignmentApprovedNotice),
    'assignment.declined': t(($) => $.assignmentDeclinedNotice),
    'time.review': t(($) => $.timeReviewNotice),
    'time.approved': t(($) => $.timeApprovedNotice),
    'time.returned': t(($) => $.timeReturnedNotice),
    'time.correction-review': t(($) => $.timeCorrectionReviewNotice),
    'time.correction-approved': t(($) => $.timeCorrectionApprovedNotice),
    'time.correction-returned': t(($) => $.timeCorrectionReturnedNotice),
    'time.advance-overtime-review': t(($) => $.advanceOvertimeReviewNotice),
    'time.overtime-review': t(($) => $.overtimeReviewNotice),
    'time.overtime-approved': t(($) => $.overtimeApprovedNotice),
    'time.overtime-refused': t(($) => $.overtimeRefusedNotice),
    'time.absence-adjustment-review': t(($) => $.absenceAdjustmentReviewNotice),
    'time.absence-adjustment-applied': t(($) => $.absenceAdjustmentAppliedNotice),
    'time.weekly-deadline': t(($) => $.weeklyReportingNotice),
    'time.monthly-deadline': t(($) => $.monthlyReportingNotice),
    'time.month-closed': t(($) => $.reportingMonthClosedNotice),
  };
  const handbook = notice.key.kind === 'handbook.published';
  const timeReporting = notice.key.kind.startsWith('time.');
  const label = labels[notice.key.kind] ?? t(($) => $.workflowUpdate);
  const origin = origins[notice.portal]?.replace(/\/+$/, '') ?? '';
  return (
    <NotificationCard
      source={t(
        ($) =>
          $[
            handbook
              ? 'handbook.title'
              : timeReporting
                ? 'timeNotificationSource'
                : 'projectsNotificationSource'
          ],
      )}
      activityAt={notice.activityAt}
      label={label}
      title={notice.title}
      action={{
        href: `${origin}/organizations/${encodeURIComponent(organizationSlug)}${notice.path}`,
        label: t(
          ($) =>
            $[
              handbook
                ? 'openPublishedHandbookPage'
                : notice.key.kind === 'expert.invited'
                  ? 'openExpertInvitation'
                  : notice.key.kind.startsWith('assignment.')
                    ? 'openAssignmentRequest'
                    : timeReporting
                      ? 'openTimeReportingNotice'
                      : 'openExpertRequest'
            ],
        ),
      }}
      isRead={isRead}
      onRead={onRead}
      saving={saving}
    >
      {notice.dueAt && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $.reportingDeadlineAt, {
            time: new Intl.DateTimeFormat(locale, {
              dateStyle: 'medium',
              timeStyle: 'short',
            }).format(new Date(notice.dueAt)),
          })}
        </p>
      )}
    </NotificationCard>
  );
}
