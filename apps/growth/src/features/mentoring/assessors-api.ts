import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type AssessorSet = Schema['RoadmapAssessorSet'];
export type AssessorSummary = Schema['RoadmapAssessorSummary'];
const root =
  '/api/organizations/{organizationSlug}/growth/mentoring/{personSlug}/roadmaps' as const;
const subject = (organizationSlug: string, personSlug: string, roadmapId: string) => ({
  path: { organizationSlug, personSlug, roadmapId },
});
export const assessorsApi = {
  list: (organizationSlug: string, personSlug: string, pageIndex: number, pageSize: number) =>
    unwrap(
      client.GET(root, {
        params: { path: { organizationSlug, personSlug }, query: { pageIndex, pageSize } },
      }),
    ),
  get: (organizationSlug: string, personSlug: string, roadmapId: string) =>
    unwrap(
      client.GET(`${root}/{roadmapId}/assessors`, {
        params: subject(organizationSlug, personSlug, roadmapId),
      }),
    ),
  change: (
    organizationSlug: string,
    personSlug: string,
    roadmapId: string,
    body: Schema['ChangeRoadmapAssessor'],
  ) =>
    unwrap(
      client.PUT(`${root}/{roadmapId}/assessors`, {
        params: subject(organizationSlug, personSlug, roadmapId),
        body,
      }),
    ),
  history: (
    organizationSlug: string,
    personSlug: string,
    roadmapId: string,
    pageIndex: number,
    pageSize: number,
  ) =>
    unwrap(
      client.GET(`${root}/{roadmapId}/assessor-history`, {
        params: {
          ...subject(organizationSlug, personSlug, roadmapId),
          query: { pageIndex, pageSize },
        },
      }),
    ),
  own: (organizationSlug: string, roadmapId: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/growth/me/roadmaps/{roadmapId}/assessors', {
        params: { path: { organizationSlug, roadmapId } },
      }),
    ),
  shared: (organizationSlug: string, personSlug: string, roadmapId: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/growth/shared-roadmaps/{personSlug}/roadmaps/{roadmapId}/assessors',
        { params: subject(organizationSlug, personSlug, roadmapId) },
      ),
    ),
};
