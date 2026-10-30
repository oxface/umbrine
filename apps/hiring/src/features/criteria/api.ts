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
  defaults: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criterion-defaults', {
        params: parameters(organizationSlug),
      }),
    ),
  saveDefaults: (
    organizationSlug: string,
    body: components['schemas']['SaveCriterionScaleDefaults'],
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/criterion-defaults', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  criteria: (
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
  criterion: (organizationSlug: string, criterionSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}', {
        params: path(organizationSlug, criterionSlug),
      }),
    ),
  save: (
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
  revision: (organizationSlug: string, criterionSlug: string, number: number) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/revisions/{number}',
        { params: { path: { organizationSlug, criterionSlug, number } } },
      ),
    ),
  history: (
    organizationSlug: string,
    criterionSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/history', {
        params: { ...path(organizationSlug, criterionSlug), query },
      }),
    ),
  assistance: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/criteria/assistance', {
        params: parameters(organizationSlug),
      }),
    ),
  conversation: (organizationSlug: string, criterionSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversation',
        { params: path(organizationSlug, criterionSlug) },
      ),
    ),
  generate: (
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
  refine: (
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
  adopt: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    body: components['schemas']['AdoptCriterionProposal'],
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
  discard: (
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
