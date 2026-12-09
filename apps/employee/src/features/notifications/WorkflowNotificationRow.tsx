import { useLocale, useTranslation } from '@umbrine/i18n';
import { NotificationCard } from './NotificationCard';
import type { EmployeeWorkflowNotice } from './api';

const origins = {
  Employee: '',
  Organization: import.meta.env.VITE_ORGANIZATION_ORIGIN as string | undefined,
  Projects: import.meta.env.VITE_PROJECTS_ORIGIN as string | undefined,
  Hiring: import.meta.env.VITE_HIRING_ORIGIN as string | undefined,
};

const labelKeys = {
  'hiring.opening-review': 'hiringOpeningReviewNotice',
  'hiring.opening-prepare': 'hiringOpeningPrepareNotice',
  'hiring.opening-reviewed': 'hiringOpeningReviewedNotice',
  'hiring.interview-assigned': 'hiringInterviewAssignedNotice',
  'hiring.feedback-requested': 'hiringFeedbackRequestedNotice',
  'hiring.decision-requested': 'hiringDecisionRequestedNotice',
  'hiring.decision-ready': 'hiringDecisionReadyNotice',
  'hiring.correction-review': 'hiringCorrectionReviewNotice',
  'handbook.published': 'handbookPublicationNotice',
  'expert.invited': 'expertInvitationNotice',
  'expert.accepted': 'expertAcceptedNotice',
  'expert.declined': 'expertDeclinedNotice',
  'assignment.requested': 'assignmentRequestedNotice',
  'assignment.approved': 'assignmentApprovedNotice',
  'assignment.declined': 'assignmentDeclinedNotice',
  'time.review': 'timeReviewNotice',
  'time.review-designation': 'timeReviewDesignationNotice',
  'time.approved': 'timeApprovedNotice',
  'time.returned': 'timeReturnedNotice',
  'time.correction-review': 'timeCorrectionReviewNotice',
  'time.correction-approved': 'timeCorrectionApprovedNotice',
  'time.correction-returned': 'timeCorrectionReturnedNotice',
  'time.advance-overtime-review': 'advanceOvertimeReviewNotice',
  'time.overtime-review': 'overtimeReviewNotice',
  'time.overtime-approved': 'overtimeApprovedNotice',
  'time.overtime-refused': 'overtimeRefusedNotice',
  'time.overtime-approver-reassignment': 'overtimeApproverReassignmentNotice',
  'time.absence-adjustment-review': 'absenceAdjustmentReviewNotice',
  'time.absence-adjustment-applied': 'absenceAdjustmentAppliedNotice',
  'time.weekly-deadline': 'weeklyReportingNotice',
  'time.monthly-deadline': 'monthlyReportingNotice',
  'time.month-closed': 'reportingMonthClosedNotice',
} as const;

type NoticeLabel = (typeof labelKeys)[keyof typeof labelKeys];
const labels: Partial<Record<string, NoticeLabel>> = labelKeys;

const groups = {
  expert: { source: 'projectsNotificationSource', action: 'openExpertRequest' },
  assignment: { source: 'projectsNotificationSource', action: 'openAssignmentRequest' },
  time: { source: 'timeNotificationSource', action: 'openTimeReportingNotice' },
  hiring: { source: 'hiringNotificationSource', action: 'openHiringDetails' },
  handbook: { source: 'handbook.title', action: 'openPublishedHandbookPage' },
} as const;

type NoticeGroup = (typeof groups)[keyof typeof groups];
const noticeGroups: Partial<Record<string, NoticeGroup>> = groups;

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
  const kind = notice.key.kind;
  const group = noticeGroups[kind.split('.')[0] ?? ''] ?? groups.expert;
  const label = t(($) => $[labels[kind] ?? 'workflowUpdate']);
  const action = kind === 'expert.invited' ? 'openExpertInvitation' : group.action;
  const origin = origins[notice.portal]?.replace(/\/+$/, '') ?? '';
  return (
    <NotificationCard
      source={t(($) => $[group.source])}
      activityAt={notice.activityAt}
      label={label}
      title={notice.title}
      action={{
        href: `${origin}/organizations/${encodeURIComponent(organizationSlug)}${notice.path}`,
        label: t(($) => $[action]),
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
