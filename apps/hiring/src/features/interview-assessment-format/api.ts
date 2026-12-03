import { client, parameters } from '@umbrine/api-client';
import type { components } from '@umbrine/api-client/schema';

export type InterviewReportFormatDefaults = components['schemas']['InterviewReportFormatDefaults'];
const path = '/api/organizations/{organizationSlug}/hiring/interview-report-format-defaults';

export const assessmentFormatApi = {
  getDefaults: (organizationSlug: string) =>
    client.GET(path, { params: parameters(organizationSlug) }),
  saveDefaults: (
    organizationSlug: string,
    body: components['schemas']['SaveInterviewReportFormatDefaults'],
  ) => client.PUT(path, { params: parameters(organizationSlug), body }),
};
