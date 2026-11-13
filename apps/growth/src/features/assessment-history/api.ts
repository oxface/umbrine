import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Assessment = Schema['HistoricalAssessmentDetail'];
export type Content = Schema['HistoricalAssessmentContent'];
export type SkillResult = Schema['HistoricalSkillResult'];
export type Participant = Schema['HistoricalParticipant'];
export type Conclusion = Schema['HistoricalConclusion'];
export type Summary = Schema['HistoricalReportedSummary'];
const root = '/api/organizations/{organizationSlug}/growth/me/assessment-history' as const;
const item = `${root}/{assessmentSlug}` as const;
const address = (organizationSlug: string, assessmentSlug: string) => ({
  path: { organizationSlug, assessmentSlug },
});
export const assessmentApi = {
  list: (organizationSlug: string, pageIndex: number, pageSize: number) =>
    unwrap(
      client.GET(root, {
        params: { ...parameters(organizationSlug), query: { pageIndex, pageSize } },
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(client.POST(root, { params: parameters(organizationSlug) })),
  get: (organizationSlug: string, assessmentSlug: string) =>
    unwrap(client.GET(item, { params: address(organizationSlug, assessmentSlug) })),
  save: (organizationSlug: string, record: Assessment, content: Content) =>
    unwrap(
      client.PUT(item, {
        params: address(organizationSlug, record.slug),
        body: { content, expectedVersion: record.version },
      }),
    ),
  record: (organizationSlug: string, record: Assessment) =>
    unwrap(
      client.POST(`${item}/record`, {
        params: address(organizationSlug, record.slug),
        body: { expectedVersion: record.version },
      }),
    ),
  correct: (organizationSlug: string, record: Assessment, reason: string) =>
    unwrap(
      client.POST(`${item}/correct`, {
        params: address(organizationSlug, record.slug),
        body: { reason, expectedVersion: record.version },
      }),
    ),
  history: (
    organizationSlug: string,
    assessmentSlug: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    unwrap(
      client.GET(`${item}/history`, {
        params: { ...address(organizationSlug, assessmentSlug), query: { pageIndex, pageSize } },
      }),
    ),
};
