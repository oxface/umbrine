import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type OpeningType = components['schemas']['OpeningTypeDetail'];
export type OpeningTypeDraft = components['schemas']['OpeningTypeDraft'];
export type OpeningTypeRevision = components['schemas']['OpeningTypeRevision'];
export type CriterionReference = components['schemas']['OpeningTypeCriterionReference'];
const path = (organizationSlug: string, openingTypeSlug: string) => ({
  path: { organizationSlug, openingTypeSlug },
});
export const openingTypesApi = {
  list: (
    organizationSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      search: string;
      state: string;
      sort: string;
      descending: boolean;
    },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/opening-types', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/opening-types', {
        params: parameters(organizationSlug),
      }),
    ),
  get: (organizationSlug: string, openingTypeSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}', {
        params: path(organizationSlug, openingTypeSlug),
      }),
    ),
  save: (
    organizationSlug: string,
    openingTypeSlug: string,
    body: components['schemas']['SaveOpeningTypeDraft'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/draft',
        {
          params: path(organizationSlug, openingTypeSlug),
          body,
        },
      ),
    ),
  publish: (
    organizationSlug: string,
    openingTypeSlug: string,
    expectedVersion: OpeningType['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/publish',
        {
          params: path(organizationSlug, openingTypeSlug),
          body: { expectedVersion },
        },
      ),
    ),
  revise: (
    organizationSlug: string,
    openingTypeSlug: string,
    expectedVersion: OpeningType['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/revise',
        {
          params: path(organizationSlug, openingTypeSlug),
          body: { expectedVersion },
        },
      ),
    ),
  revision: (organizationSlug: string, openingTypeSlug: string, number: number) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/revisions/{number}',
        { params: { path: { organizationSlug, openingTypeSlug, number } } },
      ),
    ),
  history: (
    organizationSlug: string,
    openingTypeSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/history',
        {
          params: { ...path(organizationSlug, openingTypeSlug), query },
        },
      ),
    ),
};
