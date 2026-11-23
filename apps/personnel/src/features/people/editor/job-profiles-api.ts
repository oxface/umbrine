import { client, unwrap } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';
type Schema = components['schemas'];
export type JobProfileAssignment = Schema['PersonJobProfileAssignment'];
const root = '/api/organizations/{organizationSlug}/personnel/people' as const;
export const jobProfilesApi = {
  get: (organizationSlug: string, personSlug: string) =>
    unwrap(
      client.GET(`${root}/{personSlug}/job-profiles`, {
        params: { path: { organizationSlug, personSlug } },
      }),
    ),
  options: (organizationSlug: string, search: string, pageIndex: number) =>
    unwrap(
      client.GET(`${root}/job-profile-options`, {
        params: { path: { organizationSlug }, query: { search, pageIndex, pageSize: 25 } },
      }),
    ),
  assign: (organizationSlug: string, personSlug: string, body: Schema['AssignPersonJobProfile']) =>
    unwrap(
      client.POST(`${root}/{personSlug}/job-profiles`, {
        params: { path: { organizationSlug, personSlug } },
        body,
      }),
    ),
  end: (
    organizationSlug: string,
    personSlug: string,
    assignmentId: string,
    body: Schema['EndPersonJobProfile'],
  ) =>
    unwrap(
      client.POST(`${root}/{personSlug}/job-profiles/{assignmentId}/end`, {
        params: { path: { organizationSlug, personSlug, assignmentId } },
        body,
      }),
    ),
};
