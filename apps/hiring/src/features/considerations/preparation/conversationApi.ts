import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export type InterviewPreparationConversation =
  components['schemas']['InterviewPreparationConversation'];
const path = (organizationSlug: string, considerationSlug: string, activityKey = 0) => ({
  path: { organizationSlug, considerationSlug },
  query: { activityKey },
});
const conversationPath = (
  organizationSlug: string,
  considerationSlug: string,
  conversationId: string,
  activityKey: number,
) => ({ path: { organizationSlug, considerationSlug, conversationId }, query: { activityKey } });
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
  getLatestConversation: (organizationSlug: string, considerationSlug: string, activityKey = 0) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversation',
        { params: path(organizationSlug, considerationSlug, activityKey) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    considerationSlug: string,
    body: components['schemas']['GenerateInterviewPreparationProposal'],
    activityKey = 0,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations',
        { params: path(organizationSlug, considerationSlug, activityKey), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['RefineInterviewPreparationProposal'],
    activityKey = 0,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/refine',
        {
          params: conversationPath(
            organizationSlug,
            considerationSlug,
            conversationId,
            activityKey,
          ),
          body,
        },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyInterviewPreparationProposal'],
    activityKey = 0,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/apply',
        {
          params: conversationPath(
            organizationSlug,
            considerationSlug,
            conversationId,
            activityKey,
          ),
          body,
        },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    considerationSlug: string,
    conversationId: string,
    conversationVersion: InterviewPreparationConversation['version'],
    activityKey = 0,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/considerations/{considerationSlug}/interview-preparation/conversations/{conversationId}/discard',
        {
          params: conversationPath(
            organizationSlug,
            considerationSlug,
            conversationId,
            activityKey,
          ),
          body: { conversationVersion },
        },
      ),
    ),
};
