import { client } from '@umbrine/api-client';

export const loadOrganizations = () => client.GET('/api/organizations');
