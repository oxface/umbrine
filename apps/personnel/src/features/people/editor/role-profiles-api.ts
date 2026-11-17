import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type RoleAssignment = Schema['PersonRoleAssignment'];
const root = '/api/organizations/{organizationSlug}/personnel/people' as const;
export const roleProfilesApi = {
  get: (organizationSlug: string, personSlug: string) =>
    unwrap(
      client.GET(`${root}/{personSlug}/role-profiles`, {
        params: { path: { organizationSlug, personSlug } },
      }),
    ),
  options: (organizationSlug: string, search: string, pageIndex: number) =>
    unwrap(
      client.GET(`${root}/role-profile-options`, {
        params: { path: { organizationSlug }, query: { search, pageIndex, pageSize: 25 } },
      }),
    ),
  assign: (organizationSlug: string, personSlug: string, body: Schema['AssignPersonRoleProfile']) =>
    unwrap(
      client.POST(`${root}/{personSlug}/role-profiles`, {
        params: { path: { organizationSlug, personSlug } },
        body,
      }),
    ),
  end: (
    organizationSlug: string,
    personSlug: string,
    assignmentId: string,
    body: Schema['EndPersonRoleProfile'],
  ) =>
    unwrap(
      client.POST(`${root}/{personSlug}/role-profiles/{assignmentId}/end`, {
        params: { path: { organizationSlug, personSlug, assignmentId } },
        body,
      }),
    ),
};
