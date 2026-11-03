import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type Preparation = components['schemas']['OpeningPreparationDetail'];
export type TeamPerson = components['schemas']['OpeningTeamPerson'];
const path = (organizationSlug: string, openingSlug: string) => ({
  path: { organizationSlug, openingSlug },
});
export const preparationApi = {
  get: (organizationSlug: string, openingSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/preparation',
        { params: path(organizationSlug, openingSlug) },
      ),
    ),
  candidates: (organizationSlug: string, search: string, pageIndex: number) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings/team-candidates', {
        params: { ...parameters(organizationSlug), query: { search, pageIndex, pageSize: 25 } },
      }),
    ),
  saveTeam: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['SaveOpeningTeam'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/team', {
        params: path(organizationSlug, openingSlug),
        body,
      }),
    ),
  recordReview: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['RecordOpeningPreparationReview'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/preparation/reviews',
        { params: path(organizationSlug, openingSlug), body },
      ),
    ),
};
