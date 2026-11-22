import { client, parameters, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schemas = components['schemas'];
export type HandbookAuthoringCatalogue = Schemas['HandbookAuthoringCatalogue'];
export type HandbookDraftSummary = Schemas['HandbookDraftSummary'];
export type HandbookPageDraft = Schemas['HandbookPageDraft'];
export type CreateHandbookPage = Schemas['CreateHandbookPage'];
export type SaveHandbookPageDraft = Schemas['SaveHandbookPageDraft'];
export type PublishHandbookPage = Schemas['PublishHandbookPage'];

export const handbookApi = {
  permissions: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/permissions', {
        params: parameters(organizationSlug),
      }),
    ),
  catalogue: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/handbook/authoring/pages', {
        params: parameters(organizationSlug),
      }),
    ),
  draft: (organizationSlug: string, pageSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}', {
        params: { path: { organizationSlug, pageSlug } },
      }),
    ),
  create: (organizationSlug: string, body: CreateHandbookPage) =>
    unwrap(
      client.POST('/api/organizations/{organizationSlug}/handbook/authoring/pages', {
        params: parameters(organizationSlug),
        body,
      }),
    ),
  save: (organizationSlug: string, pageSlug: string, body: SaveHandbookPageDraft) =>
    unwrap(
      client.PUT('/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}', {
        params: { path: { organizationSlug, pageSlug } },
        body,
      }),
    ),
  publish: (organizationSlug: string, pageSlug: string, body: PublishHandbookPage) =>
    unwrap(
      client.POST(
        '/api/organizations/{organizationSlug}/handbook/authoring/pages/{pageSlug}/publish',
        {
          params: { path: { organizationSlug, pageSlug } },
          body,
        },
      ),
    ),
};
