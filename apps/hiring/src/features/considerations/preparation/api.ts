import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewPreparation = components['schemas']['InterviewPreparationDetail'];
export type PreparedSection = components['schemas']['PreparedInterviewSection'];
export type PreparationMaterial = components['schemas']['PreparationMaterial'];
export const preparationApi = {
  get: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation',
        { params: { path: { organizationSlug, considerationSlug } } },
      ),
    ),
  save: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['SaveInterviewPreparation'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation',
        { params: { path: { organizationSlug, considerationSlug } }, body },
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
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/materials',
        {
          params: {
            path: { organizationSlug, considerationSlug },
            query: { sectionKey, personId, PageIndex: pageIndex, PageSize: pageSize, search },
          },
        },
      ),
    ),
};
