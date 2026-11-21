import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import {
  ObjectiveReturnNotice,
  OwnAssessment,
  ReviewDecision,
  reviewApi,
  reviewKey,
  useSharedReadGuard,
  type Review,
} from '@umbrine/growth-objective-work';
import { useTranslation } from '@umbrine/i18n';
import { QueryContent } from '@umbrine/ui/components/query-content';
import type { ObjectiveInboxItem } from './api';

type Props = {
  organizationSlug: string;
  userId: string;
  item: ObjectiveInboxItem;
  onResolved: (review: Review) => Promise<void>;
  refreshInbox: () => Promise<unknown>;
};

export function InboxTask(props: Props) {
  return props.item.action === 'ReviseClaim' ? (
    <RevisionTask {...props} />
  ) : (
    <ReviewTask {...props} />
  );
}

function ReviewTask({ organizationSlug, userId, item, onResolved, refreshInbox }: Props) {
  const { t } = useTranslation('employee');
  const { objectiveSlug } = item;
  const { lost } = useSharedReadGuard(userId, organizationSlug, objectiveSlug, 'growth-review');
  const query = useQuery({
    queryKey: ['growth-review', userId, organizationSlug, objectiveSlug, 'workspace'],
    queryFn: () => reviewApi.assigned(organizationSlug, objectiveSlug),
    enabled: !lost,
    meta: { errorDisplay: 'inline' },
  });
  const expectedStatus = item.action === 'ReviewAgreement' ? 'AgreementPending' : 'ClaimPending';
  const workspace = query.isFetchedAfterMount ? query.data : undefined;
  const unavailable =
    lost ||
    !!(
      workspace &&
      (!workspace.review.canDecide ||
        workspace.review.isRoadmapClosed ||
        workspace.review.status !== expectedStatus)
    );

  useEffect(() => {
    if (unavailable) void refreshInbox();
  }, [unavailable, refreshInbox]);

  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent state={{ ...query, data: workspace }} loading={t(($) => $.loadingTask)}>
      {({ objective, review }) => (
        <ReviewDecision
          focused
          organizationSlug={organizationSlug}
          userId={userId}
          objectiveSlug={objectiveSlug}
          objective={objective}
          review={review}
          onDecided={onResolved}
          reload={async () => {
            const result = await query.refetch();
            if (!result.data || result.error) throw result.error;
            return result.data.review;
          }}
        />
      )}
    </QueryContent>
  );
}

function RevisionTask({ organizationSlug, userId, item, onResolved, refreshInbox }: Props) {
  const { t } = useTranslation('employee');
  const { t: growthText } = useTranslation('objectiveReviews');
  const { objectiveSlug } = item;
  const objective = useQuery({
    queryKey: ['growth-objective', userId, organizationSlug, objectiveSlug],
    queryFn: () => reviewApi.ownObjective(organizationSlug, objectiveSlug),
    meta: { errorDisplay: 'inline' },
  });
  const review = useQuery({
    queryKey: reviewKey(userId, organizationSlug, objectiveSlug, { kind: 'own' }),
    queryFn: () => reviewApi.mine(organizationSlug, objectiveSlug),
    meta: { errorDisplay: 'inline' },
  });
  const unavailable =
    (review.isFetchedAfterMount &&
      !!review.data &&
      (review.data.status !== 'ClaimReturned' || review.data.isRoadmapClosed)) ||
    (objective.isFetchedAfterMount && objective.data?.state === 'cancelled');

  useEffect(() => {
    if (unavailable) void refreshInbox();
  }, [unavailable, refreshInbox]);

  if (unavailable) return <UnavailableTask />;

  return (
    <QueryContent
      state={{
        data:
          objective.isFetchedAfterMount &&
          review.isFetchedAfterMount &&
          objective.data &&
          review.data
            ? { objective: objective.data, review: review.data }
            : undefined,
        error: objective.error ?? review.error,
        isPending: objective.isPending || review.isPending,
        refetch: () => Promise.all([objective.refetch(), review.refetch()]),
      }}
      loading={t(($) => $.loadingTask)}
    >
      {(workspace) => (
        <>
          <ObjectiveReturnNotice review={workspace.review} />
          {!workspace.review.assessors.some((assessor) => assessor.isReady) && (
            <p className="text-sm text-destructive">{growthText(($) => $.notReady)}</p>
          )}
          <OwnAssessment
            organizationSlug={organizationSlug}
            userId={userId}
            objective={workspace.objective}
            review={workspace.review}
            fetching={objective.isFetching || review.isFetching}
            disabled={false}
            onSaved={onResolved}
            onRefused={() => {
              void Promise.all([objective.refetch(), review.refetch(), refreshInbox()]);
            }}
          />
        </>
      )}
    </QueryContent>
  );
}

export function UnavailableTask() {
  const { t } = useTranslation('employee');
  return <p role="status">{t(($) => $.unavailableTask)}</p>;
}
