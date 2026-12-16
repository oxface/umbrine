import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type MyAssignmentRequest = Schema['ProjectAssignmentRequestItem'];
export type RequestAssignment = Schema['RequestProjectAssignment'];

const root = '/api/organizations/{organizationSlug}/employee/project-assignment-requests';

export const myAssignmentRequestsApi = {
  listPending: (organizationSlug: string) =>
    client.GET(`${root}/pending`, { params: parameters(organizationSlug) }),
  history: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(`${root}/history`, {
      params: {
        path: { organizationSlug },
        query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
      },
    }),
  request: (organizationSlug: string, body: RequestAssignment) =>
    client.POST(root, { params: parameters(organizationSlug), body }),
  withdraw: (organizationSlug: string, id: string) =>
    client.POST(`${root}/{id}/withdraw`, { params: { path: { organizationSlug, id } } }),
};
