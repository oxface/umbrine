import type { QueryClient } from '@tanstack/react-query';
export const reviewKey = (userId: string, organizationSlug: string, id: string) => [
  'growth-performance-review',
  userId,
  organizationSlug,
  id,
];
export const reviewMutationKey = (userId: string, organizationSlug: string, id: string) => [
  ...reviewKey(userId, organizationSlug, id),
  'mutation',
];
export async function reviewRefused(
  client: QueryClient,
  userId: string,
  organizationSlug: string,
  id: string,
  error: unknown,
) {
  if (
    !error ||
    typeof error !== 'object' ||
    !('status' in error) ||
    ![401, 403, 404].includes(Number(error.status))
  )
    return;
  await Promise.all([
    client.cancelQueries({
      queryKey: ['growth-performance-assistance', userId, organizationSlug, id],
    }),
    client.cancelQueries({ queryKey: ['growth-performance-edit', userId, organizationSlug, id] }),
  ]);
  client.removeQueries({
    queryKey: ['growth-performance-assistance', userId, organizationSlug, id],
  });
  client.removeQueries({ queryKey: ['growth-performance-edit', userId, organizationSlug, id] });
  await client.resetQueries({ queryKey: reviewKey(userId, organizationSlug, id) });
}
