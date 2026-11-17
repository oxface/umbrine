import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Conversation = Schema['ReviewAssistantConversation'];
export type DraftProposal = Schema['ReviewDraftProposal'];
export type AssistanceKind = Schema['ReviewAssistanceKind'];
const root =
  '/api/organizations/{organizationSlug}/growth/performance-reviews/{id}/assistance' as const;
const params = (organizationSlug: string, id: string) => ({ path: { organizationSlug, id } });
const conversation = (organizationSlug: string, id: string, conversationId: string) => ({
  path: { organizationSlug, id, conversationId },
});
export const reviewAssistanceApi = {
  status: (organizationSlug: string, id: string) =>
    unwrap(client.GET(`${root}/status`, { params: params(organizationSlug, id) })),
  latest: (organizationSlug: string, id: string, kind: AssistanceKind, participantId?: string) =>
    unwrap(
      client.GET(`${root}/latest`, {
        params: { ...params(organizationSlug, id), query: { kind, participantId } },
      }),
    ),
  generate: (organizationSlug: string, id: string, body: Schema['GenerateReviewDraft']) =>
    unwrap(client.POST(root, { params: params(organizationSlug, id), body })),
  refine: (
    organizationSlug: string,
    id: string,
    conversationId: string,
    body: Schema['RefineReviewDraft'],
  ) =>
    unwrap(
      client.POST(`${root}/{conversationId}/refine`, {
        params: conversation(organizationSlug, id, conversationId),
        body,
      }),
    ),
  adopt: (
    organizationSlug: string,
    id: string,
    conversationId: string,
    body: Schema['AdoptReviewDraft'],
  ) =>
    unwrap(
      client.POST(`${root}/{conversationId}/adopt`, {
        params: conversation(organizationSlug, id, conversationId),
        body,
      }),
    ),
  discard: (
    organizationSlug: string,
    id: string,
    conversationId: string,
    expectedVersion: Conversation['version'],
  ) =>
    unwrap(
      client.POST(`${root}/{conversationId}/discard`, {
        params: conversation(organizationSlug, id, conversationId),
        body: { expectedVersion },
      }),
    ),
};
