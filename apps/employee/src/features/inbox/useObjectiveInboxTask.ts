import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { reviewApi, reviewKey, useSharedReadGuard } from '@umbrine/growth-objective-work';
import type { ObjectiveInboxItem } from './inbox-item';

export function useObjectiveReviewTask(
  organizationSlug: string,
  userId: string,
  item: ObjectiveInboxItem,
  refreshInbox: () => Promise<unknown>,
) {
  const { objectiveSlug } = item;
  const { lost } = useSharedReadGuard(userId, organizationSlug, objectiveSlug, 'growth-review');
  const query = useQuery({
    queryKey: ['growth-review', userId, organizationSlug, objectiveSlug, 'workspace'],
    queryFn: () => reviewApi.assigned(organizationSlug, objectiveSlug),
    enabled: !lost,
    meta: { errorDisplay: 'inline' },
  });
  const expectedStatus = {
    ReviewAgreement: 'AgreementPending',
    ReviewClaim: 'ClaimPending',
    ReviewObjectiveCancellation: 'CancellationPending',
  } as const;
  const workspace = query.isFetchedAfterMount ? query.data : undefined;
  const unavailable =
    lost ||
    !!(
      workspace &&
      (!workspace.review.canDecide ||
        workspace.review.isRoadmapClosed ||
        item.action === 'ReviseClaim' ||
        workspace.review.status !== expectedStatus[item.action])
    );

  useEffect(() => {
    if (unavailable) void refreshInbox();
  }, [unavailable, refreshInbox]);

  const reload = async () => {
    const result = await query.refetch();
    if (!result.data || result.error) throw result.error;
    return result.data.review;
  };

  return { unavailable, workspaceQuery: { ...query, data: workspace }, reload };
}

export function useObjectiveRevisionTask(
  organizationSlug: string,
  userId: string,
  objectiveSlug: string,
  refreshInbox: () => Promise<unknown>,
) {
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

  const refetch = () => Promise.all([objective.refetch(), review.refetch()]);
  return {
    unavailable,
    workspaceQuery: {
      data:
        objective.isFetchedAfterMount && review.isFetchedAfterMount && objective.data && review.data
          ? { objective: objective.data, review: review.data }
          : undefined,
      error: objective.error ?? review.error,
      isPending: objective.isPending || review.isPending,
      refetch,
    },
    fetching: objective.isFetching || review.isFetching,
    refreshAfterRefusal: () => Promise.all([refetch(), refreshInbox()]),
  };
}
