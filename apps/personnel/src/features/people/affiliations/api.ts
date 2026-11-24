import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type AffiliationKind = Schema['PersonAffiliationKind'];
export type AffiliationDefinition = Schema['PersonAffiliationDefinition'];
export type AffiliationPeriod = Schema['PersonAffiliationPeriod'];
export type AffiliationWorkspace = Schema['PersonAffiliationWorkspace'];

const route =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/affiliations' as const;
type PersonAddress = { organizationSlug: string; personSlug: string };

export const affiliationsApi = {
  read: (path: PersonAddress) => client.GET(route, { params: { path } }),
  record: (path: PersonAddress, body: Schema['RecordPersonAffiliation']) =>
    client.POST(route, { params: { path }, body }),
  end: (path: PersonAddress, periodId: string, body: Schema['EndPersonAffiliation']) =>
    client.POST(`${route}/{periodId}/end`, { params: { path: { ...path, periodId } }, body }),
  cancel: (path: PersonAddress, periodId: string, body: Schema['CancelPersonAffiliation']) =>
    client.POST(`${route}/{periodId}/cancel`, { params: { path: { ...path, periodId } }, body }),
};
