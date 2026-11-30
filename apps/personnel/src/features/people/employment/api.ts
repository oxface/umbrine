import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type EmploymentPeriod = Schema['PersonEmploymentPeriod'];
export type ExistingEmploymentSource = NonNullable<Schema['ExistingEmploymentSource']>;
export type EmploymentCorrectionReview = Schema['EmploymentCorrectionReview'];
export type ProposeEmploymentCorrection = Schema['ProposeEmploymentCorrection'];
type RecordEmploymentEnd = Schema['RecordEmploymentEnd'];
type RecordExistingEmployment = Schema['RecordExistingEmployment'];
export type PersonEmploymentWorkspace = Schema['PersonEmploymentWorkspace'];
type PersonPath = { organizationSlug: string; personSlug: string };

const employment = '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment';
const endEmployment =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/end';

export const existingEmploymentSources: readonly ExistingEmploymentSource[] = [
  'EmploymentAgreement',
  'PreviousHrSystem',
  'OtherPersonnelRecord',
];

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
  proposeCorrection: (path: PersonPath, periodId: string, body: ProposeEmploymentCorrection) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/corrections',
      { params: { path: { ...path, periodId } }, body },
    ),
  confirmCorrection: (path: PersonPath, periodId: string, correctionId: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/corrections/{correctionId}/confirm',
      { params: { path: { ...path, periodId, correctionId } } },
    ),
  withdrawCorrection: (path: PersonPath, periodId: string, correctionId: string) =>
    client.POST(
      '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/employment/{periodId}/corrections/{correctionId}/withdraw',
      { params: { path: { ...path, periodId, correctionId } } },
    ),
  recordEnd: (path: PersonPath, periodId: string, body: RecordEmploymentEnd) =>
    client.POST(endEmployment, { params: { path: { ...path, periodId } }, body }),
};
