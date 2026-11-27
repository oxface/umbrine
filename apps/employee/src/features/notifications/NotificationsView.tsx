import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useAccount } from '@umbrine/auth';
import { useLocale, useTranslation } from '@umbrine/i18n';
import { Badge } from '@umbrine/ui/components/badge';
import { Button, buttonVariants } from '@umbrine/ui/components/button';
import { CollectionPagination } from '@umbrine/ui/components/collection-pagination';
import { QueryContent } from '@umbrine/ui/components/query-content';
import {
  assignedReviewRequestsLink,
  growthObjectiveLink,
  reviewAssessmentLink,
  reviewResultLink,
  reviewScheduleLink,
} from '@/app/growth-links';
import { listNotifications, markNotificationRead, type GrowthNotification } from './api';

export function NotificationsView({ organizationSlug }: { organizationSlug: string }) {
  const { t } = useTranslation('employee');
  const { user } = useAccount();
  const client = useQueryClient();
  const [pageIndex, setPageIndex] = useState(0);
  const [pageSize, setPageSize] = useState(25);
  const key = ['employee-notifications', user.id, organizationSlug] as const;
  const query = useQuery({
    queryKey: [...key, pageIndex, pageSize],
    queryFn: () => listNotifications(organizationSlug, pageIndex, pageSize),
    refetchInterval: 60000,
    meta: { errorDisplay: 'inline' },
  });
  const markRead = useMutation({
    mutationFn: (item: GrowthNotification) => markNotificationRead(organizationSlug, item),
    onSettled: () => client.invalidateQueries({ queryKey: key }),
  });

  return (
    <div className="flex flex-col gap-6">
      <header>
        <h1 className="m-0">{t(($) => $.notifications)}</h1>
      </header>
      <QueryContent state={query} loading={t(($) => $.loadingNotifications)}>
        {(data) => (
          <section aria-label={t(($) => $.notifications)} className="grid max-w-4xl gap-3">
            {data.items.length > 0 ? (
              <ul className="m-0 grid list-none gap-3 p-0">
                {data.items.map((item) => (
                  <NotificationRow
                    key={`${item.key.kind}:${item.key.subjectId}:${item.key.occurrence}`}
                    item={item}
                    organizationSlug={organizationSlug}
                    onRead={() => markRead.mutate(item)}
                    saving={markRead.isPending}
                  />
                ))}
              </ul>
            ) : (
              <p role="status" className="m-0 rounded-xl border border-border bg-card p-4">
                {t(($) => $[pageIndex === 0 ? 'emptyNotifications' : 'emptyNotificationsPage'])}
              </p>
            )}
            {data.items.length > 0 && (Number(data.totalCount) > pageSize || pageIndex > 0) && (
              <CollectionPagination
                total={Number(data.totalCount)}
                pageIndex={pageIndex}
                pageSize={pageSize}
                onPageChange={setPageIndex}
                onPageSizeChange={(size) => {
                  setPageSize(size);
                  setPageIndex(0);
                }}
              />
            )}
            {data.items.length === 0 && pageIndex > 0 && (
              <Button
                variant="outline"
                className="justify-self-start"
                onClick={() => setPageIndex(0)}
              >
                {t(($) => $.firstPage)}
              </Button>
            )}
          </section>
        )}
      </QueryContent>
    </div>
  );
}

function NotificationRow({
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
    <li className="grid gap-4 rounded-xl border border-border bg-card p-4 sm:flex sm:items-center sm:justify-between">
      <div className="min-w-0 space-y-1 wrap-break-word">
        <p className="m-0 text-sm font-medium text-primary">{copy[key.kind]}</p>
        <h2 className="m-0 text-base font-semibold">{objective?.title ?? item.personName}</h2>
        {objective && <p className="m-0 text-sm text-muted-foreground">{item.personName}</p>}
        {assessment && <p className="m-0 text-sm text-muted-foreground">{assessment.stageName}</p>}
        {date && (
          <p className="m-0 text-sm text-muted-foreground">
            {t(($) => $[preparation ? 'notificationReviewTarget' : 'assessmentDue'], { date })}
          </p>
        )}
        <div className="mt-2 flex flex-wrap gap-2" aria-live="polite">
          {preparation && (
            <Badge variant={preparation.isOverdue ? 'destructive' : 'secondary'}>
              {reviews(($) => $[preparation.isOverdue ? 'Overdue' : 'PreparationDue'])}
            </Badge>
          )}
          <Badge variant={item.isRead ? 'outline' : 'default'}>
            {t(($) => $[item.isRead ? 'notificationRead' : 'notificationUnread'])}
          </Badge>
        </div>
      </div>
      <div className="flex shrink-0 flex-wrap items-center gap-2">
        <a className={buttonVariants({ size: 'sm' })} href={action.href}>
          {action.label}
        </a>
        {!item.isRead && (
          <Button variant="outline" size="sm" onClick={onRead} disabled={saving}>
            {t(($) => $.markNotificationRead)}
          </Button>
        )}
      </div>
    </li>
  );
}
