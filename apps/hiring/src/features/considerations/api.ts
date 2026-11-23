import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type ConsiderationDetail = components['schemas']['ConsiderationDetail'];
export const considerationsApi = {
  list: (
    organizationSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      search?: string;
      sort?: string;
      descending?: boolean;
      state?: string;
      candidateSlug?: string;
      openingSlug?: string;
    },
  ) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/considerations', {
      params: {
        path: { organizationSlug },
        query: {
          PageIndex: query.pageIndex,
          PageSize: query.pageSize,
          search: query.search,
          sort: query.sort,
          descending: query.descending,
          state: query.state,
          candidateSlug: query.candidateSlug,
          openingSlug: query.openingSlug,
        },
      },
    }),
  get: (organizationSlug: string, considerationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}', {
      params: { path: { organizationSlug, considerationSlug } },
    }),
  create: (organizationSlug: string, body: components['schemas']['CreateConsideration']) =>
    client.POST('/api/organizations/{organizationSlug}/hiring/considerations', {
      params: { path: { organizationSlug } },
      body,
    }),
  save: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['SaveScreeningNotes'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/context',
      { params: { path: { organizationSlug, considerationSlug } }, body },
    ),
  registerCandidate: (
    organizationSlug: string,
    body: components['schemas']['RegisterCandidateForOpening'],
  ) =>
    client.POST('/api/organizations/{organizationSlug}/hiring/considerations/register-candidate', {
      params: { path: { organizationSlug } },
      body,
    }),
  selectBackground: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['SelectCandidateBackground'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/background-source',
      { params: { path: { organizationSlug, considerationSlug } }, body },
    ),
  refreshCv: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['RefreshCandidateCv'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/cv',
      { params: { path: { organizationSlug, considerationSlug } }, body },
    ),
  archive: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['ArchiveHiringRecord'],
  ) =>
    client.PUT(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/archive',
      { params: { path: { organizationSlug, considerationSlug } }, body },
    ),
  history: (
    organizationSlug: string,
    considerationSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/history',
      {
        params: {
          path: { organizationSlug, considerationSlug },
          query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
        },
      },
    ),
};
