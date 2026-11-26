import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type ProjectTeam = Schema['ProjectTeam'];
export type ProjectTeamDetail = Schema['ProjectTeamDetail'];
export type ProjectTeamMember = Schema['ProjectTeamMember'];
export type TeamProject = Schema['TeamProject'];

export const teamsApi = {
  list: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/teams', {
      params: parameters(organizationSlug),
    }),
  get: (organizationSlug: string, teamId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/teams/{teamId}', {
      params: { path: { organizationSlug, teamId } },
    }),
  listForProject: (organizationSlug: string, projectId: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/teams', {
      params: { path: { organizationSlug, projectId } },
    }),
  create: (organizationSlug: string, name: string) =>
    client.POST('/api/organizations/{organizationSlug}/projects/teams', {
      params: parameters(organizationSlug),
      body: { name },
    }),
  rename: (organizationSlug: string, teamId: string, name: string, expectedName: string) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/teams/{teamId}/name', {
      params: { path: { organizationSlug, teamId } },
      body: { name, expectedName },
    }),
  addMember: (organizationSlug: string, teamId: string, personId: string) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/teams/{teamId}/members/{personId}', {
      params: { path: { organizationSlug, teamId, personId } },
    }),
  removeMember: (organizationSlug: string, teamId: string, personId: string) =>
    client.DELETE(
      '/api/organizations/{organizationSlug}/projects/teams/{teamId}/members/{personId}',
      {
        params: { path: { organizationSlug, teamId, personId } },
      },
    ),
  linkToProject: (organizationSlug: string, projectId: string, teamId: string) =>
    client.PUT('/api/organizations/{organizationSlug}/projects/{projectId}/teams/{teamId}', {
      params: { path: { organizationSlug, projectId, teamId } },
    }),
  unlinkFromProject: (organizationSlug: string, projectId: string, teamId: string) =>
    client.DELETE('/api/organizations/{organizationSlug}/projects/{projectId}/teams/{teamId}', {
      params: { path: { organizationSlug, projectId, teamId } },
    }),
};
