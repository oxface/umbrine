import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type Opportunity = components['schemas']['EmployeeExpertOpportunity'];

export const opportunitiesApi = {
  list: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/employee/opportunities', {
      params: parameters(organizationSlug),
    }),
  express: (organizationSlug: string, id: string, note: string) =>
    client.POST('/api/organizations/{organizationSlug}/employee/opportunities/{id}/interest', {
      params: { path: { organizationSlug, id } },
      body: { note: note.trim() || null },
    }),
  withdraw: (organizationSlug: string, id: string) =>
    client.POST('/api/organizations/{organizationSlug}/employee/opportunities/{id}/withdraw', {
      params: { path: { organizationSlug, id } },
    }),
};
