import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type ReviewRequest = components['schemas']['PerformanceReviewRequestSummary'];
const root =
  '/api/organizations/{organizationSlug}/growth/performance-reviews/requests/assigned' as const;

export const assignedReviewRequestsApi = {
  list: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(root, { params: { path: { organizationSlug }, query: page } }),
  prepare: (organizationSlug: string, id: string) =>
    client.POST(`${root}/{id}/prepare`, { params: { path: { organizationSlug, id } } }),
  decline: (organizationSlug: string, id: string, reason: string) =>
    client.POST(`${root}/{id}/decline`, {
      params: { path: { organizationSlug, id } },
      body: { reason },
    }),
};
