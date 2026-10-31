import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type OpeningType = components['schemas']['OpeningTypeDetail'];
export type OpeningTypeDraft = components['schemas']['OpeningTypeDraft'];
export type OpeningTypeRevision = components['schemas']['OpeningTypeRevision'];
export type CriterionReference = components['schemas']['OpeningTypeCriterionReference'];
export type TypeConversation = components['schemas']['OpeningTypeConversation'];
export type TypeProposal = components['schemas']['OpeningTypeProposal'];
const conversationPath = (
  organizationSlug: string,
  openingTypeSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, openingTypeSlug, conversationId } });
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
  saveDraft: (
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
  getRevision: (organizationSlug: string, openingTypeSlug: string, number: number) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/revisions/{number}',
        { params: { path: { organizationSlug, openingTypeSlug, number } } },
      ),
    ),
  getHistory: (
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
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/opening-types/assistance', {
        params: parameters(organizationSlug),
      }),
    ),
  getLatestConversation: (organizationSlug: string, openingTypeSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/conversation',
        { params: path(organizationSlug, openingTypeSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    openingTypeSlug: string,
    body: components['schemas']['GenerateOpeningTypeProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/conversations',
        { params: path(organizationSlug, openingTypeSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    openingTypeSlug: string,
    conversationId: string,
    body: components['schemas']['RefineOpeningTypeProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/conversations/{conversationId}/refine',
        {
          params: conversationPath(organizationSlug, openingTypeSlug, conversationId),
          body,
        },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    openingTypeSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyOpeningTypeProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/conversations/{conversationId}/apply',
        {
          params: conversationPath(organizationSlug, openingTypeSlug, conversationId),
          body,
        },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    openingTypeSlug: string,
    conversationId: string,
    conversationVersion: number | string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/opening-types/{openingTypeSlug}/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, openingTypeSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
