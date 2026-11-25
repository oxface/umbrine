import { client } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

type Schema = components['schemas'];
export type ReportingPeriod = Schema['PersonReportingLinePeriod'];
export type ReportingWorkspace = Schema['PersonReportingLineWorkspace'];

const route =
  '/api/organizations/{organizationSlug}/personnel/people/{personSlug}/reporting-lines' as const;
type PersonAddress = { organizationSlug: string; personSlug: string };

export const reportingLinesApi = {
  read: (path: PersonAddress) => client.GET(route, { params: { path } }),
  record: (path: PersonAddress, body: Schema['RecordPersonReportingLine']) =>
    client.POST(route, { params: { path }, body }),
  end: (path: PersonAddress, periodId: string, body: Schema['EndPersonReportingLine']) =>
    client.POST(`${route}/{periodId}/end`, { params: { path: { ...path, periodId } }, body }),
  cancel: (path: PersonAddress, periodId: string, body: Schema['CancelPersonReportingLine']) =>
    client.POST(`${route}/{periodId}/cancel`, { params: { path: { ...path, periodId } }, body }),
};
