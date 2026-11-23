import { client, parameters } from '@umbrine/api-client';

export const accessApi = {
  organizations: () => client.GET('/api/organizations'),
  permissions: (organizationSlug: string) =>
    client.GET('/api/organizations/{organizationSlug}/permissions', {
      params: parameters(organizationSlug),
    }),
};
