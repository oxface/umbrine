import { client, unwrap, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
export { ApiError } from '@umbrine/api-client';
export type ContentItem = components['schemas']['InterviewContentDetail'];
export type Batch = components['schemas']['InterviewContentBatch'];
export type Exclusion = components['schemas']['InterviewContentExclusion'];
export type Kind = components['schemas']['InterviewContentKind'];
export type ContentText = components['schemas']['InterviewContentText'];
export type Draft = components['schemas']['InterviewContentDraft'];
export type Conversation = components['schemas']['InterviewContentConversation'];
export type Revision = components['schemas']['InterviewContentRevision'];
const path = (organizationSlug: string, itemSlug: string) => ({
  path: { organizationSlug, itemSlug },
});
const conversationPath = (organizationSlug: string, itemSlug: string, conversationId: string) => ({
  path: { organizationSlug, itemSlug, conversationId },
});
export const api = {
  listCriteria: (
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
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content/criteria', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  list: (
    organizationSlug: string,
    query: {
      pageIndex: number;
      pageSize: number;
      search: string;
      state: string;
      kind?: Kind;
      sort: string;
      descending: boolean;
      criterionSlug?: string;
    },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  create: (
    organizationSlug: string,
    kind: Kind,
    criterion?: { criterionSlug: string; revision: number },
  ) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/hiring/interview-content', {
        params: { ...parameters(organizationSlug), query: { kind, ...criterion } },
      }),
    ),
  get: (organizationSlug: string, itemSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}', {
        params: path(organizationSlug, itemSlug),
      }),
    ),
  saveDraft: (
    organizationSlug: string,
    itemSlug: string,
    body: components['schemas']['SaveInterviewContentDraft'],
  ) =>
    unwrap(
      client.PUT(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/draft',
        {
          params: path(organizationSlug, itemSlug),
          body,
        },
      ),
    ),
  publish: (
    organizationSlug: string,
    itemSlug: string,
    expectedVersion: ContentItem['version'],
    expectedSourceVersion: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/publish',
        {
          params: path(organizationSlug, itemSlug),
          body: { expectedVersion, expectedSourceVersion },
        },
      ),
    ),
  revise: (organizationSlug: string, itemSlug: string, expectedVersion: ContentItem['version']) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/revise',
        {
          params: path(organizationSlug, itemSlug),
          body: { expectedVersion },
        },
      ),
    ),
  getRevision: (organizationSlug: string, itemSlug: string, number: number) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/revisions/{number}',
        { params: { path: { organizationSlug, itemSlug, number } } },
      ),
    ),
  getHistory: (
    organizationSlug: string,
    itemSlug: string,
    query: { pageIndex: number; pageSize: number },
  ) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/history',
        {
          params: { ...path(organizationSlug, itemSlug), query },
        },
      ),
    ),
  remove: (organizationSlug: string, itemSlug: string, expectedVersion: ContentItem['version']) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/remove',
        { params: path(organizationSlug, itemSlug), body: { expectedVersion } },
      ),
    ),
  restore: (organizationSlug: string, itemSlug: string, expectedVersion: ContentItem['version']) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/restore',
        { params: path(organizationSlug, itemSlug), body: { expectedVersion } },
      ),
    ),
  exclude: (
    organizationSlug: string,
    itemSlug: string,
    expectedVersion: ContentItem['version'],
    reason: string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/exclusion',
        { params: path(organizationSlug, itemSlug), body: { expectedVersion, reason } },
      ),
    ),
  exclusions: (
    organizationSlug: string,
    query: { pageIndex: number; pageSize: number; criterionSlug?: string },
  ) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content/exclusions', {
        params: { ...parameters(organizationSlug), query },
      }),
    ),
  restoreExclusion: (organizationSlug: string, exclusionId: string) =>
    unwrap(
      client.DELETE(
        '/api/organizations/{organizationSlug}/hiring/interview-content/exclusions/{exclusionId}',
        { params: { path: { organizationSlug, exclusionId } } },
      ),
    ),
  getAssistanceStatus: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/hiring/interview-content/assistance', {
        params: parameters(organizationSlug),
      }),
    ),
  getLatestConversation: (organizationSlug: string, itemSlug: string) =>
    unwrap(
      client.GET(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/conversation',
        { params: path(organizationSlug, itemSlug) },
      ),
    ),
  generateProposal: (
    organizationSlug: string,
    itemSlug: string,
    body: components['schemas']['GenerateInterviewContentProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/conversations',
        { params: path(organizationSlug, itemSlug), body },
      ),
    ),
  refineProposal: (
    organizationSlug: string,
    itemSlug: string,
    conversationId: string,
    body: components['schemas']['RefineInterviewContentProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/conversations/{conversationId}/refine',
        {
          params: conversationPath(organizationSlug, itemSlug, conversationId),
          body,
        },
      ),
    ),
  applyProposal: (
    organizationSlug: string,
    itemSlug: string,
    conversationId: string,
    body: components['schemas']['ApplyInterviewContentProposal'],
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/conversations/{conversationId}/apply',
        {
          params: conversationPath(organizationSlug, itemSlug, conversationId),
          body,
        },
      ),
    ),
  discardProposal: (
    organizationSlug: string,
    itemSlug: string,
    conversationId: string,
    conversationVersion: number | string,
  ) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/hiring/interview-content/{itemSlug}/conversations/{conversationId}/discard',
        {
          params: conversationPath(organizationSlug, itemSlug, conversationId),
          body: { conversationVersion, reason: '' },
        },
      ),
    ),
};
