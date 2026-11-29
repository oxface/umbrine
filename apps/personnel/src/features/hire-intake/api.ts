import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schemas = components['schemas'];
export type ConfirmedHireItem = Schemas['HireEmploymentIntakeItem'];
export type ConfirmedHire = Schemas['HireEmploymentHandoff'];

const collection = '/api/organizations/{organizationSlug}/personnel/confirmed-hires';
const record = `${collection}/{considerationSlug}`;
const path = (organizationSlug: string, considerationSlug: string) => ({
  path: { organizationSlug, considerationSlug },
});

export const confirmedHiresApi = {
  list: (organizationSlug: string, page: { pageIndex: number; pageSize: number }) =>
    client.GET(collection, {
      params: {
        ...parameters(organizationSlug),
        query: { PageIndex: page.pageIndex, PageSize: page.pageSize },
      },
    }),
  get: (organizationSlug: string, considerationSlug: string) =>
    client.GET(record, { params: path(organizationSlug, considerationSlug) }),
  record: (
    organizationSlug: string,
    considerationSlug: string,
    body: Schemas['ApplyHireEmploymentHandoff'],
  ) => client.POST(record, { params: path(organizationSlug, considerationSlug), body }),
};
