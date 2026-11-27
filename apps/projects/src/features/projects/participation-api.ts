import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type AssignProjectTeamMembers = Schema['AssignProjectTeamMembers'];
export type ProjectAssignmentEnding = Schema['ProjectAssignmentEnding'];
export type CompleteProject = Schema['CompleteProject'];
export type CancelProject = Schema['CancelProject'];

export const participationApi = {
  assignTeamMembers: (
    organizationSlug: string,
    projectId: string,
    body: AssignProjectTeamMembers,
  ) =>
    client.POST('/api/organizations/{organizationSlug}/projects/{projectId}/assignments/team', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  ending: (organizationSlug: string, projectId: string, endsOn: string) =>
    client.GET('/api/organizations/{organizationSlug}/projects/{projectId}/ending', {
      params: { path: { organizationSlug, projectId }, query: { endsOn } },
    }),
  complete: (organizationSlug: string, projectId: string, body: CompleteProject) =>
    client.POST('/api/organizations/{organizationSlug}/projects/{projectId}/complete', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  cancel: (organizationSlug: string, projectId: string, body: CancelProject) =>
    client.POST('/api/organizations/{organizationSlug}/projects/{projectId}/cancel', {
      params: { path: { organizationSlug, projectId } },
      body,
    }),
  closeAccount: (organizationSlug: string, accountId: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/projects/customer-accounts/{accountId}/close',
      {
        params: { path: { organizationSlug, accountId } },
      },
    ),
};
