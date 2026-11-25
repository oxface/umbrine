import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type OwnershipKind = 'customer-account' | 'project';
export type DepartmentOwnership = components['schemas']['DepartmentOwnershipWorkspace'];
export type ChangeDepartmentOwnership = components['schemas']['ChangeDepartmentOwnership'];

const accountPath =
  '/api/organizations/{organizationSlug}/projects/customer-accounts/{accountId}/ownership';
const projectPath = '/api/organizations/{organizationSlug}/projects/{projectId}/ownership';

export const ownershipApi = {
  read: (organizationSlug: string, kind: OwnershipKind, id: string) =>
    kind === 'customer-account'
      ? client.GET(accountPath, { params: { path: { organizationSlug, accountId: id } } })
      : client.GET(projectPath, { params: { path: { organizationSlug, projectId: id } } }),
  transfer: (
    organizationSlug: string,
    kind: OwnershipKind,
    id: string,
    body: ChangeDepartmentOwnership,
  ) =>
    kind === 'customer-account'
      ? client.PUT(accountPath, { params: { path: { organizationSlug, accountId: id } }, body })
      : client.PUT(projectPath, { params: { path: { organizationSlug, projectId: id } }, body }),
};
