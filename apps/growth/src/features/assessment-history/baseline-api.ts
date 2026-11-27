import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type BaselineReviewItem = Schema['HistoricalBaselineReviewItem'];
export type BaselineReview = Schema['HistoricalBaselineReview'];
export type BaselineRubric = Schema['HistoricalBaselineRubric'];
export type BaselineConfirmation = Schema['ConfirmHistoricalBaseline'];

const own =
  '/api/organizations/{organizationSlug}/growth/me/assessment-history/{assessmentSlug}/baselines' as const;
const assigned = '/api/organizations/{organizationSlug}/growth/baseline-confirmations' as const;

export const baselineApi = {
  own: (organizationSlug: string, assessmentSlug: string) =>
    client.GET(own, { params: { path: { organizationSlug, assessmentSlug } } }),
  request: (
    organizationSlug: string,
    assessmentSlug: string,
    body: Schema['RequestHistoricalBaseline'],
  ) => client.POST(own, { params: { path: { organizationSlug, assessmentSlug } }, body }),
  assigned: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(assigned, { params: { path: { organizationSlug }, query: page } }),
  review: (organizationSlug: string, id: string) =>
    client.GET(`${assigned}/{id}`, { params: { path: { organizationSlug, id } } }),
  rubrics: (organizationSlug: string, id: string, search: string, pageIndex: number) =>
    client.GET(`${assigned}/{id}/rubrics`, {
      params: { path: { organizationSlug, id }, query: { search, pageIndex, pageSize: 25 } },
    }),
  confirm: (organizationSlug: string, id: string, body: BaselineConfirmation) =>
    client.POST(`${assigned}/{id}/confirm`, {
      params: { path: { organizationSlug, id } },
      body,
    }),
};
