import { client, unwrap, parameters } from '@umbrine/api-client';

export const accessApi = {
  organizations: () => unwrap(client.GET('/api/organizations')),
  permissions: (organizationSlug: string) =>
    unwrap(
      client.GET('/api/organizations/{organizationSlug}/permissions', {
        params: parameters(organizationSlug),
      }),
    ),
};
