import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schemas = components['schemas'];
export type HandbookAuthoringCatalogue = Schemas['HandbookAuthoringCatalogue'];
export type HandbookDraftSummary = Schemas['HandbookDraftSummary'];
export type HandbookPageDraft = Schemas['HandbookPageDraft'];
export type CreateHandbookPage = Schemas['CreateHandbookPage'];
export type SaveHandbookPageDraft = Schemas['SaveHandbookPageDraft'];
export type DraftHandbookMarkdown = Schemas['DraftHandbookMarkdown'];
export type PublishHandbookPage = Schemas['PublishHandbookPage'];

export const handbookApi = {
  catalogue: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/handbook/authoring/pages', {
      params: parameters(organizationSlug),
    }),
  draft: (organizationSlug: string, pageSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}', {
      params: { path: { organizationSlug, pageSlug } },
    }),
  create: (organizationSlug: string, body: CreateHandbookPage) =>
    client.POST('/api/organizations/{organizationSlug}/handbook/authoring/pages', {
      params: parameters(organizationSlug),
      body,
    }),
  save: (organizationSlug: string, pageSlug: string, body: SaveHandbookPageDraft) =>
    client.PUT('/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}', {
      params: { path: { organizationSlug, pageSlug } },
      body,
    }),
  assistant: (organizationSlug: string, pageSlug: string) =>
    client.GET(
      '/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}/draft-assistant',
      {
        params: { path: { organizationSlug, pageSlug } },
      },
    ),
  sendInstruction: (organizationSlug: string, pageSlug: string, body: DraftHandbookMarkdown) =>
    client.POST(
      '/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}/draft-assistant',
      {
        params: { path: { organizationSlug, pageSlug } },
        body,
      },
    ),
  publish: (organizationSlug: string, pageSlug: string, body: PublishHandbookPage) =>
    client.POST(
      '/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}/publish',
      {
        params: { path: { organizationSlug, pageSlug } },
        body,
      },
    ),
};
