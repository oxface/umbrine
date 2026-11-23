import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type Blueprint = components['schemas']['OpeningBlueprintDetail'];
export type BlueprintContent = components['schemas']['OpeningBlueprintContent'];
export type BlueprintSection = components['schemas']['OpeningBlueprintSection'];
export type BlueprintConversation = components['schemas']['OpeningBlueprintConversation'];
const path = (organizationSlug: string, openingSlug: string) => ({
  path: { organizationSlug, openingSlug },
});
const conversationPath = (
  organizationSlug: string,
  openingSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, openingSlug, conversationId } });
export const blueprintApi = {
  get: (organizationSlug: string, openingSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint', {
      params: path(organizationSlug, openingSlug),
    }),
  save: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['SaveOpeningBlueprint'],
  ) =>
    client.PUT('/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint', {
      params: path(organizationSlug, openingSlug),
      body,
    }),
  history: (
    organizationSlug: string,
    openingSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/history',
      {
        params: {
          ...path(organizationSlug, openingSlug),
          query: { PageIndex: query.pageIndex, PageSize: query.pageSize },
        },
      },
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/hiring/openings/blueprint-assistance', {
      params: { path: { organizationSlug } },
    }),
  getLatestConversation: (organizationSlug: string, openingSlug: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/conversation',
      { params: path(organizationSlug, openingSlug) },
    ),
  generateProposal: (
    organizationSlug: string,
    openingSlug: string,
    body: components['schemas']['GenerateOpeningBlueprintProposal'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/conversations',
      { params: path(organizationSlug, openingSlug), body },
    ),
  refineProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    body: components['schemas']['RefineOpeningBlueprintProposal'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/conversations/{conversationId}/refine',
      { params: conversationPath(organizationSlug, openingSlug, conversationId), body },
    ),
  applyProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyOpeningBlueprintProposal'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/conversations/{conversationId}/apply',
      { params: conversationPath(organizationSlug, openingSlug, conversationId), body },
    ),
  discardProposal: (
    organizationSlug: string,
    openingSlug: string,
    conversationId: string,
    conversationVersion: BlueprintConversation['version'],
  ) =>
    client.POST(
      '/api/organizations/{organizationSlug}/hiring/openings/{openingSlug}/blueprint/conversations/{conversationId}/discard',
      {
        params: conversationPath(organizationSlug, openingSlug, conversationId),
        body: { conversationVersion },
      },
    ),
};
