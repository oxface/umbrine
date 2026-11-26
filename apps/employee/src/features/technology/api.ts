import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type TechnologyExperience = components['schemas']['TechnologyExperience'];
export type SaveTechnologyExperience = components['schemas']['SaveTechnologyExperience'];

const path = '/api/organizations/{organizationSlug}/employee/technology-experience' as const;
const entryPath =
  '/api/organizations/{organizationSlug}/employee/technology-experience/{id}' as const;

export const technologyApi = {
  list: (organizationSlug: string) => client.GET(path, { params: parameters(organizationSlug) }),
  create: (organizationSlug: string, body: SaveTechnologyExperience) =>
    client.POST(path, { params: parameters(organizationSlug), body }),
  update: (organizationSlug: string, id: string, body: SaveTechnologyExperience) =>
    client.PUT(entryPath, { params: { path: { organizationSlug, id } }, body }),
  remove: (organizationSlug: string, entry: TechnologyExperience) =>
    client.DELETE(entryPath, {
      params: {
        path: { organizationSlug, id: entry.id },
        query: { expectedVersion: entry.version },
      },
    }),
};
