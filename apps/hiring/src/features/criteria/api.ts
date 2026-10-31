import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';
export type ScaleDefaults = components['schemas']['CriterionScaleDefaults'];
export type Criterion = components['schemas']['CriterionDetail'];
export type Draft = components['schemas']['CriterionDraft'];
export type Conversation = components['schemas']['CriterionConversation'];
export type Revision = components['schemas']['CriterionRevision'];
export type Scope = components['schemas']['CriterionProposalScope'];
const path = (organizationSlug: string, criterionSlug: string) => ({
  path: { organizationSlug, criterionSlug },
});
const conversationPath = (
  organizationSlug: string,
  criterionSlug: string,
  conversationId: string,
) => ({ path: { organizationSlug, criterionSlug, conversationId } });
export const api = {
  getScaleDefaults: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criterion-defaults', {
        params: parameters(organizationSlug),
      }),
    ),
  saveScaleDefaults: (
    organizationSlug: string,
    body: components['schemas']['SaveCriterionScaleDefaults'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/criterion-defaults', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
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
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  create: (organizationSlug: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria', {
        params: parameters(organizationSlug),
      }),
    ),
  get: (organizationSlug: string, criterionSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}', {
        params: path(organizationSlug, criterionSlug),
      }),
    ),
  saveDraft: (
    organizationSlug: string,
    criterionSlug: string,
    body: components['schemas']['SaveCriterionDraft'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/draft', {
        params: path(organizationSlug, criterionSlug),
        body,
      }),
    ),
  publish: (
    organizationSlug: string,
    criterionSlug: string,
    expectedVersion: Criterion['version'],
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/publish', {
        params: path(organizationSlug, criterionSlug),
        body: { expectedVersion },
      }),
    ),
  revise: (
    organizationSlug: string,
    criterionSlug: string,
    expectedVersion: Criterion['version'],
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/revise', {
        params: path(organizationSlug, criterionSlug),
        body: { expectedVersion },
      }),
    ),
  getRevision: (organizationSlug: string, criterionSlug: string, number: number) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/revisions/{number}',
        { params: { path: { organizationSlug, criterionSlug, number } } },
      ),
    ),
  getHistory: (
    organizationSlug: string,
    criterionSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/history', {
        params: { ...path(organizationSlug, criterionSlug), query },
      }),
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/assistance', {
        params: parameters(organizationSlug),
      }),
    ),
  getLatestConversation: (organizationSlug: string, criterionSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversation',
        { params: path(organizationSlug, criterionSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    criterionSlug: string,
    body: components['schemas']['GenerateCriterionProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations',
        { params: path(organizationSlug, criterionSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    body: components['schemas']['RefineCriterionProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/refine',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body,
        },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyCriterionProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/apply',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body,
        },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    conversationVersion: number | string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body: { conversationVersion },
        },
      ),
    ),
};
