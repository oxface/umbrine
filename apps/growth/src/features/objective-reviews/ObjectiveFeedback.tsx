import { useQuery } from '@tanstack/react-query';
import { ObjectiveReturnNotice } from '@umbrine/growth-objective-work';
import { reviewApi, reviewKey, type ReviewScope } from './api';

export function ObjectiveFeedback({
  organizationSlug,
  userId,
  objectiveSlug,
  scope,
}: {
  organizationSlug: string;
  userId: string;
  objectiveSlug: string;
  scope: ReviewScope;
}) {
  const query = useQuery({
    queryKey: reviewKey(userId, organizationSlug, objectiveSlug, scope),
    queryFn: () =>
      scope.kind === 'own'
        ? reviewApi.mine(organizationSlug, objectiveSlug)
        : scope.kind === 'shared'
          ? reviewApi.shared(organizationSlug, scope.personSlug, objectiveSlug)
          : reviewApi.assigned(organizationSlug, objectiveSlug).then((value) => value.review),
    meta: { errorDisplay: 'inline' },
  });
  return !query.error && query.data ? <ObjectiveReturnNotice review={query.data} /> : null;
}
