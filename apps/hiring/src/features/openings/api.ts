import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type Opening = components['schemas']['OpeningDetail'];
export type OpeningDraft = components['schemas']['OpeningDraft'];
export type OpeningConversation = components['schemas']['OpeningConversation'];
export type OpeningProposal = components['schemas']['OpeningProposal'];
const conversationPath = (
  organizationSlug: string,
  openingSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, openingSlug, conversationId } });
const path = (organizationSlug: string, openingSlug: string) => ({
  path: { organizationSlug, openingSlug },
});
export const openingsApi = {
  list: (
    organizationSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      search: string;
      sort: string;
      descending: boolean;
    },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/openings', {
        params: parameters(organizationSlug),
      }),
    ),
  get: (organizationSlug: string, openingSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}', {
        params: path(organizationSlug, openingSlug),
      }),
    ),
  saveDraft: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['SaveOpeningDraft'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/draft', {
        params: path(organizationSlug, openingSlug),
        body,
      }),
    ),
  getHistory: (
    organizationSlug: string,
    openingSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/history', {
        params: { ...path(organizationSlug, openingSlug), query },
      }),
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/openings/assistance', {
        params: parameters(organizationSlug),
      }),
    ),
  getLatestConversation: (organizationSlug: string, openingSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/conversation',
        { params: path(organizationSlug, openingSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['GenerateOpeningProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/conversations',
        { params: path(organizationSlug, openingSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    body: components['schemas']['RefineOpeningProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/conversations/{conversationId}/refine',
        {
          params: conversationPath(organizationSlug, openingSlug, conversationId),
          body,
        },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyOpeningProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/conversations/{conversationId}/apply',
        {
          params: conversationPath(organizationSlug, openingSlug, conversationId),
          body,
        },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    conversationVersion: number | string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, openingSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
