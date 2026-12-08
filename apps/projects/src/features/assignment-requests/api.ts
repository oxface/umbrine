import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type AssignmentRequest = Schema['ProjectAssignmentRequestItem'];
export type ApproveAssignmentRequest = Schema['ApproveProjectAssignmentRequest'];

const root = '/api/organizations/{organizationSlug}/projects/assignment-requests';

export const assignmentRequestsApi = {
  listPending: (organizationSlug: string) =>
    client.GET(root, { params: parameters(organizationSlug) }),
  history: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(`${root}/history`, {
      params: {
        path: { organizationSlug },
        query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
      },
    }),
  approve: (organizationSlug: string, id: string, body: ApproveAssignmentRequest) =>
    client.POST(`${root}/{id}/approve`, { params: { path: { organizationSlug, id } }, body }),
  decline: (organizationSlug: string, id: string, reason: string) =>
    client.POST(`${root}/{id}/decline`, {
      params: { path: { organizationSlug, id } },
      body: { reason },
    }),
};
