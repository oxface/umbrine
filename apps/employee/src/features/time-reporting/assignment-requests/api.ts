import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type MyAssignmentRequest = Schema['ProjectAssignmentRequestItem'];
export type RequestAssignment = Schema['RequestProjectAssignment'];

const root = '/api/organizations/{organizationSlug}/employee/project-assignment-requests';

export const myAssignmentRequestsApi = {
  list: (organizationSlug: string) => client.GET(root, { params: parameters(organizationSlug) }),
  request: (organizationSlug: string, body: RequestAssignment) =>
    client.POST(root, { params: parameters(organizationSlug), body }),
  withdraw: (organizationSlug: string, id: string) =>
    client.POST(`${root}/{id}/withdraw`, { params: { path: { organizationSlug, id } } }),
};
