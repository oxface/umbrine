import { client, unwrap } from '@umbrine/api-client';

export const loadOrganizations = () => unwrap(client.GET('/api/organizations'));
