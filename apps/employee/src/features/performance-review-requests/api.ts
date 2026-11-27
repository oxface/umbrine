import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type ReviewRequest = components['schemas']['PerformanceReviewRequestSummary'];
const root =
  '/api/organizations/{organizationSlug}/growth/performance-reviews/requests/mine' as const;

export const reviewRequestsApi = {
  list: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(root, { params: { path: { organizationSlug }, query: page } }),
  submit: (organizationSlug: string, note: string) =>
    client.POST(root, { params: { path: { organizationSlug } }, body: { note } }),
  withdraw: (organizationSlug: string, id: string) =>
    client.POST(`${root}/{id}/withdraw`, { params: { path: { organizationSlug, id } } }),
};
