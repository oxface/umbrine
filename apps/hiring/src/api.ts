import { client, unwrap, parameters, csrf } from '@umbrine/api-client';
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
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/criterion-defaults', {
        params: parameters(organizationSlug),
        body,
        headers: csrf(token),
      }),
    ),
  organizations: () => unwrap(client.GET('/api/organizations')),
  permissions: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/permissions', {
        params: parameters(organizationSlug),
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
  create: (organizationSlug: string, token: string) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria', {
        params: parameters(organizationSlug),
        headers: csrf(token),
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
    token: string,
  ) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/draft', {
        params: path(organizationSlug, criterionSlug),
        body,
        headers: csrf(token),
      }),
    ),
  publish: (
    organizationSlug: string,
    criterionSlug: string,
    expectedVersion: Criterion['version'],
    token: string,
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/publish', {
        params: path(organizationSlug, criterionSlug),
        body: { expectedVersion },
        headers: csrf(token),
      }),
    ),
  revise: (
    organizationSlug: string,
    criterionSlug: string,
    expectedVersion: Criterion['version'],
    token: string,
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/revise', {
        params: path(organizationSlug, criterionSlug),
        body: { expectedVersion },
        headers: csrf(token),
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
    token: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations',
        { params: path(organizationSlug, criterionSlug), body, headers: csrf(token) },
      ),
    ),
  refine: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    body: components['schemas']['RefineCriterionProposal'],
    token: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/refine',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body,
          headers: csrf(token),
        },
      ),
    ),
  adopt: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    body: components['schemas']['AdoptCriterionProposal'],
    token: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/apply',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body,
          headers: csrf(token),
        },
      ),
    ),
  discard: (
    organizationSlug: string,
    criterionSlug: string,
    conversationId: string,
    conversationVersion: number | string,
    token: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/criteria/{criterionSlug}/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, criterionSlug, conversationId),
          body: { conversationVersion },
          headers: csrf(token),
        },
      ),
    ),
};
