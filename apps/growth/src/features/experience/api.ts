import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type Experience = Schema['ExperienceDetail'];
export type ExperienceContent = Schema['ExperienceDraft'];
export type ExperienceWorkspace = Schema['ExperienceWorkspace'];
const root = '/api/organizations/{organizationSlug}/growth/me/experience' as const;
const policyRoot = '/api/organizations/{organizationSlug}/growth/experience-policy' as const;
export const experienceApi = {
  workspace: (organizationSlug: string, personSlug?: string) =>
    personSlug
      ? client.GET(
          '/api/organizations/{organizationSlug}/growth/shared-experience/{personSlug}/workspace',
          { params: { path: { organizationSlug, personSlug } } },
        )
      : client.GET(`${root}/workspace`, { params: { path: { organizationSlug } } }),
  list: (
    organizationSlug: string,
    pageIndex: number,
    pageSize: number,
    search: string,
    archived: boolean,
    personSlug?: string,
  ) =>
    personSlug
      ? client.GET('/api/organizations/{organizationSlug}/growth/shared-experience/{personSlug}', {
          params: {
            path: { organizationSlug, personSlug },
            query: { pageIndex, pageSize, search, archived },
          },
        })
      : client.GET(root, {
          params: {
            path: { organizationSlug },
            query: { pageIndex, pageSize, search, archived },
          },
        }),
  get: (organizationSlug: string, id: string, personSlug?: string) =>
    personSlug
      ? client.GET(
          '/api/organizations/{organizationSlug}/growth/shared-experience/{personSlug}/{id}',
          { params: { path: { organizationSlug, personSlug, id } } },
        )
      : client.GET(`${root}/{id}`, { params: { path: { organizationSlug, id } } }),
  create: (organizationSlug: string) =>
    client.POST(root, { params: { path: { organizationSlug } } }),
  save: (organizationSlug: string, record: Experience, content: ExperienceContent) =>
    client.PUT(`${root}/{id}`, {
      params: { path: { organizationSlug, id: record.id } },
      body: { expectedVersion: record.version, content },
    }),
  archive: (organizationSlug: string, record: Experience) =>
    client.POST(`${root}/{id}/archive`, {
      params: { path: { organizationSlug, id: record.id } },
      body: { expectedVersion: record.version },
    }),
  history: (
    organizationSlug: string,
    id: string,
    pageIndex: number,
    pageSize: number,
    personSlug?: string,
  ) =>
    personSlug
      ? client.GET(
          '/api/organizations/{organizationSlug}/growth/shared-experience/{personSlug}/{id}/history',
          {
            params: {
              path: { organizationSlug, personSlug, id },
              query: { pageIndex, pageSize },
            },
          },
        )
      : client.GET(`${root}/{id}/history`, {
          params: { path: { organizationSlug, id }, query: { pageIndex, pageSize } },
        }),
  historyEntry: (organizationSlug: string, id: string, entryId: string, personSlug?: string) =>
    personSlug
      ? client.GET(
          '/api/organizations/{organizationSlug}/growth/shared-experience/{personSlug}/{id}/history/{entryId}',
          { params: { path: { organizationSlug, personSlug, id, entryId } } },
        )
      : client.GET(`${root}/{id}/history/{entryId}`, {
          params: { path: { organizationSlug, id, entryId } },
        }),
  policy: async (organizationSlug: string) =>
    (await client.GET(policyRoot, { params: { path: { organizationSlug } } })).policy,
  applyPolicy: (organizationSlug: string, body: Schema['ApplyExperiencePolicy']) =>
    client.PUT(policyRoot, { params: { path: { organizationSlug } }, body }),
};
