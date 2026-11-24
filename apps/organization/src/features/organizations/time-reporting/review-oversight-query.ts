import { useQuery } from '@tanstack/react-query';
import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
import { useAccount } from '@umbrine/auth';

export type ProjectReviewIssue = NonNullable<components['schemas']['ProjectReviewIssue']>;
export type ProjectReviewExceptionRow = components['schemas']['ProjectReviewExceptionRow'];

export function useReviewOversight(
  organizationSlug: string,
  issue: ProjectReviewIssue,
  page: { index: number; size: number },
) {
  const { user } = useAccount();

  return useQuery({
    queryKey: ['project-review-oversight', user.id, organizationSlug, issue, page],
    queryFn: () =>
      client.GET('/api/organizations/{organizationSlug}/time-reporting/coverage/review-oversight', {
        params: {
          ...parameters(organizationSlug),
          query: { issue, PageIndex: page.index, PageSize: page.size },
        },
      }),
    meta: { errorDisplay: 'inline' },
  });
}
