import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import {
  assignedReviewRequestsLink,
  growthObjectiveLink,
  reviewAssessmentLink,
  reviewResultLink,
  reviewScheduleLink,
} from '@/app/growth-links';
import { NotificationCard } from './NotificationCard';
import type { GrowthNotification } from './api';

export function GrowthNotificationRow({
  item,
  organizationSlug,
  onRead,
  saving,
}: {
  item: GrowthNotification;
  organizationSlug: string;
  onRead: () => void;
  saving: boolean;
}) {
  const { t } = useTranslation('employee');
  const { t: reviews } = useTranslation('performanceReviews');
  const locale = useLocale();
  const { preparation, assessment, objective, dueOn, key } = item;
  const date = dueOn
    ? new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(
        new Date(dueOn),
      )
    : null;
  const copy = {
    PreparationDue: t(($) => $.PreparePerformanceReview),
    AssessmentAssigned: t(($) => $.assessmentAssigned),
    AssessmentReturned: t(($) => $.assessmentReturned),
    ConsolidationAssigned: t(($) => $.consolidationAssigned),
    ApprovalRequested: t(($) => $.reviewApprovalRequested),
    ReviewRequestReceived: t(($) => $.reviewRequestReceived),
    ReviewRequestInPreparation: t(($) => $.reviewRequestInPreparation),
    ReviewRequestDeclined: t(($) => $.reviewRequestDeclined),
    ReviewRequestCancelled: t(($) => $.reviewRequestCancelled),
    ResultReleased: t(($) => $.reviewResultReleased),
    ObjectiveAgreementRequested: t(($) => $.ReviewAgreement),
    ObjectiveClaimSubmitted: t(($) => $.ReviewClaim),
    ObjectiveAgreementReturned: t(($) => $.objectiveAgreementReturned),
    ObjectiveClaimReturned: t(($) => $.ReviseClaim),
  };
  const ownObjective =
    key.kind === 'ObjectiveAgreementReturned' || key.kind === 'ObjectiveClaimReturned';
  const action = objective
    ? {
        href: growthObjectiveLink(organizationSlug, objective.slug, ownObjective),
        label: t(($) => $[ownObjective ? 'openReturnedObjective' : 'openObjectiveReview']),
      }
    : preparation
      ? {
          href: reviewScheduleLink(organizationSlug, preparation.personSlug),
          label: reviews(($) => $.openReviewSchedule),
        }
      : assessment
        ? {
            href: reviewAssessmentLink(organizationSlug, assessment.reviewId, key.subjectId),
            label: t(($) => $.resumeAssessment),
          }
        : item.reviewId
          ? {
              href: reviewResultLink(organizationSlug, item.reviewId),
              label: t(($) => $.openReviewResult),
            }
          : key.kind === 'ReviewRequestReceived'
            ? {
                href: assignedReviewRequestsLink(organizationSlug),
                label: t(($) => $.openAssignedReviewRequests),
              }
            : {
                href: `/organizations/${encodeURIComponent(organizationSlug)}/performance-reviews`,
                label: t(($) => $.openYourReviewRequests),
              };

  return (
    <NotificationCard
      source={t(($) => $.growthNotificationSource)}
      activityAt={preparation ? null : item.activityAt}
      label={copy[key.kind]}
      title={objective?.title ?? item.personName}
      action={action}
      isRead={item.isRead}
      onRead={onRead}
      saving={saving}
    >
      {objective && <p className="m-0 text-sm text-muted-foreground">{item.personName}</p>}
      {assessment && <p className="m-0 text-sm text-muted-foreground">{assessment.stageName}</p>}
      {date && (
        <p className="m-0 text-sm text-muted-foreground">
          {t(($) => $[preparation ? 'notificationReviewTarget' : 'assessmentDue'], { date })}
        </p>
      )}
      {preparation && (
        <Badge variant={preparation.isOverdue ? 'destructive' : 'secondary'}>
          {reviews(($) => $[preparation.isOverdue ? 'Overdue' : 'PreparationDue'])}
        </Badge>
      )}
    </NotificationCard>
  );
}
