import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewPreparation = components['schemas']['InterviewPreparationDetail'];
export type PreparedSection = components['schemas']['PreparedInterviewSection'];
export type PreparationMaterial = components['schemas']['PreparationMaterial'];
export const preparationApi = {
  get: (organizationSlug: string, considerationSlug: string, activityKey = 0) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation',
        { params: { path: { organizationSlug, considerationSlug }, query: { activityKey } } },
      ),
    ),
  save: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['SaveInterviewPreparation'],
    activityKey = 0,
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation',
        { params: { path: { organizationSlug, considerationSlug }, query: { activityKey } }, body },
      ),
    ),
  materials: (
    organizationSlug: string,
    considerationSlug: string,
    sectionKey: string,
    personId: string,
    pageIndex: number,
    pageSize: number,
    search: string,
    activityKey = 0,
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/materials',
        {
          params: {
            path: { organizationSlug, considerationSlug },
            query: {
              sectionKey,
              personId,
              PageIndex: pageIndex,
              PageSize: pageSize,
              search,
              activityKey,
            },
          },
        },
      ),
    ),
};
