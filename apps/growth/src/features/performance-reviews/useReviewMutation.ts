import { useMutation, useQueryClient } from '@tanstack/react-query';
import type { Review } from './api';
import { reviewKey, reviewMutationKey, reviewRefused } from './query-keys';
export function useReviewMutation<T = void>(
  organizationSlug: string,
  userId: string,
  id: string,
  mutationFn: (value: T) => Promise<Review>,
) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: reviewMutationKey(userId, organizationSlug, id),
    mutationFn,
    onError: (error) => reviewRefused(client, userId, organizationSlug, id, error),
    meta: { errorDisplay: 'inline' },
    onSuccess: async (result) => {
      await client.cancelQueries({ queryKey: reviewKey(userId, organizationSlug, id) });
      client.setQueryData(reviewKey(userId, organizationSlug, id), result);
      await client.invalidateQueries({
        queryKey: ['growth-performance-reviews', userId, organizationSlug],
      });
    },
  });
}
