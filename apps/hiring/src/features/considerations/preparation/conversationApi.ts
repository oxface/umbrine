import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewPreparationConversation =
  components['schemas']['InterviewPreparationConversation'];
const path = (organizationSlug: string, considerationSlug: string) => ({
  path: { organizationSlug, considerationSlug },
});
const conversationPath = (
  organizationSlug: string,
  considerationSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, considerationSlug, conversationId } });
export const preparationConversationApi = {
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/interview-preparation-assistance',
        {
          params: { path: { organizationSlug } },
        },
      ),
    ),
  getLatestConversation: (organizationSlug: string, considerationSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversation',
        { params: path(organizationSlug, considerationSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['GenerateInterviewPreparationProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations',
        { params: path(organizationSlug, considerationSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['RefineInterviewPreparationProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/refine',
        { params: conversationPath(organizationSlug, considerationSlug, conversationId), body },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyInterviewPreparationProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/apply',
        { params: conversationPath(organizationSlug, considerationSlug, conversationId), body },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    conversationVersion: InterviewPreparationConversation['version'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, considerationSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
