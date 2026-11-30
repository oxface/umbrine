import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type EmploymentPeriod = Schema['PersonEmploymentPeriod'];
type RecordEmploymentEnd = Schema['RecordEmploymentEnd'];
type RecordExistingEmployment = Schema['RecordExistingEmployment'];
export type PersonEmploymentWorkspace = Schema['PersonEmploymentWorkspace'];
type PersonPath = { organizationSlug: string; personSlug: string };

const employment = '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment';
const endEmployment =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/end';

export const employmentApi = {
  get: (path: PersonPath) => client.GET(employment, { params: { path } }),
  recordExisting: (path: PersonPath, body: RecordExistingEmployment) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/existing',
      {
        params: { path },
        body,
      },
    ),
  recordEnd: (path: PersonPath, periodId: string, body: RecordEmploymentEnd) =>
    client.POST(endEmployment, { params: { path: { ...path, periodId } }, body }),
};
