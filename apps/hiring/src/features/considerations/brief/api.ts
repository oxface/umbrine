import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type CandidateBrief = components['schemas']['CandidateBriefDetail'];
export type CandidateBriefContent = components['schemas']['CandidateBriefContent'];
export type CandidateBriefWarning = components['schemas']['CandidateBriefWarning'];
export type CandidateBriefWarningKind = components['schemas']['CandidateBriefWarningKind'];
export type CandidateBriefConversation = components['schemas']['CandidateBriefConversation'];
const path = (organizationSlug: string, considerationSlug: string) => ({
  path: { organizationSlug, considerationSlug },
});
const conversationPath = (
  organizationSlug: string,
  considerationSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, considerationSlug, conversationId } });
export const briefApi = {
  get: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief',
        {
          params: path(organizationSlug, considerationSlug),
        },
      ),
    ),
  save: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['SaveCandidateBrief'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief',
        {
          params: path(organizationSlug, considerationSlug),
          body,
        },
      ),
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/considerations/brief-assistance', {
        params: { path: { organizationSlug } },
      }),
    ),
  getLatestConversation: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief/conversation',
        { params: path(organizationSlug, considerationSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['GenerateCandidateBriefProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief/conversations',
        { params: path(organizationSlug, considerationSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['RefineCandidateBriefProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief/conversations/{conversationId}/refine',
        { params: conversationPath(organizationSlug, considerationSlug, conversationId), body },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyCandidateBriefProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief/conversations/{conversationId}/apply',
        { params: conversationPath(organizationSlug, considerationSlug, conversationId), body },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    conversationVersion: CandidateBriefConversation['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/brief/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, considerationSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
