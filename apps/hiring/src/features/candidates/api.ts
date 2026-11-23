import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type CandidateDetail = components['schemas']['CandidateDetail'];
export const candidatesApi = {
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
    client.GET('/api/organizations/{organizationSlug}/hiring/candidates', {
      params: {
        path: { organizationSlug },
        query: {
          PageIndex: query.pageIndex,
          PageSize: query.pageSize,
          search: query.search,
          sort: query.sort,
          descending: query.descending,
          state: query.state,
        },
      },
    }),
  matches: (
    organizationSlug: string,
    query: { email: string; externalSystem: string; externalReference: string },
  ) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/candidates/matches', {
      params: { path: { organizationSlug }, query },
    }),
  saveSources: (
    organizationSlug: string,
    candidateSlug: string,
    body: components['schemas']['SaveCandidateSources'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}/sources', {
      params: { path: { organizationSlug, candidateSlug } },
      body,
    }),
  get: (organizationSlug: string, candidateSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}', {
      params: { path: { organizationSlug, candidateSlug } },
    }),
  create: (organizationSlug: string) =>
    client.POST('/api/organizations/{organizationSlug}/hiring/candidates', {
      params: { path: { organizationSlug } },
    }),
  save: (
    organizationSlug: string,
    candidateSlug: string,
    body: components['schemas']['SaveCandidate'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}', {
      params: { path: { organizationSlug, candidateSlug } },
      body,
    }),
  archive: (
    organizationSlug: string,
    candidateSlug: string,
    body: components['schemas']['ArchiveHiringRecord'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}/archive', {
      params: { path: { organizationSlug, candidateSlug } },
      body,
    }),
  history: (
    organizationSlug: string,
    candidateSlug: string,
    page: { pageIndex: number; pageSize: number },
  ) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/candidates/{candidateSlug}/history', {
      params: {
        path: { organizationSlug, candidateSlug },
        query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
      },
    }),
};
